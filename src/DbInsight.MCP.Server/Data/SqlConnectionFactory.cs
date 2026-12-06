using DbInsight.MCP.Server.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace DbInsight.MCP.Server.Data
{
    public sealed class SqlConnectionFactory(
    IOptions<DatabaseOptions> options)
    : ISqlConnectionFactory
    {
        public async Task<SqlConnection> CreateOpenConnectionAsync(
            CancellationToken cancellationToken = default)
        {
            var connection = new SqlConnection(
                options.Value.ConnectionString);

            try
            {
                await connection.OpenAsync(cancellationToken);

                return connection;
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }
    }
}
