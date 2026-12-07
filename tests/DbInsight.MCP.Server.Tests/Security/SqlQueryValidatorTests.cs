using AwesomeAssertions;
using DbInsight.MCP.Server.Security;

namespace DbInsight.MCP.Server.Tests.Security
{
    public sealed class SqlQueryValidatorTests
    {
        private readonly SqlQueryValidator _sut = new();

        [Theory]
        [InlineData("SELECT 1;")]
        [InlineData("SELECT * FROM Person.Person;")]
        [InlineData("SELECT TOP 10 * FROM Person.Person;")]
        [InlineData("""
        SELECT p.BusinessEntityID
        FROM Person.Person p
        INNER JOIN Sales.Customer c
            ON p.BusinessEntityID = c.PersonID;
        """)]
        [InlineData("""
        WITH People AS
        (
            SELECT * FROM Person.Person
        )
        SELECT * FROM People;
        """)]
        [InlineData("""
        SELECT *
        FROM Production.Product
        WHERE ListPrice >
        (
            SELECT AVG(ListPrice)
            FROM Production.Product
        );
        """)]
        [InlineData("/* Comment */ SELECT 1;")]
        [InlineData("-- Comment\nSELECT 1;")]
        [InlineData("SELECT 'DELETE FROM Person.Person';")]
        public void Validate_WhenQueryIsAllowed_ReturnsSuccess(
            string sql)
        {
            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeTrue();
            result.ErrorMessage.Should().BeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("\t\r\n")]
        public void Validate_WhenQueryIsEmpty_ReturnsFailure(
            string? sql)
        {
            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("SQL query cannot be empty.");
        }

        [Theory]
        [InlineData("SELECT FROM Person.Person;")]
        [InlineData("SELECT * FROM;")]
        [InlineData("SELECT (1 + );")]
        [InlineData("SELECT * FROM Person.Person WHERE;")]
        public void Validate_WhenSyntaxIsInvalid_ReturnsFailure(
            string sql)
        {
            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .StartWith("Invalid SQL syntax:");
        }

        [Theory]
        [InlineData("DELETE FROM Person.Person;")]
        [InlineData("UPDATE Person.Person SET FirstName = 'Test';")]
        [InlineData("INSERT INTO dbo.Test (Id) VALUES (1);")]
        [InlineData("DROP TABLE Person.Person;")]
        [InlineData("TRUNCATE TABLE Person.Person;")]
        [InlineData("CREATE TABLE dbo.Test (Id INT);")]
        [InlineData("ALTER TABLE dbo.Test ADD Name VARCHAR(50);")]
        [InlineData("EXEC sp_help;")]
        [InlineData("DECLARE @Id INT = 1;")]
        [InlineData("""
        WITH People AS
        (
            SELECT * FROM Person.Person
        )
        DELETE FROM People;
        """)]
        [InlineData("SELEC 1;")]
        [InlineData("sp_help;")]
        public void Validate_WhenStatementIsNotSelect_ReturnsFailure(
            string sql)
        {
            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("Only SELECT statements are allowed.");
        }

        [Theory]
        [InlineData("SELECT 1; SELECT 2;")]
        [InlineData("SELECT 1; DROP TABLE dbo.Test;")]
        public void Validate_WhenMultipleStatementsExist_ReturnsFailure(
            string sql)
        {
            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("Only one SQL statement is allowed.");
        }

        [Fact]
        public void Validate_WhenMultipleBatchesExist_ReturnsFailure()
        {
            // Arrange
            const string sql = """
            SELECT 1;
            GO
            SELECT 2;
            """;

            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("Only one SQL batch is allowed.");
        }

        [Fact]
        public void Validate_WhenSelectIntoIsUsed_ReturnsFailure()
        {
            // Arrange
            const string sql = """
            SELECT *
            INTO dbo.PersonCopy
            FROM Person.Person;
            """;

            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("SELECT INTO is not allowed.");
        }
    }
}
