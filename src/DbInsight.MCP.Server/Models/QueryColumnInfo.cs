namespace DbInsight.MCP.Server.Models;

public sealed record QueryColumnInfo(
    string ColumnName,
    string DataType,
    int Ordinal);
