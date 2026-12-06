namespace DbInsight.MCP.Server.Models
{
    public sealed class SchemaInfo
    {
        public string SchemaName { get; init; } = string.Empty;

        public int TableCount { get; init; }

        public int ViewCount { get; init; }
    }
}
