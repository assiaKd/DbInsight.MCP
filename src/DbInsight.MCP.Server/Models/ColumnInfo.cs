namespace DbInsight.MCP.Server.Models
{
    public sealed class ColumnInfo
    {
        public int ColumnId { get; init; }

        public string ColumnName { get; init; } = string.Empty;

        public string DataType { get; init; } = string.Empty;

        public int MaxLength { get; init; }

        public int Precision { get; init; }

        public int Scale { get; init; }

        public bool IsNullable { get; init; }

        public bool IsIdentity { get; init; }

        public bool IsPrimaryKey { get; init; }

        public bool IsComputed { get; init; }

        public string? DefaultValue { get; init; }
    }
}
