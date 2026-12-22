using DbInsight.MCP.Server.Configuration;
using Microsoft.Extensions.Options;
using System.Threading.RateLimiting;

namespace DbInsight.MCP.Server.Services.QueryExecution
{
    public sealed class QueryConcurrencyLimiter : IDisposable
    {
        private readonly ConcurrencyLimiter _limiter;

        public QueryConcurrencyLimiter(
            IOptions<QueryExecutionOptions> options)
        {
            var settings = options.Value;

            _limiter = new ConcurrencyLimiter(
                new ConcurrencyLimiterOptions
                {
                    PermitLimit = settings.MaxConcurrentQueries,
                    QueueLimit = settings.MaxQueuedQueries,
                    QueueProcessingOrder =
                        QueueProcessingOrder.OldestFirst
                });
        }

        public ValueTask<RateLimitLease> AcquireAsync(
            CancellationToken cancellationToken = default)
        {
            return _limiter.AcquireAsync(
                permitCount: 1,
                cancellationToken: cancellationToken);
        }

        public void Dispose()
        {
            _limiter.Dispose();
        }
    }
}