namespace DbInsight.MCP.Server.Models
{
    public sealed class TableInfo
    {
        public string SchemaName { get; init; } = string.Empty;

        public string TableName { get; init; } = string.Empty;

        public DateTime CreatedDate { get; init; }

        public DateTime ModifiedDate { get; init; }
    }
}
