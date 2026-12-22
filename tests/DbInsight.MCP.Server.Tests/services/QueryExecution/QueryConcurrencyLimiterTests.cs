using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Services.QueryExecution;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbInsight.MCP.Server.Tests.Services.QueryExecution
{
    public sealed class QueryConcurrencyLimiterTests
    {
        private static QueryConcurrencyLimiter CreateLimiter(
            int maxConcurrentQueries = 1,
            int maxQueuedQueries = 1)
        {
            var options = Options.Create(
                new QueryExecutionOptions
                {
                    MaxConcurrentQueries = maxConcurrentQueries,
                    MaxQueuedQueries = maxQueuedQueries
                });

            return new QueryConcurrencyLimiter(options);
        }

        [Fact]
        public async Task AcquireAsync_WhenPermitAvailable_AcquiresPermit()
        {
            using var limiter = CreateLimiter();

            using var lease = await limiter.AcquireAsync();

            Assert.True(lease.IsAcquired);
        }

        [Fact]
        public async Task AcquireAsync_WhenConcurrencyLimitReached_QueuesRequest()
        {
            using var limiter = CreateLimiter(
                maxConcurrentQueries: 2);

            using var firstLease =
                await limiter.AcquireAsync();

            using var secondLease =
                await limiter.AcquireAsync();

            using var cts = new CancellationTokenSource();

            var pendingRequest = limiter
                .AcquireAsync(cts.Token)
                .AsTask();

            Assert.True(firstLease.IsAcquired);
            Assert.True(secondLease.IsAcquired);
            Assert.False(pendingRequest.IsCompleted);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await pendingRequest);
        }

        [Fact]
        public async Task AcquireAsync_WhenPermitReleased_GrantsPermitToWaitingRequest()
        {
            using var limiter = CreateLimiter();

            using var firstLease =
                await limiter.AcquireAsync();

            var pendingRequest = limiter
                .AcquireAsync()
                .AsTask();

            Assert.False(pendingRequest.IsCompleted);

            firstLease.Dispose();

            using var secondLease = await pendingRequest
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(secondLease.IsAcquired);
        }

        [Fact]
        public async Task AcquireAsync_WhenQueueFull_RejectsRequest()
        {
            using var limiter = CreateLimiter(
                maxConcurrentQueries: 1,
                maxQueuedQueries: 1);

            using var firstLease =
                await limiter.AcquireAsync();

            using var cts = new CancellationTokenSource();

            var queuedRequest = limiter
                .AcquireAsync(cts.Token)
                .AsTask();

            using var rejectedLease = await limiter
                .AcquireAsync()
                .AsTask()
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(queuedRequest.IsCompleted);
            Assert.False(rejectedLease.IsAcquired);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await queuedRequest);
        }

        [Fact]
        public async Task AcquireAsync_WhenQueueDisabled_RejectsRequest()
        {
            using var limiter = CreateLimiter(
                maxConcurrentQueries: 1,
                maxQueuedQueries: 0);

            using var firstLease =
                await limiter.AcquireAsync();

            using var secondLease = await limiter
                .AcquireAsync()
                .AsTask()
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(secondLease.IsAcquired);
        }

        [Fact]
        public async Task AcquireAsync_WhenQueuedRequestCancelled_RemovesRequestFromQueue()
        {
            using var limiter = CreateLimiter();

            using var firstLease =
                await limiter.AcquireAsync();

            using var cts = new CancellationTokenSource();

            var cancelledRequest = limiter
                .AcquireAsync(cts.Token)
                .AsTask();

            Assert.False(cancelledRequest.IsCompleted);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await cancelledRequest);

            var nextRequest = limiter
                .AcquireAsync()
                .AsTask();

            Assert.False(nextRequest.IsCompleted);

            firstLease.Dispose();

            using var nextLease = await nextRequest
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(nextLease.IsAcquired);
        }

        [Fact]
        public async Task AcquireAsync_WhenMultipleRequestsQueued_ProcessesOldestFirst()
        {
            using var limiter = CreateLimiter(
                maxConcurrentQueries: 1,
                maxQueuedQueries: 2);

            using var firstLease =
                await limiter.AcquireAsync();

            var secondRequest = limiter
                .AcquireAsync()
                .AsTask();

            var thirdRequest = limiter
                .AcquireAsync()
                .AsTask();

            Assert.False(secondRequest.IsCompleted);
            Assert.False(thirdRequest.IsCompleted);

            firstLease.Dispose();

            using var secondLease = await secondRequest
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(secondLease.IsAcquired);
            Assert.False(thirdRequest.IsCompleted);

            secondLease.Dispose();

            using var thirdLease = await thirdRequest
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(thirdLease.IsAcquired);
        }
    }
}