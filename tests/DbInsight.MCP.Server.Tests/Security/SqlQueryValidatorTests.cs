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


        [Theory]
        [InlineData(
    "SELECT * FROM OtherDatabase.dbo.Customers;",
    "Cross-database references are not allowed.")]
        [InlineData(
    "SELECT * FROM Server01.SalesDB.dbo.Customers;",
    "Linked server references are not allowed.")]
        [InlineData(
    "SELECT NEXT VALUE FOR dbo.OrderSequence;",
    "Sequence operations are not allowed.")]
        [InlineData(
    "SELECT * FROM OPENQUERY(MyServer, 'SELECT 1');",
    "OPENQUERY is not allowed.")]
        [InlineData(
    "SELECT * FROM OPENROWSET(BULK 'test.txt', SINGLE_CLOB) AS Data;",
    "OPENROWSET BULK is not allowed.")]
        public void Validate_WhenForbiddenSqlConstructIsUsed_ReturnsFailure(
    string sql,
    string expectedError)
        {
            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should().Contain(expectedError);
        }

    [Fact]
        public void Validate_WhenCteContainsCrossDatabaseReference_ReturnsFailure()
        {
            // Arrange
            const string sql = """
        WITH Customers AS
        (
            SELECT *
            FROM OtherDatabase.dbo.Customers
        )
        SELECT * FROM Customers;
        """;

            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Contain("Cross-database references are not allowed.");
        }
        [Fact]
        public void Validate_WhenPreviousQueryFailed_DoesNotRetainViolations()
        {
            // Arrange
            _sut.Validate(
                "SELECT * FROM OtherDatabase.dbo.Customers;");

            // Act
            var result = _sut.Validate("SELECT 1;");

            // Assert
            result.IsValid.Should().BeTrue();
            result.ErrorMessage.Should().BeNull();
        }

        [Theory]
        [InlineData("SELECT 1;\nGO")]
        [InlineData("SELECT 1;\ngo")]
        [InlineData("SELECT 1;\nGO 5")]
        [InlineData("SELECT 1;\nGO\nSELECT 2;")]
        public void Validate_WhenGoSeparatorIsUsed_ReturnsFailure(string sql)
        {
            var result = _sut.Validate(sql);

            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("GO batch separators are not allowed.");
        }

        [Theory]
        [InlineData("SELECT * FROM Person.Person WITH (NOLOCK);")]
        [InlineData("SELECT * FROM Person.Person WITH (TABLOCKX);")]
        [InlineData("SELECT * FROM Person.Person WITH (UPDLOCK);")]
        [InlineData("SELECT * FROM Person.Person WITH (HOLDLOCK);")]
        public void Validate_WhenTableHintIsUsed_ReturnsFailure(string sql)
        {
            var result = _sut.Validate(sql);

            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Contain("Table hints are not allowed.");
        }

        [Theory]
        [InlineData("SELECT 1 OPTION (MAXDOP 8);")]
        [InlineData("SELECT 1 OPTION (MAXRECURSION 0);")]
        [InlineData("SELECT 1 OPTION (RECOMPILE);")]
        public void Validate_WhenQueryHintIsUsed_ReturnsFailure( string sql)
        {
            var result = _sut.Validate(sql);

            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Be("Query hints are not allowed.");
        }

        [Theory]
        [InlineData("HASH")]
        [InlineData("LOOP")]
        [InlineData("MERGE")]
        public void Validate_WhenJoinHintIsUsed_ReturnsFailure(string joinHint)
        {
            var sql = $"""
        SELECT *
        FROM Sales.Customer c
        INNER {joinHint} JOIN Sales.SalesOrderHeader s
            ON c.CustomerID = s.CustomerID;
        """;

            var result = _sut.Validate(sql);

            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should()
                .Contain("Join hints are not allowed.");
        }

        [Theory]
        [InlineData("SELECT DB_NAME();")]
        [InlineData("SELECT DB_ID();")]
        [InlineData("SELECT @@VERSION;")]
        [InlineData("SELECT SERVERPROPERTY('ProductVersion');")]
        [InlineData("SELECT * FROM sys.tables;")]
        [InlineData("SELECT * FROM sys.columns;")]
        [InlineData("SELECT * FROM sys.databases;")]
        [InlineData("SELECT * FROM INFORMATION_SCHEMA.TABLES;")]
        [InlineData("SELECT 'GO';")]
        [InlineData("SELECT 1; -- GO")]
        [InlineData("SELECT 1; /* GO */")]
        public void Validate_WhenDeveloperDiscoveryQueryIsUsed_ReturnsSuccess(
    string sql)
        {
            var result = _sut.Validate(sql);

            result.IsValid.Should().BeTrue();
            result.ErrorMessage.Should().BeNull();
        }

        [Fact]
        public void Validate_WhenMultipleHintsAreUsed_ReturnsAllViolations()
        {
            // Arrange
            const string sql = """
        SELECT *
        FROM Sales.Customer c WITH (NOLOCK)
        INNER HASH JOIN Sales.SalesOrderHeader s
            ON c.CustomerID = s.CustomerID
        OPTION (MAXDOP 4);
        """;

            // Act
            var result = _sut.Validate(sql);

            // Assert
            result.IsValid.Should().BeFalse();

            result.ErrorMessage.Should()
                .Contain("Table hints are not allowed.")
                .And.Contain("Join hints are not allowed.")
                .And.Contain("Query hints are not allowed.");
        }

        [Theory]
        [InlineData("-- This is a comment")]
        [InlineData("/* This is a comment */")]
        public void Validate_WhenSqlContainsOnlyComments_ReturnsFailure(
    string sql)
        {
            var result = _sut.Validate(sql);

            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should().NotBeNullOrWhiteSpace();
        }
    }
    }
