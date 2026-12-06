namespace DbInsight.MCP.Server.Models
{
    public sealed class ForeignKeyInfo
    {
        public string ForeignKeyName { get; init; } = string.Empty;

        public string SourceSchema { get; init; } = string.Empty;

        public string SourceTable { get; init; } = string.Empty;

        public string SourceColumn { get; init; } = string.Empty;

        public string TargetSchema { get; init; } = string.Empty;

        public string TargetTable { get; init; } = string.Empty;

        public string TargetColumn { get; init; } = string.Empty;

        public int ColumnOrder { get; init; }

        public string DeleteAction { get; init; } = string.Empty;

        public string UpdateAction { get; init; } = string.Empty;
    }
}
