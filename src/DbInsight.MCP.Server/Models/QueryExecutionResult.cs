namespace DbInsight.MCP.Server.Models;

public sealed record QueryExecutionResult
{
    public bool IsSuccess { get; private init; }

    public string? ErrorMessage { get; private init; }

    public IReadOnlyList<QueryColumnInfo> Columns
    { get; private init; } = [];

    public IReadOnlyList<object?[]> Rows
    { get; private init; } = [];

    public int RowCount => Rows.Count;

    public bool IsTruncated { get; private init; }

    public long ExecutionTimeMs { get; private init; }

    private QueryExecutionResult()
    {
    }

    public static QueryExecutionResult Success(
        IReadOnlyList<QueryColumnInfo> columns,
        IReadOnlyList<object?[]> rows,
        bool isTruncated,
        long executionTimeMs)
    {
        return new QueryExecutionResult
        {
            IsSuccess = true,
            Columns = columns,
            Rows = rows,
            IsTruncated = isTruncated,
            ExecutionTimeMs = executionTimeMs
        };
    }

    public static QueryExecutionResult Failure(
        string errorMessage)
    {
        return new QueryExecutionResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
    }
}