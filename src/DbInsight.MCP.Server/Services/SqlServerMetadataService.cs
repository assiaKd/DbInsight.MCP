using Dapper;
using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Data;
using DbInsight.MCP.Server.Models;
using Microsoft.Extensions.Options;

namespace DbInsight.MCP.Server.Services
{
    public sealed class SqlServerMetadataService(
    ISqlConnectionFactory connectionFactory,
    IOptions<DatabaseOptions> options)
    : IDatabaseMetadataService
    {
        public async Task<DatabaseInfo> GetDatabaseInfoAsync(
            CancellationToken cancellationToken = default)
        {
            const string sql = """
            SELECT
                DB_NAME() AS DatabaseName,
                CAST(SERVERPROPERTY('ServerName')
                    AS nvarchar(128)) AS ServerName,
                CAST(SERVERPROPERTY('ProductVersion')
                    AS nvarchar(128)) AS SqlServerVersion,
                (SELECT COUNT(*) FROM sys.tables
                    WHERE is_ms_shipped = 0) AS TableCount,
                (SELECT COUNT(*) FROM sys.views
                    WHERE is_ms_shipped = 0) AS ViewCount,
                (SELECT COUNT(DISTINCT schema_id)
                    FROM sys.objects
                    WHERE is_ms_shipped = 0
                    AND type IN ('U', 'V')) AS SchemaCount;
            """;

            await using var connection =
                await connectionFactory.CreateOpenConnectionAsync(
                    cancellationToken);

            var command = new CommandDefinition(
                sql,
                commandTimeout: options.Value.CommandTimeoutSeconds,
                cancellationToken: cancellationToken);

            return await connection
                .QuerySingleAsync<DatabaseInfo>(command);
        }
    }
}
