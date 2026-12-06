using DbInsight.MCP.Server.Models;

namespace DbInsight.MCP.Server.Services
{
    public interface IDatabaseMetadataService
    {
        Task<DatabaseInfo> GetDatabaseInfoAsync(
            CancellationToken cancellationToken = default);
    }
}
