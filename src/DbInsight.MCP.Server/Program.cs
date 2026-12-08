using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Data;
using DbInsight.MCP.Server.Security;
using DbInsight.MCP.Server.Services;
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

builder.Services.AddSingleton<
    ISqlConnectionFactory,
    SqlConnectionFactory>();

builder.Services.AddSingleton<
    IDatabaseMetadataService,
    SqlServerMetadataService>();
builder.Services.AddSingleton<SqlQueryValidator>();
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();