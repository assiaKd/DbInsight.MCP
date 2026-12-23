using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Data;
using DbInsight.MCP.Server.Security;
using DbInsight.MCP.Server.Services;
using DbInsight.MCP.Server.Services.QueryExecution;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddUserSecrets<Program>(
    optional: true);
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddOptions<DatabaseOptions>()
    .BindConfiguration(DatabaseOptions.SectionName)
    .Validate(
        options => !string.IsNullOrWhiteSpace(
            options.ConnectionString),
        "Database connection string is required.")
    .Validate(
        options => options.CommandTimeoutSeconds > 0,
        "Command timeout must be positive.")
    .ValidateOnStart();

builder.Services
    .AddOptions<QueryExecutionOptions>()
    .BindConfiguration(QueryExecutionOptions.SectionName)
    .Validate(
        options => options.CommandTimeoutSeconds
            is >= 1 and <= 120,
        "Command timeout must be between 1 and 120 seconds.")
    .Validate(
        options => options.MaxRows
            is >= 1 and <= 10_000,
        "MaxRows must be between 1 and 10,000.")
    .Validate(
        options => options.MaxResponseSizeBytes
            is >= 1024 and <= 10_485_760,
        "Response size must be between 1 KiB and 10 MiB.")
    .Validate(
        options => options.MaxQueryLength
            is >= 1 and <= 100_000,
        "Query length must be between 1 and 100,000.")
      .Validate(options => options.ExecutionTimeoutSeconds
        is >= 1 and <= 300,
    "Execution timeout must be between 1 and 300 seconds.")
      .Validate(
    options => options.MaxConcurrentQueries
        is >= 1 and <= 100,
    "MaxConcurrentQueries must be between 1 and 100.")
.Validate(
    options => options.MaxQueuedQueries
        is >= 0 and <= 1000,
    "MaxQueuedQueries must be between 0 and 1000.")
.Validate(
    options => options.QueueTimeoutSeconds
        is >= 1 and <= 120,
    "Queue timeout must be between 1 and 120 seconds.")
    .ValidateOnStart();

builder.Services.AddSingleton<
    ISqlConnectionFactory,
    SqlConnectionFactory>();

builder.Services.AddSingleton<
    IDatabaseMetadataService,
    SqlServerMetadataService>();
builder.Services.AddSingleton<SqlQueryValidator>();
builder.Services.AddSingleton<
    IQueryExecutionService,
    QueryExecutionService>();
builder.Services.AddSingleton<QueryConcurrencyLimiter>();
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();
Console.Error.WriteLine(
    $"Configured MaxRows: {builder.Configuration["QueryExecution:MaxRows"]}");

using var host = builder.Build();

Console.Error.WriteLine("Starting host...");

await host.RunAsync();