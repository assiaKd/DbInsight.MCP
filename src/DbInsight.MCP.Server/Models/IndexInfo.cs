namespace DbInsight.MCP.Server.Models
{
    public sealed class IndexInfo
    {
        public string IndexName { get; init; } = string.Empty;

        public string IndexType { get; init; } = string.Empty;

        public bool IsUnique { get; init; }

        public bool IsPrimaryKey { get; init; }

        public bool IsDisabled { get; init; }

        public string ColumnName { get; init; } = string.Empty;

        public int KeyOrdinal { get; init; }

        public bool IsIncludedColumn { get; init; }

        public bool IsDescending { get; init; }

        public string? FilterDefinition { get; init; }
    }
}
