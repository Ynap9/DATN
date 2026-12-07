using sh.be.domain.Module.Ai.Budgets.Entities;
using sh.be.domain.Module.Ai.Budgets.Services;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Ai
{
    public class ProjectAiBudgetTests
    {
        [Theory]
        [InlineData(null, 999999999L, false)]
        [InlineData(1000L, 999L, false)]
        [InlineData(1000L, 1000L, true)]
        [InlineData(1000L, 1200L, true)]
        [InlineData(0L, 0L, true)]
        public void IsExhausted_blocks_when_usage_reaches_limit(long? limit, long used, bool expected)
        {
            Assert.Equal(expected, ProjectAiBudgetDomainService.IsExhausted(limit, used));
        }

        [Fact]
        public void EnsureNotExhausted_throws_921()
        {
            var exception = Assert.Throws<UserFriendlyException>(() => ProjectAiBudgetDomainService.EnsureNotExhausted(10, 10));

            Assert.Equal(ErrorCodes.AiErrorProjectBudgetExhausted, exception.ErrorCode);
        }

        [Fact]
        public void Budget_rejects_negative_limit()
        {
            Assert.Throws<UserFriendlyException>(() => ProjectAiBudget.Create(1, -1, null, DateTime.Now));
        }
    }
}
