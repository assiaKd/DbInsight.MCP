using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Data;
using DbInsight.MCP.Server.Security;
using DbInsight.MCP.Server.Services.QueryExecution;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DbInsight.MCP.Server.IntegrationTests.Fixtures
{
    public sealed class SqlServerFixture
    {
        public string ConnectionString { get; }

        public SqlServerFixture()
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<SqlServerFixture>()
                .Build();

            ConnectionString =
                configuration["IntegrationTests:ConnectionString"]
                ?? throw new InvalidOperationException(
                    "Integration test connection string is missing.");

            var connectionStringBuilder =
                new SqlConnectionStringBuilder(ConnectionString);

            if (!string.Equals(
                    connectionStringBuilder.InitialCatalog,
                    "DbInsight_IntegrationTests",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Integration tests must use the dedicated test database.");
            }
        }

        public async Task VerifyConnectionAsync(
    CancellationToken cancellationToken = default)
        {
            await using var connection =
                new SqlConnection(ConnectionString);

            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();

            command.CommandText =
                "SELECT COUNT(*) FROM dbo.TestProducts";

            var result = await command.ExecuteScalarAsync(
                cancellationToken);

            if (result is not int count || count != 3)
            {
                throw new InvalidOperationException(
                    "The integration test database is not initialized correctly.");
            }
        }

        public ISqlConnectionFactory CreateConnectionFactory(
            QueryExecutionOptions settings)
        {
            var databaseOptions = Options.Create(
                new DatabaseOptions
                {
                    ConnectionString = ConnectionString,
                    CommandTimeoutSeconds =
                        settings.CommandTimeoutSeconds
                });

            return new SqlConnectionFactory(databaseOptions);
        }

        public QueryExecutionService CreateQueryExecutionService(
            QueryExecutionOptions settings,
            QueryConcurrencyLimiter concurrencyLimiter,
            ISqlConnectionFactory? connectionFactory = null)
        {
            return new QueryExecutionService(
                connectionFactory ?? CreateConnectionFactory(settings),
                new SqlQueryValidator(),
                Options.Create(settings),
                NullLogger<QueryExecutionService>.Instance,
                concurrencyLimiter);
        }
    }
}