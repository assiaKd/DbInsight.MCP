using System.ComponentModel;
using DbInsight.MCP.Server.Models;
using DbInsight.MCP.Server.Services;
using ModelContextProtocol.Server;

namespace DbInsight.MCP.Server.Tools
{
    [McpServerToolType]
    public sealed class QueryTools(
        IQueryExecutionService queryExecutionService)
    {
        [McpServerTool(Name = "execute_query")]
        [Description(
            "Executes a read-only SQL SELECT query. " +
            "Returns column metadata, rows, row count, " +
            "execution time and truncation status. " +
            "Query execution is subject to safety, " +
            "timeout, row and response size limits.")]
        public async Task<QueryExecutionResult> ExecuteQueryAsync(
            [Description(
                "A single read-only SQL SELECT statement.")]
            string sql,
            CancellationToken cancellationToken = default)
        {
            return await queryExecutionService.ExecuteAsync(
                sql,
                cancellationToken);
        }
    }
}