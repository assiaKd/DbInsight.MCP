using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Data;
using DbInsight.MCP.Server.Models;
using DbInsight.MCP.Server.Security;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;

namespace DbInsight.MCP.Server.Services.QueryExecution
{
    public sealed class QueryExecutionService(
        ISqlConnectionFactory connectionFactory,
        SqlQueryValidator queryValidator,
        IOptions<QueryExecutionOptions> options, ILogger<QueryExecutionService> logger, QueryConcurrencyLimiter concurrencyLimiter)
        : IQueryExecutionService
    {
        public async Task<QueryExecutionResult> ExecuteAsync(
            string sql,
            CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
            var settings = options.Value;

            if (sql is not null &&
                sql.Length > settings.MaxQueryLength)
            {
                return QueryExecutionResult.Failure(
                    $"Query exceeds the maximum allowed length " +
                    $"of {settings.MaxQueryLength} characters.");
            }

            var validationResult = queryValidator.Validate(sql);

            if (!validationResult.IsValid)
            {
                return QueryExecutionResult.Failure(
                    validationResult.ErrorMessage
                    ?? "SQL validation failed.");
            }

                using var lease = await AcquirePermitAsync(
        settings,
        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                if (lease is null)
                {
                    return QueryExecutionResult.Failure(
                        "The query exceeded the queue waiting time limit.");
                }

                if (!lease.IsAcquired)
                {
                    logger.LogWarning(
                        "Query rejected because the execution queue is full.");

                    return QueryExecutionResult.Failure(
                        "The query execution queue is full. Please try again later.");
                }

                using var timeoutCts =
        CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken);

                //we are enforcing a global execution deadline, after ExecutionTimeoutSeconds cancellation is automatically requested.
                timeoutCts.CancelAfter(
                    TimeSpan.FromSeconds(
                        settings.ExecutionTimeoutSeconds));

                try
                {
                    return await ExecuteQueryAsync(
                        sql!,
                        settings,
                        timeoutCts.Token);
                }
                catch (OperationCanceledException)
                    when (timeoutCts.IsCancellationRequested &&
                          !cancellationToken.IsCancellationRequested)
                {
                    logger.LogWarning(
                        "The overall query execution deadline was exceeded.");

                    return QueryExecutionResult.Failure(
                        "The query exceeded the execution time limit.");
                }

                catch (SqlException)
    when (timeoutCts.IsCancellationRequested &&
          !cancellationToken.IsCancellationRequested)
                {
                    logger.LogWarning(
                        "The overall query execution deadline was exceeded.");

                    return QueryExecutionResult.Failure(
                        "The query exceeded the execution time limit.");
                }
            }

            catch (OperationCanceledException)
            {
                logger.LogDebug("Query execution was cancelled.");

                throw;
            }
            catch (SqlException ex) when (
                cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(
                    "Query execution was cancelled.",
                    ex,
                    cancellationToken);
            }
            catch (SqlException ex) when (ex.Number == -2)
            {
                logger.LogWarning(
                    "Database operation timed out.");

                return QueryExecutionResult.Failure(
                    "The database operation exceeded its timeout.");
            }
            catch (SqlException ex)
            {
                logger.LogWarning(
                    "Database query failed. SQL error number: {ErrorNumber}",
                    ex.Number);

                return QueryExecutionResult.Failure(
                    "The database could not execute the query.");
            }
            catch (NotSupportedException)
            {
                logger.LogWarning(
                    "An unsupported database operation was encountered.");

                return QueryExecutionResult.Failure(
                    "The query contains an unsupported operation or data type.");
            }
            catch (Exception ex)
            {
                logger.LogError(
                    "Unexpected query execution error: {ExceptionType}",
                    ex.GetType().Name);

                return QueryExecutionResult.Failure(
                    "An unexpected error occurred during query execution.");
            }

            
        }

        private async Task<RateLimitLease?> AcquirePermitAsync(
    QueryExecutionOptions settings,
    CancellationToken cancellationToken)
        {
            using var queueTimeoutCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            queueTimeoutCts.CancelAfter(
                TimeSpan.FromSeconds(
                    settings.QueueTimeoutSeconds));

            try
            {
                return await concurrencyLimiter.AcquireAsync(
                    queueTimeoutCts.Token);
            }
            catch (OperationCanceledException)
                when (queueTimeoutCts.IsCancellationRequested &&
                      !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    "The query exceeded the queue waiting time limit.");

                return null;
            }
        }

        private async Task<QueryExecutionResult> ExecuteQueryAsync(
    string sql,
    QueryExecutionOptions settings,
    CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();

            await using var connection =
                await connectionFactory.CreateOpenConnectionAsync(
                    cancellationToken);
           
            await using var command = connection.CreateCommand();

            command.CommandText = sql!;
            command.CommandTimeout = settings.CommandTimeoutSeconds;

            //SequentialAccess : allows us to read large column values progressively rather than having to materialize the entire value in memory.
            await using var reader =
      await command.ExecuteReaderAsync(
          CommandBehavior.SequentialAccess,
          cancellationToken);

            var columns = QueryResultReader.ReadColumns(reader);
            
            var budget = new ResponseSizeBudget(
                settings.MaxResponseSizeBytes);

            // Calculate the initial response overhead.
            var emptyResult = QueryExecutionResult.Success(
                columns,
                [],
                false,
                long.MaxValue);

            var rowCountOverhead = settings.MaxRows.ToString(CultureInfo.InvariantCulture).Length - 1;
            var initialSize = JsonSerializer.SerializeToUtf8Bytes(emptyResult).Length + rowCountOverhead;

           
            if (!budget.TryConsume(initialSize))
            {
                command.Cancel();

                return QueryExecutionResult.Failure(
                    "Query metadata exceeds the maximum response size.");
            }
            
            var (rows, isTruncated) =
                await QueryResultReader.ReadRowsAsync(
                    reader,
                    budget,
                    settings.MaxRows,
                    cancellationToken);
            
            if (isTruncated)
            {
                command.Cancel();
            }

            stopwatch.Stop();

            var result = QueryExecutionResult.Success(
                columns,
                rows,
                isTruncated,
                stopwatch.ElapsedMilliseconds);

            // Final defensive verification.
            var finalSize = JsonSerializer
                .SerializeToUtf8Bytes(result).Length;

            if (finalSize > settings.MaxResponseSizeBytes)
            {
                return QueryExecutionResult.Failure(
                    "Query result exceeds the maximum response size.");
            }
           
            return result;
        }
        }
}