

using AwesomeAssertions;
using DbInsight.MCP.Server.Models;

namespace DbInsight.MCP.Server.Tests.Models
{
    public sealed class QueryValidationResultTests
    {
        [Fact]
        public void Success_ReturnsValidResultWithoutError()
        {
            // Act
            var result = QueryValidationResult.Success();

            // Assert
            result.IsValid.Should().BeTrue();
            result.ErrorMessage.Should().BeNull();
        }

        [Fact]
        public void Failure_ReturnsInvalidResultWithError()
        {
            // Arrange
            const string error = "Invalid SQL query.";

            // Act
            var result = QueryValidationResult.Failure(error);

            // Assert
            result.IsValid.Should().BeFalse();
            result.ErrorMessage.Should().Be(error);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void Failure_WhenErrorIsInvalid_ThrowsArgumentException(
            string? error)
        {
            // Act
            var act = () => QueryValidationResult.Failure(error!);

            // Assert
            act.Should().Throw<ArgumentException>();
        }
    }
}
