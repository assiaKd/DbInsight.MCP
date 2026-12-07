using DbInsight.MCP.Server.Models;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DbInsight.MCP.Server.Security
{
    public sealed class SqlQueryValidator
    {
        public QueryValidationResult Validate(string? sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
            {
                return QueryValidationResult.Failure(
                    "SQL query cannot be empty.");
            }

            var parser = new TSql170Parser(
                initialQuotedIdentifiers: true);

            using var reader = new StringReader(sql);

            var fragment = parser.Parse(
                reader, out var errors);

            if (errors.Count > 0)
            {
                var errorMessage = string.Join(
                    "; ",
                    errors.Select(e =>
                        $"Line {e.Line}: {e.Message}"));

                return QueryValidationResult.Failure(
                    $"Invalid SQL syntax: {errorMessage}");
            }

            if (fragment is not TSqlScript script)
            {
                return QueryValidationResult.Failure(
                    "Invalid SQL script.");
            }

            if (script.Batches.Count != 1)
            {
                return QueryValidationResult.Failure(
                    "Only one SQL batch is allowed.");
            }

            var statements = script.Batches[0].Statements;

            if (statements.Count != 1)
            {
                return QueryValidationResult.Failure(
                    "Only one SQL statement is allowed.");
            }

            if (statements[0] is not SelectStatement select)
            {
                return QueryValidationResult.Failure(
                    "Only SELECT statements are allowed.");
            }

            if (select.Into is not null)
            {
                return QueryValidationResult.Failure(
                    "SELECT INTO is not allowed.");
            }

            return QueryValidationResult.Success();
        }
    }
}
