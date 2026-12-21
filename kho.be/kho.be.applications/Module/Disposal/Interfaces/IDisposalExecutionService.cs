using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Disposal.Dtos.DisposalProposal;

namespace kho.be.applications.Module.Disposal.Interfaces
{
    public interface IDisposalExecutionService
    {
        int Execute(int id, ExecuteDisposalProposalDto dto);
        Task<DisposalExecuteResultDto> RunFromTask(int proposalId, string userId, IBackgroundTaskProgress progress);
    }
}
