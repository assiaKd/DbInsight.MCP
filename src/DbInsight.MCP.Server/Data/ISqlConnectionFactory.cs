using Microsoft.Data.SqlClient;

namespace DbInsight.MCP.Server.Data
{
    public interface ISqlConnectionFactory
    {
        Task<SqlConnection> CreateOpenConnectionAsync(
            CancellationToken cancellationToken = default);
    }
}
