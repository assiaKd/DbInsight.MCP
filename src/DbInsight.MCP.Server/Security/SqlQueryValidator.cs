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

            var tokens = parser.GetTokenStream(reader, out var tokenErrors);

            if (tokens.Any(token =>
                    token.TokenType == TSqlTokenType.Go))
            {
                return QueryValidationResult.Failure(
                    "GO batch separators are not allowed.");
            }

            if (tokenErrors.Count > 0)
            {
                var errors = string.Join("; ",
                    tokenErrors.Select(error =>
                        $"Line {error.Line}: {error.Message}"));

                return QueryValidationResult.Failure(
                    $"Invalid SQL syntax: {errors}");
            }

            var fragment = parser.Parse(tokens, out var parseErrors);

            if (parseErrors.Count > 0)
            {
                var errorMessage = string.Join(
                    "; ",
                    parseErrors.Select(e =>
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
                    "Exactly one SQL batch is required.");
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


            var visitor = new SqlSecurityVisitor();

            select.Accept(visitor);

            if (visitor.Violations.Count > 0)
            {
                return QueryValidationResult.Failure(
                    string.Join("; ", visitor.Violations));
            }

            return QueryValidationResult.Success();
        }
    }
}
