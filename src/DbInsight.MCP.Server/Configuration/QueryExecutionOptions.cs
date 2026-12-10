namespace DbInsight.MCP.Server.Configuration
{
    public sealed class QueryExecutionOptions
    {
        public const string SectionName = "QueryExecution";

        public int CommandTimeoutSeconds { get; set; } = 30;

        public int MaxRows { get; set; } = 1000;

        public int MaxResponseSizeBytes { get; set; } = 1_048_576;

        public int MaxQueryLength { get; set; } = 20_000;

        public int ExecutionTimeoutSeconds { get; set; } = 60;
    }
}
