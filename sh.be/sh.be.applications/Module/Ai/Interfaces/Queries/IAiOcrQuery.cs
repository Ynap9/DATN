using sh.be.applications.Module.Ai.Dtos.AiOcr;

namespace sh.be.applications.Module.Ai.Interfaces.Queries
{
    public interface IAiOcrQuery
    {
        Task<List<AiOcrDocumentTypeNameDto>> GetProjectDocumentTypes(int projectId);
        Task<List<AiOcrCandidateDto>> GetCandidates(int projectId, List<int> documentTypeIds, List<int> ocrFieldIds);
        Task<AiOcrSubmissionDto?> FindBatchSubmission(int submissionId, List<int> ocrFieldIds);
    }
}
