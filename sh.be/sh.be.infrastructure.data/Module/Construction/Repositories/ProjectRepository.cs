using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Ai.ProjectConfigs.Entities;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.Interfaces;

namespace sh.be.infrastructure.data.Module.Construction.Repositories
{
    public class ProjectRepository : IProjectRepository
    {
        private readonly ShDbContext _shDbContext;

        public ProjectRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        public Task<Project?> FindByIdAsync(int id)
        {
            return _shDbContext.Projects.FirstOrDefaultAsync(p => p.Id == id);
        }

        // Đọc lại từ DB bỏ qua bản đã nạp trong context, dùng sau khi khoá dòng để thấy trạng thái đã commit
        public Task<Project?> FindByIdAsNoTrackingAsync(int id)
        {
            return _shDbContext.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        }

        public Task<bool> ExistsByNameAsync(string name, int? excludedId = null)
        {
            return _shDbContext.Projects.AnyAsync(p => p.Name == name && p.Id != excludedId);
        }

        // Có dự án (chưa xoá) có link Google Sheet chứa spreadsheetId; id Google dài cố định nên so chuỗi con không nhầm file
        public Task<bool> ExistsGoogleSheetInProjectAsync(string spreadsheetId)
        {
            return _shDbContext.Projects.AnyAsync(p => p.UrlGoogleSheetSync.Contains(spreadsheetId));
        }

        // Như ExistsGoogleSheetInProjectAsync nhưng bỏ qua dự án đang import
        public Task<bool> ExistsGoogleSheetInOtherProjectAsync(string spreadsheetId, int projectId)
        {
            return _shDbContext.Projects.AnyAsync(p => p.Id != projectId && p.UrlGoogleSheetSync.Contains(spreadsheetId));
        }

        public Task<List<Project>> GetWithEndedAtByStatusesAsync(IReadOnlyCollection<int> statuses)
        {
            return _shDbContext.Projects
                .Where(p => statuses.Contains(p.Status) && p.EndedAt != null)
                .OrderBy(p => p.Id)
                .ToListAsync();
        }

        public async Task<bool> TryLockDeadlineCheckAsync()
        {
            await _shDbContext.Database.OpenConnectionAsync();
            var lockResults = await _shDbContext.Database
                .SqlQueryRaw<int>(SqlServerConst.TRY_APP_LOCK_SQL, ProjectDeadlineConst.LOCK_NAME)
                .ToListAsync();
            var isLocked = lockResults[0] >= 0;
            if (!isLocked)
            {
                await _shDbContext.Database.CloseConnectionAsync();
            }
            return isLocked;
        }

        public async Task ReleaseDeadlineCheckLockAsync()
        {
            await _shDbContext.Database.ExecuteSqlRawAsync(SqlServerConst.RELEASE_APP_LOCK_SQL, ProjectDeadlineConst.LOCK_NAME);
            await _shDbContext.Database.CloseConnectionAsync();
        }

        public Task LockAsync(int id)
        {
            return _shDbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM [construction].[Project] WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}");
        }

        // Nạp lại dự án đã đọc từ trước bằng dữ liệu đã commit, dùng sau LockAsync để không ghi đè trạng thái người khác vừa đổi
        public Task ReloadAsync(Project project)
        {
            return _shDbContext.Entry(project).ReloadAsync();
        }

