using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Services;

namespace sh.be.domain.Module.Construction.Projects.Repositories
{
    public interface IProjectRepository
    {
        Task<Project?> FindByIdAsync(int id);
        Task<Project?> FindByIdAsNoTrackingAsync(int id);
        Task<bool> ExistsByNameAsync(string name, int? excludedId = null);
        Task<bool> ExistsGoogleSheetInProjectAsync(string spreadsheetId);
        Task<bool> ExistsGoogleSheetInOtherProjectAsync(string spreadsheetId, int projectId);
        Task<List<Project>> GetWithEndedAtByStatusesAsync(IReadOnlyCollection<int> statuses);
        Task<bool> TryLockDeadlineCheckAsync();
        Task ReleaseDeadlineCheckLockAsync();
        Task LockAsync(int id);
        Task ReloadAsync(Project project);
        Task<bool> IsActiveLeaderAsync(int projectId, string userId);
        Task<bool> IsActivePairMemberAsync(int projectId, int documentTypeId, string userId);
        Task<List<string>> GetActiveLeaderUserIdsAsync(int projectId);
        Task<List<string>> GetMemberRolesAsync(int projectId, string userId);
        Task<ProjectAcceptanceBlockers> CountAcceptanceBlockersAsync(int projectId, bool isQaEnabled);
        Task<int> TryStartAcceptanceAsync(int projectId);
        Task<Dictionary<string, int>> SoftDeleteDependentsAsync(int projectId, string? deletedBy, DateTime deletedDate);
        void Add(Project project);
        void Update(Project project);
        Task<List<ProjectDocumentType>> GetDocumentTypesAsync(int projectId);
        Task<List<ProjectDocumentType>> GetDocumentTypesByDocumentTypeIdAsync(int documentTypeId);
        Task<List<int>> GetProjectIdsByDocumentTypeIdAsync(int documentTypeId);
        Task<Dictionary<int, int>> GetLastOrderFieldImportsAsync(int documentTypeId);
        Task<List<int>> GetDocumentTypeIdsAsync(int projectId);
        Task<bool> ExistsDocumentTypeAsync(int projectId, int documentTypeId);
        Task<bool> ExistsActiveDocumentTypeAsync(int projectId, int documentTypeId);
        Task<List<string>> GetDocumentTypeNamesHavingSubmissionsAsync(int projectId, List<int> documentTypeIds);
        void AddDocumentTypes(IEnumerable<ProjectDocumentType> projectDocumentTypes);
        Task DeleteDocumentTypesAsync(int projectId, IReadOnlyCollection<int> documentTypeIds, string? deletedBy, DateTime deletedDate);
        Task<List<ProjectDocumentType>> GetDeletedDocumentTypesAsync(int projectId, IReadOnlyCollection<int> documentTypeIds);
        Task<List<ProjectDocumentTypeDocumentField>> GetDocumentFieldsAsync(int projectId);
        Task<List<ProjectDocumentTypeDocumentField>> GetDocumentFieldsAsync(int projectId, int documentTypeId);
        Task<List<ProjectDocumentTypeDocumentField>> GetTrackedDocumentFieldsAsync(int projectId, int documentTypeId);
        Task<List<ProjectDocumentTypeDocumentField>> GetOpenProjectDocumentFieldsAsync(IReadOnlyCollection<int> documentFieldIds);
        void AddDocumentFields(IEnumerable<ProjectDocumentTypeDocumentField> projectDocumentFields);
        Task DeleteDocumentFieldsAsync(int projectId, IReadOnlyCollection<int> documentTypeIds, string? deletedBy, DateTime deletedDate);
        Task<List<ProjectDocumentTypeDocumentField>> GetDeletedDocumentFieldsAsync(int projectId, IReadOnlyCollection<int> documentTypeIds);
    }
}
