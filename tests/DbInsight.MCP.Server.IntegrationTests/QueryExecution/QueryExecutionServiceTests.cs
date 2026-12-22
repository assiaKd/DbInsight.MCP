using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.IntegrationTests.Fixtures;
using DbInsight.MCP.Server.Services.QueryExecution;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Xunit;

namespace DbInsight.MCP.Server.IntegrationTests.QueryExecution
{
    public sealed class QueryExecutionServiceTests(
        SqlServerFixture fixture)
        : IClassFixture<SqlServerFixture>
    {
        [Fact]
        public async Task Database_WhenConfigured_CanConnect()
        {
            await fixture.VerifyConnectionAsync();
        }

        [Fact]
        public async Task ExecuteAsync_WhenSelectIsValid_ReturnsSuccess()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT 1 AS Value");

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);
            Assert.False(result.IsTruncated);
            Assert.Equal(1, Assert.IsType<int>(result.Rows[0][0]));
        }

        [Fact]
        public async Task ExecuteAsync_WhenMultipleRowsExist_ReturnsAllRows()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                """
                SELECT Id, Name, Price
                FROM dbo.TestProducts
                ORDER BY Id
                """);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(3, result.RowCount);
            Assert.False(result.IsTruncated);

            Assert.Equal("Laptop", result.Rows[0][1]);
            Assert.Equal("Monitor", result.Rows[1][1]);
            Assert.Equal("Keyboard", result.Rows[2][1]);
        }

        [Fact]
        public async Task ExecuteAsync_WhenQueryReturnsColumns_ReturnsColumnMetadata()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT Id, Name, Price FROM dbo.TestProducts");

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(3, result.Columns.Count);
        }

        [Fact]
        public async Task ExecuteAsync_WhenColumnContainsNull_ReturnsNull()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                """
                SELECT Description, BinaryData
                FROM dbo.TestProducts
                WHERE Id = 2
                """);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);

            Assert.Null(result.Rows[0][0]);
            Assert.Null(result.Rows[0][1]);
        }

        [Fact]
        public async Task ExecuteAsync_WhenColumnContainsBinary_ReturnsBinaryData()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                """
        SELECT BinaryData
        FROM dbo.TestProducts
        WHERE Id = 1
        """);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);

            var binaryData = Assert.IsType<byte[]>(
                result.Rows[0][0]);

            Assert.Equal(
                new byte[] { 1, 2, 3 },
                binaryData);
        }

        [Fact]
        public async Task ExecuteAsync_WhenSqlSyntaxIsInvalid_ReturnsFailure()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT FROM");

            Assert.False(result.IsSuccess);
            Assert.NotNull(result.ErrorMessage);
            Assert.Contains(
                "Invalid SQL syntax",
                result.ErrorMessage);
        }

        [Fact]
        public async Task ExecuteAsync_WhenTableDoesNotExist_ReturnsFailure()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "SELECT * FROM dbo.NonExistentTable");

            Assert.False(result.IsSuccess);

            Assert.Equal(
                "The database could not execute the query.",
                result.ErrorMessage);
        }

        [Fact]
        public async Task ExecuteAsync_WhenStatementIsDelete_ReturnsFailure()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                "DELETE FROM dbo.TestProducts WHERE Id = -1");

            Assert.False(result.IsSuccess);

            Assert.Equal(
                "Only SELECT statements are allowed.",
                result.ErrorMessage);
        }

        [Fact]
        public async Task ExecuteAsync_WhenRowLimitExceeded_TruncatesResult()
        {
            var settings = new QueryExecutionOptions
            {
                MaxRows = 2
            };

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                """
                SELECT Id, Name
                FROM dbo.TestProducts
                ORDER BY Id
                """);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(2, result.RowCount);
            Assert.True(result.IsTruncated);
        }

        [Fact]
        public async Task ExecuteAsync_WhenResponseSizeExceeded_TruncatesResult()
        {
            var settings = new QueryExecutionOptions
            {
                MaxResponseSizeBytes = 1024
            };

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                """
                SELECT REPLICATE(
                    CAST(N'A' AS NVARCHAR(MAX)),
                    10000
                ) AS LargeValue
                """);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.True(result.IsTruncated);
            Assert.Equal(0, result.RowCount);
        }

        [Fact]
        public async Task ExecuteAsync_WhenBinaryResultIsSerialized_ReturnsBase64()
        {
            var settings = new QueryExecutionOptions();

            using var limiter = CreateLimiter(settings);

            var service = fixture.CreateQueryExecutionService(
                settings, limiter);

            var result = await service.ExecuteAsync(
                """
        SELECT BinaryData
        FROM dbo.TestProducts
        WHERE Id = 1
        """);

            Assert.True(result.IsSuccess, result.ErrorMessage);
            Assert.Equal(1, result.RowCount);

            var json = JsonSerializer.Serialize(result);

            using var document = JsonDocument.Parse(json);

            var binaryValue = document.RootElement
                .GetProperty("Rows")[0][0];

            Assert.Equal(JsonValueKind.String, binaryValue.ValueKind);
            Assert.Equal("AQID", binaryValue.GetString());
        }

        private static QueryConcurrencyLimiter CreateLimiter(
            QueryExecutionOptions settings)
        {
            return new QueryConcurrencyLimiter(
                Options.Create(settings));
        }
    }
}