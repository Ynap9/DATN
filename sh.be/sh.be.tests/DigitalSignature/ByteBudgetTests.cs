using sh.be.applications.Module.DigitalSignature.Implements;

namespace sh.be.tests.DigitalSignature
{
    public class ByteBudgetTests
    {
        [Fact]
        public async Task AcquireAsync_GrantsImmediatelyWhileBudgetRemains()
        {
            var budget = new ByteBudget(100);

            Assert.Equal(60, await budget.AcquireAsync(60, CancellationToken.None));
            Assert.Equal(40, await budget.AcquireAsync(40, CancellationToken.None));
        }

        [Fact]
        public async Task AcquireAsync_WaitsUntilBytesAreReleased()
        {
            var budget = new ByteBudget(100);
            await budget.AcquireAsync(80, CancellationToken.None);

            var waiting = budget.AcquireAsync(50, CancellationToken.None);

            Assert.False(waiting.IsCompleted);
            budget.Release(80);
            Assert.Equal(50, await waiting.WaitAsync(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task AcquireAsync_GrantsWholeBudgetToRequestLargerThanCapacity()
        {
            var budget = new ByteBudget(100);

            Assert.Equal(100, await budget.AcquireAsync(500, CancellationToken.None));
        }

        [Fact]
        public async Task AcquireAsync_ServesWaitersInArrivalOrder()
        {
            var budget = new ByteBudget(100);
            await budget.AcquireAsync(100, CancellationToken.None);
            var large = budget.AcquireAsync(90, CancellationToken.None);
            var small = budget.AcquireAsync(10, CancellationToken.None);

            budget.Release(10);

            Assert.False(large.IsCompleted);
            Assert.False(small.IsCompleted);
            budget.Release(90);
            await large.WaitAsync(TimeSpan.FromSeconds(5));
            await small.WaitAsync(TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task AcquireAsync_ThrowsWhenCancelledWhileWaiting()
        {
            var budget = new ByteBudget(100);
            await budget.AcquireAsync(100, CancellationToken.None);
            using var cancellation = new CancellationTokenSource();

            var waiting = budget.AcquireAsync(10, cancellation.Token);
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        }
    }
}
