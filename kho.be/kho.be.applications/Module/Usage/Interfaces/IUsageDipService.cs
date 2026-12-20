using kho.be.domain.Module.Usage.Entities;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IUsageDipService
    {
        byte[] BuildAuthenticationPdf(UsageCopy copy);
        Task<string> Build(UsageCopy copy, string? builtByUserId, Func<Task>? onStepDone = null);
    }
}
