using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.IntegrationTests.Fixtures;
using DbInsight.MCP.Server.Services.QueryExecution;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbInsight.MCP.Server.IntegrationTests.QueryExecution
{
    public sealed class QueryConcurrencyTests(
        SqlServerFixture fixture)
        : IClassFixture<SqlServerFixture>
    {
        private static QueryExecutionOptions CreateSettings(
            int maxConcurrentQueries = 1,
            int maxQueuedQueries = 1,
            int queueTimeoutSeconds = 10)
        {
            return new QueryExecutionOptions
            {
                MaxConcurrentQueries = maxConcurrentQueries,
                MaxQueuedQueries = maxQueuedQueries,
                QueueTimeoutSeconds = queueTimeoutSeconds
            };
        }

        private static QueryConcurrencyLimiter CreateLimiter(
            QueryExecutionOptions settings)
        {
            return new QueryConcurrencyLimiter(
                Options.Create(settings));
        }

        [Fact]
        public async Task ExecuteAsync_WhenPermitAvailable_ExecutesQuery()
        {
            var settings = CreateSettings();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT 1 AS Value");

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);
        }

        [Fact]
        public async Task ExecuteAsync_WhenPermitReleased_ExecutesQueuedQuery()
        {
            var settings = CreateSettings();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            Assert.True(lease.IsAcquired);

            var pendingQuery = service.ExecuteAsync(
                "SELECT 1 AS Value");

            Assert.False(pendingQuery.IsCompleted);

            lease.Dispose();

            var result = await pendingQuery
                .WaitAsync(TimeSpan.FromSeconds(15));

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);
        }

        [Fact]
        public async Task ExecuteAsync_WhenQueueFull_ReturnsFailure()
        {
            var settings = CreateSettings();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            using var cts = new CancellationTokenSource();

            var queuedQuery = service.ExecuteAsync(
                "SELECT 1 AS Value",
                cts.Token);

            try
            {
                Assert.False(queuedQuery.IsCompleted);

                var result = await service.ExecuteAsync(
                    "SELECT 2 AS Value");

                Assert.False(result.IsSuccess);

                Assert.Equal(
                    "The query execution queue is full. Please try again later.",
                    result.ErrorMessage);
            }
            finally
            {
                cts.Cancel();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    async () => await queuedQuery);
            }
        }

        [Fact]
        public async Task ExecuteAsync_WhenQueueTimeoutExceeded_ReturnsFailure()
        {
            var settings = CreateSettings(
                queueTimeoutSeconds: 1);

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            var result = await service.ExecuteAsync(
                "SELECT 1 AS Value")
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(result.IsSuccess);

            Assert.Equal(
                "The query exceeded the queue waiting time limit.",
                result.ErrorMessage);
        }

        [Fact]
        public async Task ExecuteAsync_WhenQueuedQueryCancelled_PropagatesCancellation()
        {
            var settings = CreateSettings();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            using var cts = new CancellationTokenSource();

            var pendingQuery = service.ExecuteAsync(
                "SELECT 1 AS Value",
                cts.Token);

            Assert.False(pendingQuery.IsCompleted);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await pendingQuery
                    .WaitAsync(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task ExecuteAsync_WhenQuerySucceeds_ReleasesPermit()
        {
            var settings = CreateSettings(
                maxQueuedQueries: 0);

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT 1 AS Value");

            Assert.True(result.IsSuccess, result.ErrorMessage);

            using var lease = await limiter.AcquireAsync();

            Assert.True(lease.IsAcquired);
        }

        [Fact]
        public async Task ExecuteAsync_WhenDatabaseFails_ReleasesPermit()
        {
            var settings = CreateSettings(
                maxQueuedQueries: 0);

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT * FROM dbo.NonExistentTable");

            Assert.False(result.IsSuccess);

            Assert.Equal(
                "The database could not execute the query.",
                result.ErrorMessage);

            using var lease = await limiter.AcquireAsync();

            Assert.True(lease.IsAcquired);
        }

        [Fact]
        public async Task ExecuteAsync_WhenSqlIsInvalidAndLimiterBusy_ReturnsValidationFailure()
        {
            var settings = CreateSettings(
                maxQueuedQueries: 0);

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            var result = await service.ExecuteAsync(
                "DELETE FROM dbo.TestProducts WHERE Id = -1");

            Assert.False(result.IsSuccess);

            Assert.Equal(
                "Only SELECT statements are allowed.",
                result.ErrorMessage);
        }

        [Fact]
        public async Task ExecuteAsync_WhenQueueTimeoutOccurs_AllowsSubsequentQuery()
        {
            var settings = CreateSettings(
                queueTimeoutSeconds: 1);

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            var firstResult = await service.ExecuteAsync(
                "SELECT 1 AS Value")
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(firstResult.IsSuccess);

            Assert.Equal(
                "The query exceeded the queue waiting time limit.",
                firstResult.ErrorMessage);

            lease.Dispose();

            var secondResult = await service.ExecuteAsync(
                "SELECT 2 AS Value");

            Assert.True(
                secondResult.IsSuccess,
                secondResult.ErrorMessage);

            Assert.Equal(
                2,
                Assert.IsType<int>(secondResult.Rows[0][0]));
        }

        [Fact]
        public async Task ExecuteAsync_WhenExecutionTimeoutExceeded_ReturnsFailureAndReleasesPermit()
        {
            var settings = new QueryExecutionOptions
            {
                MaxConcurrentQueries = 1,
                MaxQueuedQueries = 0,
                ExecutionTimeoutSeconds = 1
            };

            using var limiter = CreateLimiter(settings);

            var delayedFactory = new DelayedSqlConnectionFactory(
                fixture.CreateConnectionFactory(settings),
                TimeSpan.FromSeconds(30));

            var service = fixture.CreateQueryExecutionService(
                settings,
                limiter,
                delayedFactory);

            var result = await service.ExecuteAsync(
                "SELECT 1 AS Value")
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(result.IsSuccess);

            Assert.Equal(
                "The query exceeded the execution time limit.",
                result.ErrorMessage);

            using var lease = await limiter.AcquireAsync();

            Assert.True(lease.IsAcquired);
        }

        [Fact]
        public async Task ExecuteAsync_WhenUserCancelsDuringExecution_PropagatesCancellationAndReleasesPermit()
        {
            var settings = new QueryExecutionOptions
            {
                MaxConcurrentQueries = 1,
                MaxQueuedQueries = 0,
                ExecutionTimeoutSeconds = 60
            };

            using var limiter = CreateLimiter(settings);

            var delayedFactory = new DelayedSqlConnectionFactory(
                fixture.CreateConnectionFactory(settings),
                TimeSpan.FromSeconds(30));

            var service = fixture.CreateQueryExecutionService(
                settings,
                limiter,
                delayedFactory);

            using var cts = new CancellationTokenSource();

            var pendingQuery = service.ExecuteAsync(
                "SELECT 1 AS Value",
                cts.Token);

            await delayedFactory.ExecutionStarted.Task
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(pendingQuery.IsCompleted);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await pendingQuery
                    .WaitAsync(TimeSpan.FromSeconds(5)));

            using var lease = await limiter.AcquireAsync();

            Assert.True(lease.IsAcquired);
        }

        [Fact]
        public async Task ExecuteAsync_WhenQueueWaitExceedsExecutionTimeout_StillExecutesQuery()
        {
            var settings = new QueryExecutionOptions
            {
                MaxConcurrentQueries = 1,
                MaxQueuedQueries = 1,
                QueueTimeoutSeconds = 15,
                ExecutionTimeoutSeconds = 3
            };

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            using var lease = await limiter.AcquireAsync();

            var pendingQuery = service.ExecuteAsync(
                "SELECT 1 AS Value");

            Assert.False(pendingQuery.IsCompleted);

            await Task.Delay(TimeSpan.FromSeconds(4));

            Assert.False(pendingQuery.IsCompleted);

            lease.Dispose();

            var result = await pendingQuery
                .WaitAsync(TimeSpan.FromSeconds(10));

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);
        }
    }
}