using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;

namespace sh.be.domain.Module.Construction.Submissions.Repositories
{
    public interface ISubmissionRepository
    {
        Task<Submission?> FindByIdAsync(int id);
        Task<int> ClearSignedBySigningBatchAsync(int signingBatchId);
        Task<int> MarkSignedByFileUrlAsync(int representativeSubmissionId, int signingBatchId, string signedObjectKey, DateTime signedDate, IReadOnlyCollection<int> signableProjectStatuses);
        Task<List<ProjectStorageLinkState>> GetStorageLinkStatesAsync(int projectId);
        Task<ProjectStorageLinkState?> FindStorageLinkStateAsync(int projectId, string fileUrl);
        Task<int> MarkSourceReleasedByFileUrlAsync(int projectId, string fileUrl, DateTime releasedDate);
        Task<bool> AnySourceReleasedBySigningBatchAsync(int signingBatchId);
        Task<bool> IsSourceReleasedAsync(int submissionId);
        Task<List<int>> GetProjectIdsBySigningBatchAsync(int signingBatchId);
        Task<Submission?> FindByIdForUpdateAsync(int id);
        Task<List<Submission>> GetByIdsForUpdateAsync(List<int> ids);
        Task<int> SoftDeleteDatasBySubmissionIdsAsync(IReadOnlyCollection<int> submissionIds, string? deletedBy, DateTime deletedDate);
        Task<List<SubmissionData>> GetDatasBySubmissionIdAsync(int submissionId);
        void AddDatas(IEnumerable<SubmissionData> datas);
        void AddLog(SubmissionLog log);
        void AddQaLog(SubmissionQaLog log);
        void AddQaLogFields(IEnumerable<SubmissionQaLogField> fields);
        Task LockImportAsync(int projectId, int documentTypeId);
        Task<List<Submission>> GetByFileUrlAsync(string fileUrl);
        Task<List<ExistingSubmissionSnapshot>> GetSnapshotsAsync(int projectId, int documentTypeId);
        Task<List<SubmissionData>> GetDatasAsync(int projectId, int documentTypeId, IReadOnlyCollection<int> documentFieldIds);
        Task BulkInsertSubmissionsAsync(IList<Submission> submissions);
        Task BulkInsertDatasAsync(IList<SubmissionData> datas);
        Task BulkUpdateDatasAsync(IList<SubmissionData> datas);
        Task MarkDataModifiedAsync(IEnumerable<int> submissionIds, string? modifiedBy, DateTime modifiedDate);
    }
}
