using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Ai.Budgets.Services
{
    public static class ProjectAiBudgetDomainService
    {
        // Dùng chạm hạn mức là hết; hạn mức null là không giới hạn
        public static bool IsExhausted(long? tokenLimit, long usedTokens)
        {
            return tokenLimit.HasValue && usedTokens >= tokenLimit.Value;
        }

        public static void EnsureNotExhausted(long? tokenLimit, long usedTokens)
        {
            if (IsExhausted(tokenLimit, usedTokens))
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorProjectBudgetExhausted);
            }
        }
    }
}