        public Task<bool> IsActiveLeaderAsync(int projectId, string userId)
        {
            return _shDbContext.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId
                && m.Role == RoleConstants.ROLE_LEADER && m.IsActive);
        }

        // Người dùng là thành viên đang hoạt động (mọi vai trò) của cặp dự án · loại văn bản
        public Task<bool> IsActivePairMemberAsync(int projectId, int documentTypeId, string userId)
        {
            return _shDbContext.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.UserId == userId && m.IsActive);
        }

        // Id các Leader đang hoạt động ở bất kỳ loại văn bản nào của dự án
        public Task<List<string>> GetActiveLeaderUserIdsAsync(int projectId)
        {
            return _shDbContext.ProjectMembers
                .Where(m => m.ProjectId == projectId && m.Role == RoleConstants.ROLE_LEADER && m.IsActive)
                .Select(m => m.UserId)
                .Distinct()
                .ToListAsync();
        }

        // Vai trò của người dùng ở mọi loại văn bản của dự án, kể cả đang tắt; người đã gỡ bị query filter loại
        public Task<List<string>> GetMemberRolesAsync(int projectId, string userId)
        {
            return _shDbContext.ProjectMembers
                .AsNoTracking()
                .Where(m => m.ProjectId == projectId && m.UserId == userId)
                .Select(m => m.Role)
                .Distinct()
                .ToListAsync();
        }

        // Đếm văn bản chưa kiểm / chưa QA đạt / tổng của dự án bằng một câu GROUP BY, kèm cờ QA để tính đủ điều kiện nghiệm thu
        public async Task<ProjectAcceptanceBlockers> CountAcceptanceBlockersAsync(int projectId, bool isQaEnabled)
        {
            return await _shDbContext.Submissions
                .Where(s => s.ProjectId == projectId)
                .GroupBy(s => s.ProjectId)
                .Select(g => new ProjectAcceptanceBlockers(
                    g.Count(s => s.StatusCheck != SubmissionConst.CHECKED),
                    g.Count(s => s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa != SubmissionConst.QA_PASSED),
                    g.Count(),
                    isQaEnabled))
                .FirstOrDefaultAsync()
                ?? new ProjectAcceptanceBlockers(0, 0, 0, isQaEnabled);
        }

        public Task<int> TryStartAcceptanceAsync(int projectId)
        {
            return _shDbContext.Projects
                .Where(p => p.Id == projectId && ProjectConst.ACCEPTANCE_START_STATUSES.Contains(p.Status))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, ProjectConst.ACCEPTING));
        }

        // Xoá mềm mọi dữ liệu phụ thuộc dự án, bảng con trước, gồm bảng Operation / Ai (cùng ShDbContext, cùng transaction người gọi); trả số dòng từng bảng
        public async Task<Dictionary<string, int>> SoftDeleteDependentsAsync(int projectId, string? deletedBy, DateTime deletedDate)
        {
            return new Dictionary<string, int>
            {
                [nameof(SubmissionQaLogField)] = await SoftDeleteAsync(_shDbContext.SubmissionQaLogFields
                    .Where(f => _shDbContext.SubmissionQaLogs.Any(l => l.Id == f.SubmissionQaLogId && l.ProjectId == projectId)), deletedBy, deletedDate),
                [nameof(SubmissionQaLog)] = await SoftDeleteAsync(_shDbContext.SubmissionQaLogs.Where(l => l.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(SubmissionLog)] = await SoftDeleteAsync(_shDbContext.SubmissionLogs.Where(l => l.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(SubmissionData)] = await SoftDeleteAsync(_shDbContext.SubmissionDatas.Where(d => d.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(SubmissionUser)] = await SoftDeleteAsync(_shDbContext.SubmissionUsers.Where(u => u.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(Submission)] = await SoftDeleteAsync(_shDbContext.Submissions.Where(s => s.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(QaTicket)] = await SoftDeleteAsync(_shDbContext.QaTickets.Where(t => t.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(QaReviewerAssignment)] = await SoftDeleteAsync(_shDbContext.QaReviewerAssignments.Where(a => a.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(QaReviewerMode)] = await SoftDeleteAsync(_shDbContext.QaReviewerModes.Where(m => m.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(QaSamplingConfig)] = await SoftDeleteAsync(_shDbContext.QaSamplingConfigs.Where(c => c.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(AssignmentTicketItem)] = await SoftDeleteAsync(_shDbContext.AssignmentTicketItems
                    .Where(i => _shDbContext.AssignmentTickets.Any(t => t.Id == i.AssignmentTicketId && t.ProjectId == projectId)), deletedBy, deletedDate),
                [nameof(AssignmentTicket)] = await SoftDeleteAsync(_shDbContext.AssignmentTickets.Where(t => t.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(ProjectMember)] = await SoftDeleteAsync(_shDbContext.ProjectMembers.Where(m => m.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(ProjectAiConfig)] = await SoftDeleteAsync(_shDbContext.ProjectAiConfigs.Where(c => c.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(ProjectDeadlineNotification)] = await SoftDeleteAsync(_shDbContext.ProjectDeadlineNotifications.Where(n => n.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(ProjectDocumentTypeDocumentField)] = await SoftDeleteAsync(_shDbContext.ProjectDocumentTypeDocumentFields.Where(pf => pf.ProjectId == projectId), deletedBy, deletedDate),
                [nameof(ProjectDocumentType)] = await SoftDeleteAsync(_shDbContext.ProjectDocumentTypes.Where(pd => pd.ProjectId == projectId), deletedBy, deletedDate),
            };
        }

        public void Add(Project project)
        {
            _shDbContext.Projects.Add(project);
        }

        public void Update(Project project)
        {
            _shDbContext.Projects.Update(project);
        }

        public Task<List<ProjectDocumentType>> GetDocumentTypesAsync(int projectId)
        {
            return _shDbContext.ProjectDocumentTypes
                .Where(pd => pd.ProjectId == projectId)
                .ToListAsync();
        }

        // Các dự án đang gắn loại văn bản (cặp chưa gỡ, dự án chưa xoá) và còn nhận trường mới (Đang triển khai / Hết hạn)
        public Task<List<ProjectDocumentType>> GetDocumentTypesByDocumentTypeIdAsync(int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypes
                .AsNoTracking()
                .Where(pd => pd.DocumentTypeId == documentTypeId
                    && _shDbContext.Projects.Any(p => p.Id == pd.ProjectId && ProjectConst.NEW_FIELD_STATUSES.Contains(p.Status)))
                .ToListAsync();
        }

        // Id các dự án (chưa xoá) đang gắn loại văn bản ở mọi trạng thái, tăng dần để khoá dòng Project theo cùng một thứ tự
        public Task<List<int>> GetProjectIdsByDocumentTypeIdAsync(int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypes
                .Where(pd => pd.DocumentTypeId == documentTypeId && _shDbContext.Projects.Any(p => p.Id == pd.ProjectId))
                .Select(pd => pd.ProjectId)
                .Distinct()
                .OrderBy(projectId => projectId)
                .ToListAsync();
        }

        // Thứ tự import lớn nhất theo dự án của loại văn bản, tính cả cấu hình đã xoá mềm để trường thêm sau không trùng thứ tự với dòng sẽ khôi phục
        public Task<Dictionary<int, int>> GetLastOrderFieldImportsAsync(int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypeDocumentFields
                .IgnoreQueryFilters()
                .Where(pf => pf.DocumentTypeId == documentTypeId)
                .GroupBy(pf => pf.ProjectId)
                .Select(g => new { ProjectId = g.Key, LastOrderFieldImport = g.Max(pf => pf.OrderFieldImport) })
                .ToDictionaryAsync(x => x.ProjectId, x => x.LastOrderFieldImport);
        }

        public Task<List<int>> GetDocumentTypeIdsAsync(int projectId)
        {
            return _shDbContext.ProjectDocumentTypes
                .Where(pd => pd.ProjectId == projectId)
                .Select(pd => pd.DocumentTypeId)
                .ToListAsync();
        }

        public Task<bool> ExistsDocumentTypeAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypes.AnyAsync(pd => pd.ProjectId == projectId && pd.DocumentTypeId == documentTypeId);
        }

        public Task<bool> ExistsActiveDocumentTypeAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypes.AnyAsync(pd => pd.ProjectId == projectId && pd.DocumentTypeId == documentTypeId
                && _shDbContext.Projects.Any(p => p.Id == projectId)
                && _shDbContext.DocumentTypes.Any(d => d.Id == documentTypeId));
        }

        // Tên các loại văn bản (trong danh sách cho trước) đã có văn bản chưa xoá trong dự án
        public Task<List<string>> GetDocumentTypeNamesHavingSubmissionsAsync(int projectId, List<int> documentTypeIds)
        {
            return _shDbContext.DocumentTypes
                .Where(d => documentTypeIds.Contains(d.Id)
                    && _shDbContext.Submissions.Any(s => s.ProjectId == projectId && s.DocumentTypeId == d.Id))
                .OrderBy(d => d.Name)
                .Select(d => d.Name)
                .ToListAsync();
        }

        public void AddDocumentTypes(IEnumerable<ProjectDocumentType> projectDocumentTypes)
        {
            _shDbContext.ProjectDocumentTypes.AddRange(projectDocumentTypes);
        }

        // Gỡ loại văn bản khỏi dự án = xoá mềm dòng gắn, để chọn lại thì khôi phục được
        public Task DeleteDocumentTypesAsync(int projectId, IReadOnlyCollection<int> documentTypeIds, string? deletedBy, DateTime deletedDate)
        {
            return SoftDeleteAsync(_shDbContext.ProjectDocumentTypes
                .Where(pd => pd.ProjectId == projectId && documentTypeIds.Contains(pd.DocumentTypeId)), deletedBy, deletedDate);
        }

        // Dòng gắn đã gỡ (xoá mềm) của các loại văn bản, có theo dõi để khôi phục
        public Task<List<ProjectDocumentType>> GetDeletedDocumentTypesAsync(int projectId, IReadOnlyCollection<int> documentTypeIds)
        {
            return _shDbContext.ProjectDocumentTypes
                .IgnoreQueryFilters()
                .Where(pd => pd.Deleted && pd.ProjectId == projectId && documentTypeIds.Contains(pd.DocumentTypeId))
                .ToListAsync();
        }

        public Task<List<ProjectDocumentTypeDocumentField>> GetDocumentFieldsAsync(int projectId)
        {
            return _shDbContext.ProjectDocumentTypeDocumentFields
                .Where(pf => pf.ProjectId == projectId)
                .ToListAsync();
        }

        public Task<List<ProjectDocumentTypeDocumentField>> GetDocumentFieldsAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypeDocumentFields
                .AsNoTracking()
                .Where(pf => pf.ProjectId == projectId && pf.DocumentTypeId == documentTypeId)
                .ToListAsync();
        }

        // Như GetDocumentFieldsAsync nhưng có tracking để sửa cột import rồi SaveChanges
        public Task<List<ProjectDocumentTypeDocumentField>> GetTrackedDocumentFieldsAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypeDocumentFields
                .Where(pf => pf.ProjectId == projectId && pf.DocumentTypeId == documentTypeId)
                .ToListAsync();
        }

        // Cấu hình (có theo dõi) của các trường ở dự án đang mở (Đang triển khai / Hết hạn); dự án đang nghiệm thu / đã xong giữ nguyên cấu hình
        public Task<List<ProjectDocumentTypeDocumentField>> GetOpenProjectDocumentFieldsAsync(IReadOnlyCollection<int> documentFieldIds)
        {
            return _shDbContext.ProjectDocumentTypeDocumentFields
                .Where(pf => documentFieldIds.Contains(pf.DocumentFieldId)
                    && _shDbContext.Projects.Any(p => p.Id == pf.ProjectId && ProjectConst.NEW_FIELD_STATUSES.Contains(p.Status)))
                .ToListAsync();
        }

        public void AddDocumentFields(IEnumerable<ProjectDocumentTypeDocumentField> projectDocumentFields)
        {
            _shDbContext.ProjectDocumentTypeDocumentFields.AddRange(projectDocumentFields);
        }

        // Xoá mềm cấu hình trường của các loại văn bản bị gỡ khỏi dự án; dòng đã xoá từ trước giữ mốc xoá cũ
        public Task DeleteDocumentFieldsAsync(int projectId, IReadOnlyCollection<int> documentTypeIds, string? deletedBy, DateTime deletedDate)
        {
            return SoftDeleteAsync(_shDbContext.ProjectDocumentTypeDocumentFields
                .Where(pf => pf.ProjectId == projectId && documentTypeIds.Contains(pf.DocumentTypeId)), deletedBy, deletedDate);
        }

        // Cấu hình trường đã xoá mềm của các loại văn bản, có theo dõi để khôi phục khi chọn lại loại
        public Task<List<ProjectDocumentTypeDocumentField>> GetDeletedDocumentFieldsAsync(int projectId, IReadOnlyCollection<int> documentTypeIds)
        {
            return _shDbContext.ProjectDocumentTypeDocumentFields
                .IgnoreQueryFilters()
                .Where(pf => pf.Deleted && pf.ProjectId == projectId && documentTypeIds.Contains(pf.DocumentTypeId))
                .ToListAsync();
        }

        // Đánh dấu xoá các dòng chưa xoá (query filter bỏ dòng đã xoá từ trước, giữ mốc xoá cũ) với cùng người và mốc xoá
        private static Task<int> SoftDeleteAsync<TEntity>(IQueryable<TEntity> query, string? deletedBy, DateTime deletedDate)
            where TEntity : class, ISoftDeleted
        {
            return query.ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Deleted, true)
                .SetProperty(e => e.DeletedBy, deletedBy)
                .SetProperty(e => e.DeletedDate, deletedDate));
        }
    }
}
