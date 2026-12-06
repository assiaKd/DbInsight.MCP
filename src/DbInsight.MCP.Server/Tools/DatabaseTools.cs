using DbInsight.MCP.Server.Models;
using DbInsight.MCP.Server.Services;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace DbInsight.MCP.Server.Tools
{
    [McpServerToolType]
    public sealed class DatabaseTools(IDatabaseMetadataService metadataService)
    {
        [McpServerTool(
        Name = "get_database_info",
        ReadOnly = true)]

        [Description(
        "Returns information about the connected SQL Server " +
        "database, including its name, version, table count, " +
        "view count and schema count.")]
        public Task<DatabaseInfo> GetDatabaseInfoAsync(
        CancellationToken cancellationToken = default)
        {
            return metadataService.GetDatabaseInfoAsync(
           cancellationToken);
        }
    }
}
