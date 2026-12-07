using sh.be.applications.Base.Dtos.Ai;
using sh.be.applications.Module.Ai.Dtos.AiOcr;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;

namespace sh.be.applications.Module.Ai.Interfaces.Services
{
    public interface IAiOcrService
    {
        Task<AiOcrExtractResultDto> ExtractSubmission(int submissionId, CancellationToken cancellationToken);
        Task<ViewRunProjectAiOcrDto> RunProject(int projectId, RunProjectAiOcrDto dto);
        Task<AiOcrProjectResultDto> RunProjectFromJob(BackgroundTask backgroundTask, IBackgroundTaskProgress progress);
        Task<AiOcrSubmissionOutcomeDto> ProcessSubmissionInBatch(AiOcrBatchPlanDto plan, int submissionId, string editedMode, int backgroundTaskId, string userId, AiCallLeaseDto lease);
    }
}
