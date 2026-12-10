using DbInsight.MCP.Server.Models;

namespace DbInsight.MCP.Server.Services
{
    public interface IQueryExecutionService
    {
        Task<QueryExecutionResult> ExecuteAsync(
            string sql,
            CancellationToken cancellationToken = default);
    }
}