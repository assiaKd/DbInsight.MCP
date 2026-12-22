using DbInsight.MCP.Server.Data;
using Microsoft.Data.SqlClient;

namespace DbInsight.MCP.Server.IntegrationTests.Fixtures
{
    public sealed class DelayedSqlConnectionFactory(
        ISqlConnectionFactory innerFactory,
        TimeSpan delay)
        : ISqlConnectionFactory
    {
        public TaskCompletionSource<bool> ExecutionStarted { get; }
            = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<SqlConnection> CreateOpenConnectionAsync(
            CancellationToken cancellationToken = default)
        {
            ExecutionStarted.TrySetResult(true);

            await Task.Delay(delay, cancellationToken);

            return await innerFactory.CreateOpenConnectionAsync(
                cancellationToken);
        }
    }
}