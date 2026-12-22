# DbInsight.MCP Integration Tests

## Prerequisites

- .NET 10 SDK
- SQL Server
- Dedicated `DbInsight_IntegrationTests` database
- Read-only SQL Server account
- Initialized `dbo.TestProducts` test table

Docker is not required.

## Configuration

Configure the following User Secrets key in the integration test project:

`IntegrationTests:ConnectionString`

The connection string must target the dedicated integration test database.

Never commit database credentials to source control.

## Running tests

Run integration tests from the solution root:

`dotnet test tests/DbInsight.MCP.Server.IntegrationTests`

Run the complete test suite:

`dotnet test`

## Test coverage

- SQL query execution
- SQL validation and security restrictions
- NULL and binary data handling
- Base64 JSON serialization
- Response size and row limits
- Concurrency control
- Queue saturation and rejection
- Queue timeout
- Execution deadline during connection acquisition
- Cancellation propagation
- Permit release
- Queue and execution timeout separation

## Database lifecycle

The integration test database is persistent and initialized separately.

Tests use read-only credentials and do not modify the test dataset.

## Known limitations

Execution timeout and active execution cancellation are currently tested using a delayed connection factory. Cancellation during an actively running SQL command or data reader requires additional coverage.