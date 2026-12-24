# DbInsight.MCP

[![CI](https://github.com/assiaKd/DbInsight.MCP/actions/workflows/ci.yml/badge.svg)](https://github.com/assiaKd/DbInsight.MCP/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![Database](https://img.shields.io/badge/Database-SQL%20Server-blue)
![MCP](https://img.shields.io/badge/Protocol-MCP-blue)

A local Model Context Protocol (MCP) server built with .NET 10 that enables AI assistants to explore SQL Server databases and execute controlled, read-only SQL queries.

DbInsight.MCP bridges AI clients and relational databases, allowing developers to discover schemas, understand relationships, generate ER diagrams from live metadata, and analyze data without manually navigating database structures.

## Features

- Database, schema, table, column, foreign key and index discovery.
- Read-only SQL query execution with AST-based validation using Microsoft SQL ScriptDom.
- Bounded result processing using sequential database reads, row limits and response-size budgets.
- Configurable concurrency limits, bounded FIFO queue and separate queue and execution timeouts.
- Cancellation propagation and asynchronous resource disposal.
- Sanitized query execution errors and startup configuration validation.
- Local STDIO transport for compatible MCP clients, including Codex and MCP Inspector.
- Unit and SQL Server integration tests, with automated builds and unit tests through GitHub Actions.

## Architecture

```mermaid
flowchart TD
    A[AI Client / MCP Inspector] <-->|MCP over STDIO| B[MCP Server]
    B --> C[DatabaseTools]
    B --> D[QueryTools]
    C --> E[SqlServerMetadataService]
    D --> F[QueryExecutionService]
    F --> G[SqlQueryValidator]
    G --> H[SqlSecurityVisitor]
    F --> I[QueryConcurrencyLimiter]
    F --> J[QueryResultReader]
    F --> K[ResponseSizeBudget]
    J --> K
    E --> L[SqlConnectionFactory]
    F --> L
    L --> M[(SQL Server)]
```

The MCP tools provide the protocol-facing interface. Metadata discovery and query execution are delegated to dedicated services. SQL validation, concurrency control and result processing are separated from the transport layer.

### Technology stack

| Component | Technology |
|---|---|
| Runtime | .NET 10 / C# |
| AI integration | Model Context Protocol, MCP .NET SDK |
| Database | Microsoft SQL Server |
| Data access | Microsoft.Data.SqlClient, Dapper |
| SQL parsing | Microsoft.SqlServer.TransactSql.ScriptDom |
| Concurrency | System.Threading.RateLimiting |
| Testing | xUnit v3 (unit), xUnit v2 (integration) |
| CI | GitHub Actions |

## Available MCP tools

| Tool | Parameters | Description |
|---|---|---|
| `get_database_info` | None | Database name, version and object counts. |
| `get_schemas` | None | Schemas containing user tables or views and their counts. |
| `get_tables` | `schemaName` (optional) | User tables, optionally filtered by schema. |
| `get_table_schema` | `schemaName`, `tableName` | Column types, nullability, primary keys, identity columns and defaults. |
| `get_foreign_keys` | `schemaName`, `tableName` | Incoming and outgoing foreign keys, referenced columns and cascading actions. |
| `get_indexes` | `schemaName`, `tableName` | Index types, key and included columns, uniqueness and filters. |
| `execute_query` | `sql` | Executes a validated SELECT statement and returns bounded results. |

## Security model

DbInsight.MCP uses defense in depth. SQL validation is an additional safeguard, not a replacement for database permissions.

1. Reject empty or oversized SQL input before execution.
2. Tokenize and parse SQL using ScriptDom; reject syntax errors, GO separators, multiple batches and multiple statements.
3. Accept only SELECT statements and inspect their abstract syntax tree (AST).
4. Reject SELECT INTO, sequence operations, explicit database and linked-server object references, external rowset operations, and table, join and query hints covered by the visitor.
5. Execute using a dedicated, least-privilege SQL Server account.
6. Apply resource limits and return sanitized database execution errors.

Use a dedicated account with SELECT permissions only on the objects intended for AI access, plus the metadata permissions needed for discovery. For a disposable sample database, `db_datareader` and `VIEW DEFINITION` are convenient starting points. Do not use an administrator account or grant write, DDL or broad execution permissions. Review effective permissions, including those inherited through roles and granted on individual objects.

Query results and metadata are intentionally exposed to the connected AI client. Use non-sensitive sample data for demonstrations. Keep credentials out of source control and do not expose this local server directly to untrusted remote clients.

## Resource management

| Setting | Default | Purpose |
|---|---:|---|
| `Database:CommandTimeoutSeconds` | 30 | Metadata command timeout (seconds) |
| `QueryExecution:CommandTimeoutSeconds` | 30 | SQL command timeout (seconds) |
| `MaxRows` | 1000 | Maximum returned rows |
| `MaxResponseSizeBytes` | 1048576 | Query result JSON budget (1 MiB) |
| `MaxQueryLength` | 20000 | Maximum SQL input length (characters) |
| `ExecutionTimeoutSeconds` | 60 | Overall execution cancellation deadline (seconds) |
| `MaxConcurrentQueries` | 5 | Concurrent query execution permits |
| `MaxQueuedQueries` | 10 | Maximum queued query requests |
| `QueueTimeoutSeconds` | 10 | Maximum queue wait (seconds) |

Except where qualified, the settings above belong to the `QueryExecution` configuration section. Invalid settings are rejected at application startup.

The execution service uses `CommandBehavior.SequentialAccess` and bounded value reading to avoid eagerly materializing large database values. A response budget limits accumulated results, and a final JSON serialization check provides additional protection. The result includes column metadata, rows, row count, elapsed execution time and truncation status.

The concurrency limiter uses oldest-first queue processing. Requests are rejected when the queue is full or its waiting deadline expires. Cancellation tokens are propagated to database operations, and leases, readers, commands and connections are disposed when execution ends.

## Getting started

### Prerequisites

- .NET 10 SDK
- A reachable SQL Server instance and a database to explore (for example, AdventureWorks)
- A dedicated read-only SQL Server account
- An MCP-compatible client, or Node.js/npm for MCP Inspector

### 1. Clone and build

```bash
git clone https://github.com/assiaKd/DbInsight.MCP.git
cd DbInsight.MCP
dotnet restore
dotnet build --configuration Release --no-restore
```

### 2. Configure the database connection

Store the connection string in .NET User Secrets for local development. If the server project does not already have a UserSecretsId, initialize it first:

```bash
dotnet user-secrets init --project src/DbInsight.MCP.Server
```

Then configure your connection string, replacing the placeholders with your own values:

```bash
dotnet user-secrets set "Database:ConnectionString" "Server=YOUR_SERVER;Database=YOUR_DATABASE;User ID=YOUR_READ_ONLY_USER;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=False;" --project src/DbInsight.MCP.Server
```

Use a trusted SQL Server certificate. User Secrets are intended for local development and are not an encrypted production secret store. Avoid exposing real credentials in shell history, screenshots or logs.

The non-secret defaults are stored in `src/DbInsight.MCP.Server/appsettings.json`, which is copied to the build and publish output directories.

### 3. Run the server

```bash
dotnet run --project src/DbInsight.MCP.Server --configuration Release --no-build
```

The server communicates through standard input and output. It does not expose an HTTP endpoint. Diagnostic logging is directed to standard error to avoid interfering with MCP messages.

## Connect an AI client

### Codex

Build the server first, then register it with the Codex CLI using the absolute path to the compiled DLL:

```bash
codex mcp add dbinsight -- dotnet "ABSOLUTE_PATH_TO_REPOSITORY/src/DbInsight.MCP.Server/bin/Release/net10.0/DbInsight.MCP.Server.dll"
```

Alternatively, a compatible Codex configuration can use the following TOML entry. Set `cwd` to the directory containing the compiled DLL and `appsettings.json`:

```toml
[mcp_servers.dbinsight]
command = "dotnet"
args = ["ABSOLUTE_PATH_TO_SERVER_DLL"]
cwd = "ABSOLUTE_PATH_TO_SERVER_OUTPUT_DIRECTORY"
```

Restart the client if necessary and verify that the tools are available. Client configuration and CLI availability depend on the installed Codex version. The explicit working directory ensures the non-secret configuration file can be loaded.

### MCP Inspector

```bash
npx @modelcontextprotocol/inspector
```

Select STDIO transport, use `dotnet` as the command and provide the absolute path to the compiled server DLL as its argument. Launch the Inspector from the server output directory so the child process can inherit the appropriate working directory. Connect and inspect the available tools.

## Example AI prompts

With AdventureWorks or a similar sample database connected:

- List all schemas and summarize their purposes.
- Explain the columns and indexes of `Sales.SalesOrderHeader`.
- Discover the foreign key relationships between sales orders and customers.
- Generate a Mermaid ER diagram using actual database metadata.
- Calculate total sales by year using a read-only SQL query.

Example query for AdventureWorks:

```sql
SELECT TOP (10)
    SalesOrderID,
    OrderDate,
    TotalDue
FROM Sales.SalesOrderHeader
ORDER BY TotalDue DESC;
```

ER diagrams are generated by the AI client from discovered metadata; they are not a separate server-side rendering feature.

## Testing

Build the solution:

```bash
dotnet build --configuration Release
```

Run unit tests:

```bash
dotnet run --project tests/DbInsight.MCP.Server.Tests/DbInsight.MCP.Server.Tests.csproj --configuration Release --no-build
```

Run integration tests after configuring the integration test project's own User Secrets and required SQL Server test database according to its fixture:

```bash
dotnet test tests/DbInsight.MCP.Server.IntegrationTests/DbInsight.MCP.Server.IntegrationTests.csproj --configuration Release
```

The test suite covers SQL validation and query execution behavior, including result limits and supported data types. GitHub Actions restores and builds the solution and executes the unit tests on Linux. SQL Server integration tests currently run locally and are not executed by CI.

## Repository structure

```text
DbInsight.MCP/
├── .github/workflows/ci.yml
├── src/
│   └── DbInsight.MCP.Server/
│       ├── Configuration/
│       ├── Data/
│       ├── Models/
│       ├── Security/
│       ├── Services/
│       │   └── QueryExecution/
│       ├── Tools/
│       ├── Program.cs
│       └── appsettings.json
└── tests/
    ├── DbInsight.MCP.Server.Tests/
    └── DbInsight.MCP.Server.IntegrationTests/
```

## Live Demonstrations

### AI-powered database architecture discovery

ER diagram generated by an AI client using actual
SQL Server metadata retrieved through DbInsight.MCP.

![Database ER diagram](docs/images/mermaid-diagram.png)

### AI-powered business intelligence

Natural language sales analysis using secure,
read-only SQL query execution through DbInsight.MCP.

![Sales analysis](docs/images/sales-analysis.png)

## Known limitations

- SQL Server only; local STDIO transport only.
- AST validation uses a denylist and is not a complete SQL sandbox. Views, synonyms, functions and database configuration can introduce indirect access paths; least-privilege permissions remain essential.
- Query execution limits do not bound all metadata operations or concurrent SQL parsing.
- The response-size budget applies to the serialized query result, not total process memory or the entire MCP protocol message.
- Cancellation deadlines request cancellation; they do not guarantee instantaneous termination of database operations.
- No remote authentication, authorization or multi-tenant isolation.
- SQL Server integration tests are not currently automated in CI.

## Future enhancements

Potential improvements include containerized integration testing, OpenTelemetry observability, additional database providers, and authenticated remote MCP transport. These are outside the initial local MVP scope.

## Author

Developed by [Assia Kassid](https://github.com/assiaKd) as a .NET and AI integration portfolio project focused on secure database access and resource-conscious backend engineering.
