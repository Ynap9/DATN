using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Construction.DocumentTypes.Entities;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.infrastructure.data.Module.Operation.Repositories
{
    public class ProjectMemberRepository : IProjectMemberRepository
    {
        private readonly ShDbContext _shDbContext;

        public ProjectMemberRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        public Task<Project?> FindProjectAsync(int projectId)
        {
            return _shDbContext.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId);
        }

        public Task<DocumentType?> FindDocumentTypeAsync(int documentTypeId)
        {
            return _shDbContext.DocumentTypes.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentTypeId);
        }

        public Task<bool> IsDocumentTypeInProjectAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.ProjectDocumentTypes.AnyAsync(p => p.ProjectId == projectId && p.DocumentTypeId == documentTypeId);
        }

        public Task<ProjectMember?> FindByIdAsync(int id)
        {
            return _shDbContext.ProjectMembers.FirstOrDefaultAsync(m => m.Id == id);
        }

        public Task<List<ProjectMember>> FindByIdsAsync(int projectId, List<int> memberIds)
        {
            return _shDbContext.ProjectMembers
                .Where(m => m.ProjectId == projectId && memberIds.Contains(m.Id))
                .ToListAsync();
        }

        public Task<ProjectMember?> FindActiveLeaderAsync(int projectId, int documentTypeId, string userId)
        {
            return _shDbContext.ProjectMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.UserId == userId
                    && m.Role == RoleConstants.ROLE_LEADER && m.IsActive);
        }

        public async Task<HashSet<string>> GetMemberUserIdsAsync(int projectId, int documentTypeId)
        {
            var userIds = await _shDbContext.ProjectMembers
                .Where(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId)
                .Select(m => m.UserId)
                .ToListAsync();
            return userIds.ToHashSet();
        }

        // Thành viên đang hoạt động của cặp; không truyền loại văn bản thì lấy mọi loại của dự án
        public Task<List<ProjectMember>> GetActiveMembersAsync(int projectId, int? documentTypeId)
        {
            return _shDbContext.ProjectMembers
                .AsNoTracking()
                .Where(m => m.ProjectId == projectId && (documentTypeId == null || m.DocumentTypeId == documentTypeId) && m.IsActive)
                .ToListAsync();
        }

        public Task<List<ProjectMember>> GetRemovedMembersAsync(int projectId, int documentTypeId, List<string> userIds)
        {
            return _shDbContext.ProjectMembers
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.Deleted && userIds.Contains(m.UserId))
                .ToListAsync();
        }

        public async Task AddRangeAsync(IEnumerable<ProjectMember> projectMembers)
        {
            await _shDbContext.ProjectMembers.AddRangeAsync(projectMembers);
            try
            {
                await _shDbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Có người vừa được thêm bởi thao tác khác, hãy tải lại");
            }
        }

        // Dòng thành viên chưa gỡ của người dùng ở các dự án chưa xoá có trạng thái thuộc danh sách, theo (dự án, loại văn bản) tăng dần để gỡ theo cùng một thứ tự
        public Task<List<ProjectMember>> GetMembersOfUserAsync(string userId, IReadOnlyCollection<int> projectStatuses)
        {
            return _shDbContext.ProjectMembers
                .Where(m => m.UserId == userId && _shDbContext.Projects.Any(p => p.Id == m.ProjectId && projectStatuses.Contains(p.Status)))
                .OrderBy(m => m.ProjectId)
                .ThenBy(m => m.DocumentTypeId)
                .ToListAsync();
        }

        public Task<List<AssignmentTicket>> GetActiveAssignmentTicketsAsync(int projectId, int documentTypeId, string userId, string role)
        {
            return _shDbContext.AssignmentTickets
                .Where(t => t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.AssigneeUserId == userId
                    && t.Role == role && t.Status == AssignmentConst.STATUS_ACTIVE)
                .ToListAsync();
        }

        // Xoá cứng dòng giữ Data chưa kiểm / bị trả của phiếu, điều kiện xét lại lúc xoá; trả số dòng xoá thật
        public Task<int> ReleaseEntryNotCheckedAsync(int assignmentTicketId)
        {
            // UPDLOCK như DeleteUnfinishedHoldersAsync: Check đang ghi dở thì chờ nó xong (READ_COMMITTED_SNAPSHOT đọc thường thấy bản cũ "chưa kiểm")
            var lockedSubmissions = _shDbContext.Submissions.FromSqlRaw(SqlServerConst.LOCK_SUBMISSIONS_SQL);
            return _shDbContext.SubmissionUsers
                .Where(u => u.TicketId == assignmentTicketId && u.Role == RoleConstants.ROLE_DATA
                    && lockedSubmissions.Any(s => s.Id == u.SubmissionId
                        && (s.StatusCheck == SubmissionConst.NOT_CHECKED || s.StatusCheck == SubmissionConst.RETURNED)))
                .ExecuteDeleteAsync();
        }

        public Task<List<QaTicket>> GetOpenQaTicketsAsync(int projectId, int documentTypeId, string userId)
        {
            return _shDbContext.QaTickets
                .Where(t => t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.QaUserId == userId
                    && (t.Status == QaAssignmentConst.TICKET_STATUS_WAITING || t.Status == QaAssignmentConst.TICKET_STATUS_ACTIVE
                        || t.Status == QaAssignmentConst.TICKET_STATUS_REJECTED))
                .ToListAsync();
        }

        public Task<List<QaTicket>> GetOpenSampleTicketsByDataTicketsAsync(IReadOnlyCollection<int> dataTicketIds)
        {
            return _shDbContext.QaTickets
                .Where(t => t.Mode == QaAssignmentConst.MODE_SAMPLE && t.DataTicketId != null && dataTicketIds.Contains(t.DataTicketId.Value)
                    && (t.Status == QaAssignmentConst.TICKET_STATUS_WAITING || t.Status == QaAssignmentConst.TICKET_STATUS_ACTIVE
                        || t.Status == QaAssignmentConst.TICKET_STATUS_REJECTED))
                .ToListAsync();
        }

        public Task<int> CountKeptDocumentsAsync(string role, IReadOnlyCollection<int> ticketIds)
        {
            return _shDbContext.SubmissionUsers.CountAsync(u => u.Role == role && ticketIds.Contains(u.TicketId));
        }

        public async Task<List<QaReviewerAssignment>> GetReviewerAssignmentsOfMemberAsync(int projectId, int documentTypeId, string role, string userId)
        {
            var assignments = _shDbContext.QaReviewerAssignments.Where(a => a.ProjectId == projectId && a.DocumentTypeId == documentTypeId);
            if (role == RoleConstants.ROLE_DATA)
            {
                return await assignments.Where(a => a.DataUserId == userId).ToListAsync();
            }
            if (role == RoleConstants.ROLE_QA)
            {
                return await assignments.Where(a => a.QaUserId == userId).ToListAsync();
            }
            return [];
        }

        // Vai trò của từng người dùng còn tồn tại (tài khoản đã xoá mềm không có trong kết quả, coi như không tồn tại)
        public async Task<Dictionary<string, List<string>>> GetUserRoleNamesAsync(IEnumerable<string> userIds)
        {
            var distinctUserIds = userIds.Distinct().ToList();
            var existingUserIds = await _shDbContext.Users
                .Where(u => distinctUserIds.Contains(u.Id) && !u.Deleted)
                .Select(u => u.Id)
                .ToListAsync();
            var userRoles = await (from ur in _shDbContext.UserRoles
                                   join r in _shDbContext.Roles on ur.RoleId equals r.Id
                                   where distinctUserIds.Contains(ur.UserId)
                                   select new { ur.UserId, r.Name }).Distinct().ToListAsync();
            var roleNamesByUser = userRoles.ToLookup(x => x.UserId, x => x.Name);
            return existingUserIds.ToDictionary(userId => userId, userId => roleNamesByUser[userId].ToList());
        }
    }
}
