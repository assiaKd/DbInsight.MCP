namespace DbInsight.MCP.Server.Models
{
    public sealed class DatabaseInfo
    {
        public string DatabaseName { get; init; } = string.Empty;
        public string ServerName { get; init; } = string.Empty;
        public string SqlServerVersion { get; init; } = string.Empty;
        public int TableCount { get; init; }
        public int ViewCount { get; init; }
        public int SchemaCount { get; init; }
    }
}
