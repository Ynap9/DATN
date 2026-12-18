using kho.be.applications.Module.Archive.Dtos.IntegrityCheck;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IIntegrityCheckService
    {
        List<GetListIntegrityCheckPlanDto> FindPlans();
        FindIntegrityCheckPlanByYearDto? FindPlanByYear(int year);
        int SavePlan(SaveIntegrityCheckPlanDto dto);
        List<GetListFondsCheckStatusDto> FindFondsCheckStatus();
        int StartRun(StartIntegrityCheckRunDto dto);
        Task<IntegrityCheckResultDto> CheckFromJob(int runId, string? userId, IBackgroundTaskProgress progress);
        void FailInterrupted(int runId);
        PagingResult<GetListIntegrityCheckRunDto> FindRunPaging(FindPagingIntegrityCheckRunDto dto);
        FindIntegrityCheckRunByIdDto FindRun(int runId);
        PagingResult<GetListIntegrityCheckErrorDto> FindRunErrors(int runId, FindPagingIntegrityCheckErrorDto dto);
        void MarkErrorFixed(long errorId, MarkIntegrityCheckErrorFixedDto dto);
        void SaveRunProposal(int runId, SaveIntegrityCheckProposalDto dto);
        byte[] ExportRunReport(int runId);
    }
}
