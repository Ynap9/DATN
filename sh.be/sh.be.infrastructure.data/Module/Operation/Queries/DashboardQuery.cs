using AutoMapper;
using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Operation.Dtos.Dashboard;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.domain.Module.Operation.Dashboards.Services;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Module.Construction.Queries;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;

namespace sh.be.infrastructure.data.Module.Operation.Queries
{
    public class DashboardQuery : BaseQuery, IDashboardQuery
    {
        public DashboardQuery(ShDbContext shDbContext, IMapper mapper) : base(shDbContext, mapper)
        {
        }

        // Số văn bản theo (trạng thái kiểm, trạng thái QA, dự án có QA, còn người giữ Data); dataHolderUserId khác null thì chỉ văn bản người đó giữ Data
        public async Task<List<DashboardDocumentCount>> FindDocumentCounts(List<SubmissionPairDto>? pairs, string? dataHolderUserId)
        {
            var rows = await (from s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs)
                              join p in _shDbContext.Projects.AsNoTracking() on s.ProjectId equals p.Id
                              where dataHolderUserId == null || _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id
                                  && u.Role == RoleConstants.ROLE_DATA && u.UserId == dataHolderUserId)
                              select new
                              {
                                  s.StatusCheck,
                                  s.StatusQa,
                                  p.IsQaEnabled,
                                  HasDataHolder = _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA),
                              })
                .GroupBy(x => new { x.StatusCheck, x.StatusQa, x.IsQaEnabled, x.HasDataHolder })
                .Select(g => new { g.Key.StatusCheck, g.Key.StatusQa, g.Key.IsQaEnabled, g.Key.HasDataHolder, Count = g.Count() })
                .ToListAsync();
            return rows.Select(r => new DashboardDocumentCount(r.StatusCheck, r.StatusQa, r.IsQaEnabled, r.HasDataHolder, r.Count)).ToList();
        }

        // Văn bản đang Đã kiểm, gộp theo ngày của lượt đưa vào Đã kiểm gần nhất (không có lượt nào → Date = null)
        public Task<List<DashboardDayCountDto>> FindLastCheckedDays(List<SubmissionPairDto>? pairs)
        {
            return (from s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs)
                    join p in _shDbContext.Projects.AsNoTracking() on s.ProjectId equals p.Id
                    where s.StatusCheck == SubmissionConst.CHECKED
                    select new
                    {
                        LastDate = _shDbContext.SubmissionLogs
                            .Where(l => l.SubmissionId == s.Id && l.NewStatus == SubmissionConst.CHECKED && l.OldStatus != SubmissionConst.CHECKED)
                            .Max(l => l.CreatedDate),
                    })
                .GroupBy(x => x.LastDate.HasValue ? x.LastDate.Value.Date : (DateTime?)null)
                .Select(g => new DashboardDayCountDto { Date = g.Key, Count = g.Count() })
                .ToListAsync();
        }

        // Văn bản đang Đã kiểm + QA đạt, gộp theo ngày của lượt QA thật chuyển sang QA đạt gần nhất (lượt tự đạt theo mẫu bỏ; không có lượt nào → Date = null)
        public Task<List<DashboardDayCountDto>> FindLastQaPassedDays(List<SubmissionPairDto>? pairs)
        {
            return (from s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs)
                    join p in _shDbContext.Projects.AsNoTracking() on s.ProjectId equals p.Id
                    where s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_PASSED
                    select new
                    {
                        LastDate = _shDbContext.SubmissionQaLogs
                            .Where(q => q.SubmissionId == s.Id && q.NewStatusQa == SubmissionConst.QA_PASSED && q.OldStatusQa != SubmissionConst.QA_PASSED
                                && !q.IsAutoPassed)
                            .Max(q => q.CreatedDate),
                    })
                .GroupBy(x => x.LastDate.HasValue ? x.LastDate.Value.Date : (DateTime?)null)
                .Select(g => new DashboardDayCountDto { Date = g.Key, Count = g.Count() })
                .ToListAsync();
        }

        public Task<List<SubmissionPairDto>> FindQaEnabledPairs()
        {
            return (from pd in _shDbContext.ProjectDocumentTypes.AsNoTracking()
                    join p in _shDbContext.Projects.AsNoTracking() on pd.ProjectId equals p.Id
                    where p.IsQaEnabled
                    select new SubmissionPairDto { ProjectId = pd.ProjectId, DocumentTypeId = pd.DocumentTypeId })
                .ToListAsync();
        }

        // Cặp người gọi đang là Leader: dòng Leader chưa gỡ, đang bật, dự án chưa xoá, không Lưu trữ (chỉ Admin thấy)
        public Task<List<DashboardProjectPairDto>> FindLeaderPairs(string leaderUserId)
        {
            return (from m in _shDbContext.ProjectMembers.AsNoTracking()
                    join p in _shDbContext.Projects.AsNoTracking() on m.ProjectId equals p.Id
                    where m.UserId == leaderUserId && m.Role == RoleConstants.ROLE_LEADER && m.IsActive && p.Status != ProjectConst.ARCHIVED
                    orderby p.Name, m.DocumentTypeId
                    select new DashboardProjectPairDto { ProjectId = p.Id, ProjectName = p.Name, DocumentTypeId = m.DocumentTypeId, IsQaEnabled = p.IsQaEnabled })
                .ToListAsync();
        }

        public Task<List<DashboardProjectDto>> FindProjects(List<int>? statuses, List<int>? projectIds)
        {
            return _shDbContext.Projects
                .AsNoTracking()
                .Where(p => (statuses == null || statuses.Contains(p.Status)) && (projectIds == null || projectIds.Contains(p.Id)))
                .Select(p => new DashboardProjectDto { Id = p.Id, IsQaEnabled = p.IsQaEnabled })
                .ToListAsync();
        }

        // Dự án người dùng có dòng thành viên, trừ dự án Lưu trữ (chỉ Admin thấy); includeRemoved thì tính cả dòng đã gỡ (vẫn được tiền phần đã làm)
        public Task<List<int>> FindMemberProjectIds(string userId, bool includeRemoved)
        {
            var members = includeRemoved ? _shDbContext.ProjectMembers.IgnoreQueryFilters() : _shDbContext.ProjectMembers;
            return (from m in members.AsNoTracking()
                    join p in _shDbContext.Projects.AsNoTracking() on m.ProjectId equals p.Id
                    where m.UserId == userId && p.Status != ProjectConst.ARCHIVED
                    select p.Id)
                .Distinct()
                .ToListAsync();
        }

        // Cặp người dùng có dòng thành viên (kể cả đã gỡ: vẫn tính phần đã làm), trừ dự án Lưu trữ; phạm vi trang chủ Nhập liệu / QA
        public Task<List<SubmissionPairDto>> FindStaffPairs(string userId)
        {
            return (from m in _shDbContext.ProjectMembers.IgnoreQueryFilters().AsNoTracking()
                    join p in _shDbContext.Projects.AsNoTracking() on m.ProjectId equals p.Id
                    where m.UserId == userId && p.Status != ProjectConst.ARCHIVED
                    select new SubmissionPairDto { ProjectId = m.ProjectId, DocumentTypeId = m.DocumentTypeId })
                .Distinct()
                .ToListAsync();
        }

        // Nhân viên Data (dòng chưa gỡ) của các cặp người này đang là Leader hoạt động, mỗi cặp một dòng; bỏ dự án Lưu trữ
        public Task<List<DashboardManagedMemberDto>> FindPairDataMembers(string leaderUserId)
        {
            return _shDbContext.ProjectMembers
                .AsNoTracking()
                .Where(m => m.Role == RoleConstants.ROLE_DATA && _shDbContext.Projects.Any(p => p.Id == m.ProjectId && p.Status != ProjectConst.ARCHIVED)
                    && _shDbContext.ProjectMembers.Any(l => l.ProjectId == m.ProjectId
                    && l.DocumentTypeId == m.DocumentTypeId && l.UserId == leaderUserId && l.Role == RoleConstants.ROLE_LEADER && l.IsActive))
                .Select(m => new DashboardManagedMemberDto
                {
                    UserId = m.UserId,
                    UserName = _shDbContext.Users.Where(u => u.Id == m.UserId).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == m.UserId).Select(u => u.FullName).FirstOrDefault(),
                    ProjectId = m.ProjectId,
                    DocumentTypeId = m.DocumentTypeId,
                })
                .ToListAsync();
        }

        // Văn bản chưa Đã kiểm mà từng người đang giữ Data trong các cặp
        public Task<Dictionary<string, int>> CountHoldingNotChecked(List<SubmissionPairDto> pairs, List<string> userIds)
        {
            return (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                    join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on u.SubmissionId equals s.Id
                    where u.Role == RoleConstants.ROLE_DATA && userIds.Contains(u.UserId) && s.StatusCheck != SubmissionConst.CHECKED
                    group u by u.UserId into g
                    select new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);
        }

        // Văn bản bị trả mà người dùng đang giữ Data, kèm số lần bị trả của lượt giữ hiện tại
        public Task<List<DashboardHeldReturnedDto>> FindHeldReturned(string userId)
        {
            return (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                    join s in _shDbContext.Submissions.AsNoTracking() on u.SubmissionId equals s.Id
                    join p in _shDbContext.Projects.AsNoTracking() on s.ProjectId equals p.Id
                    where u.UserId == userId && u.Role == RoleConstants.ROLE_DATA && s.StatusCheck == SubmissionConst.RETURNED && p.Status != ProjectConst.ARCHIVED
                    orderby s.Id
                    select new DashboardHeldReturnedDto { SubmissionId = s.Id, ProjectId = s.ProjectId, DocumentTypeId = s.DocumentTypeId, ReturnCount = u.ReturnCount })
                .ToListAsync();
        }

        // Văn bản chờ người dùng chấm (đang giữ QA, Đã kiểm, chưa chấm) theo cặp; kiểm lại = đã từng có lượt Không đạt
        public Task<List<DashboardQaWaitingDto>> FindQaWaiting(string userId)
        {
            return (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                    join s in _shDbContext.Submissions.AsNoTracking() on u.SubmissionId equals s.Id
                    join p in _shDbContext.Projects.AsNoTracking() on s.ProjectId equals p.Id
                    where u.UserId == userId && u.Role == RoleConstants.ROLE_QA && p.Status != ProjectConst.ARCHIVED
                        && s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_NOT_REVIEWED
                    select new
                    {
                        s.ProjectId,
                        s.DocumentTypeId,
                        IsRechecked = _shDbContext.SubmissionQaLogs.Any(q => q.SubmissionId == s.Id && q.NewStatusQa == SubmissionConst.QA_FAILED),
                    })
                .GroupBy(x => new { x.ProjectId, x.DocumentTypeId })
                .Select(g => new DashboardQaWaitingDto
                {
                    ProjectId = g.Key.ProjectId,
                    DocumentTypeId = g.Key.DocumentTypeId,
                    Count = g.Count(),
                    RecheckedCount = g.Count(x => x.IsRechecked),
                })
                .ToListAsync();
        }

        // Ngày tạo đợt QA còn mở (đang chấm hoặc bị từ chối chờ chấm lại) cũ nhất của người dùng
        public Task<DateTime?> FindOldestOpenQaBatchDate(string userId)
        {
            return (from t in _shDbContext.QaTickets.AsNoTracking()
                    join p in _shDbContext.Projects.AsNoTracking() on t.ProjectId equals p.Id
                    where t.QaUserId == userId && p.Status != ProjectConst.ARCHIVED
                        && (t.Status == QaAssignmentConst.TICKET_STATUS_ACTIVE || t.Status == QaAssignmentConst.TICKET_STATUS_REJECTED)
                    select t.CreatedDate)
                .MinAsync();
        }

        public Task<int> CountFailedBackgroundTasks(DateTime fromDate, DateTime toDateExclusive)
        {
            return _shDbContext.BackgroundTasks
                .AsNoTracking()
                .CountAsync(t => t.Status == BackgroundTaskConst.STATUS_FAILED && t.FinishedDate >= fromDate && t.FinishedDate < toDateExclusive);
        }
    }
}
