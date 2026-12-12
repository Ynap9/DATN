using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Queries;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.infrastructure.data.Module.Core.Queries
{
    public class NotificationQuery : INotificationQuery
    {
        private readonly ShDbContext _shDbContext;

        public NotificationQuery(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Số văn bản khác nhau bị QA trả lại (lượt chấm Không đạt) trong khoảng, theo từng dự án × Leader đang hoạt động của dự án;
        // văn bản / dự án đã xoá bị query filter loại
        public async Task<List<QaReturnedDailyDto>> GetQaReturnedDailyAsync(DateTime fromDate, DateTime toDateExclusive)
        {
            var projectCounts = await (
                from log in _shDbContext.SubmissionQaLogs
                join submission in _shDbContext.Submissions on log.SubmissionId equals submission.Id
                where log.NewStatusQa == SubmissionConst.QA_FAILED && log.CreatedDate >= fromDate && log.CreatedDate < toDateExclusive
                select new { log.ProjectId, log.SubmissionId })
                .Distinct()
                .GroupBy(x => x.ProjectId)
                .Select(g => new { ProjectId = g.Key, SubmissionCount = g.Count() })
                .ToListAsync();
            if (projectCounts.Count == 0)
            {
                return [];
            }

            var projectIds = projectCounts.Select(p => p.ProjectId).ToList();
            var leaders = await (
                from member in _shDbContext.ProjectMembers
                join project in _shDbContext.Projects on member.ProjectId equals project.Id
                where projectIds.Contains(member.ProjectId) && member.Role == RoleConstants.ROLE_LEADER && member.IsActive
                select new { member.UserId, member.ProjectId, ProjectName = project.Name })
                .Distinct()
                .ToListAsync();

            var countByProjectId = projectCounts.ToDictionary(p => p.ProjectId, p => p.SubmissionCount);
            return leaders
                .Select(l => new QaReturnedDailyDto
                {
                    LeaderUserId = l.UserId,
                    ProjectName = l.ProjectName,
                    SubmissionCount = countByProjectId[l.ProjectId],
                })
                .ToList();
        }

        // Thông báo của người dùng, mới nhất trước; người không phải Admin không thấy tin của dự án Lưu trữ
        public async Task<BaseResponsePagingDto<ViewNotificationDto>> FindMyPaging(FindPagingMyNotificationDto dto, string userId)
        {
            var query = _shDbContext.UserNotifications.AsNoTracking().Where(n => n.UserId == userId).VisibleToReceiver(_shDbContext);
            if (dto.IsRead.HasValue)
            {
                query = query.Where(n => n.IsRead == dto.IsRead.Value);
            }
            if (!string.IsNullOrEmpty(dto.Type))
            {
                query = query.Where(n => n.Type == dto.Type);
            }
            if (dto.Types is { Count: > 0 })
            {
                query = query.Where(n => dto.Types.Contains(n.Type));
            }
            if (dto.ProjectId.HasValue)
            {
                query = query.Where(n => n.ProjectId == dto.ProjectId.Value);
            }
            if (dto.FromDate.HasValue)
            {
                var fromDate = dto.FromDate.Value.Date;
                query = query.Where(n => n.CreatedDate >= fromDate);
            }
            if (dto.ToDate.HasValue)
            {
                var toDateExclusive = dto.ToDate.Value.Date.AddDays(1);
                query = query.Where(n => n.CreatedDate < toDateExclusive);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(n => n.CreatedDate)
                .ThenByDescending(n => n.Id)
                .Paging(dto)
                .Select(n => new ViewNotificationDto
                {
                    Id = n.Id,
                    Type = n.Type,
                    Title = n.Title,
                    Body = n.Body,
                    ProjectId = n.ProjectId,
                    ProjectName = _shDbContext.Projects.Where(p => p.Id == n.ProjectId).Select(p => p.Name).FirstOrDefault(),
                    DocumentTypeId = n.DocumentTypeId,
                    DocumentTypeName = _shDbContext.DocumentTypes.Where(d => d.Id == n.DocumentTypeId).Select(d => d.Name).FirstOrDefault(),
                    BackgroundTaskId = n.BackgroundTaskId,
                    // Đạt / trượt không lưu riêng nên đọc lại từ tiêu đề; tin mới chỉ có trượt, tin đạt là dữ liệu đã lưu trước khi ngừng gửi
                    IsPassed = n.Type == NotificationConst.TYPE_QA_SAMPLE_CONCLUDED ? n.Title == NotificationConst.TITLE_QA_SAMPLE_PASSED : (bool?)null,
                    GroupCount = n.GroupCount,
                    IsRead = n.IsRead,
                    ReadDate = n.ReadDate,
                    CreatedDate = n.CreatedDate,
                })
                .ToListAsync();

            return new BaseResponsePagingDto<ViewNotificationDto>
            {
                Items = items,
                TotalItems = totalCount,
            };
        }

        // Văn bản trong payload kèm lượt QA Không đạt mới nhất (lý do, trường sai, lúc trả); văn bản đã xoá bị query filter loại
        public async Task<List<ViewReturnedSubmissionDto>> FindReturnedSubmissions(List<int> submissionIds)
        {
            var rows = await (
                from log in _shDbContext.SubmissionQaLogs
                join submission in _shDbContext.Submissions on log.SubmissionId equals submission.Id
                where submissionIds.Contains(log.SubmissionId) && log.NewStatusQa == SubmissionConst.QA_FAILED
                    && log.Id == _shDbContext.SubmissionQaLogs
                        .Where(l => l.SubmissionId == log.SubmissionId && l.NewStatusQa == SubmissionConst.QA_FAILED)
                        .Max(l => l.Id)
                orderby log.CreatedDate descending
                select new { LogId = log.Id, log.SubmissionId, submission.FileName, submission.Box, submission.ProfileRange, log.Reason, log.CreatedDate })
                .ToListAsync();

            var logIds = rows.Select(r => r.LogId).ToList();
            var wrongFields = await (
                from logField in _shDbContext.SubmissionQaLogFields
                join log in _shDbContext.SubmissionQaLogs on logField.SubmissionQaLogId equals log.Id
                where logIds.Contains(logField.SubmissionQaLogId)
                select new
                {
                    logField.SubmissionQaLogId,
                    logField.DocumentFieldId,
                    IsConfigured = _shDbContext.ProjectDocumentTypeDocumentFields.Any(pf => pf.ProjectId == log.ProjectId
                        && pf.DocumentTypeId == log.DocumentTypeId && pf.DocumentFieldId == logField.DocumentFieldId),
                })
                .ToListAsync();
            // Đọc trường ở truy vấn riêng vì IgnoreQueryFilters áp cho cả truy vấn; trường đã xoá chỉ hiện khi dự án đã chốt còn giữ cấu hình của nó
            var wrongFieldIds = wrongFields.Select(f => f.DocumentFieldId).Distinct().ToList();
            var fieldById = await _shDbContext.DocumentFields
                .IgnoreQueryFilters()
                .Where(field => wrongFieldIds.Contains(field.Id))
                .ToDictionaryAsync(field => field.Id, field => new { field.Name, field.Deleted });
            var fieldNamesByLogId = wrongFields
                .Where(f => fieldById.TryGetValue(f.DocumentFieldId, out var field) && (!field.Deleted || f.IsConfigured))
                .ToLookup(f => f.SubmissionQaLogId, f => fieldById[f.DocumentFieldId].Name);

            return rows
                .Select(r => new ViewReturnedSubmissionDto
                {
                    SubmissionId = r.SubmissionId,
                    FileName = r.FileName,
                    Box = r.Box,
                    ProfileRange = r.ProfileRange,
                    Reason = r.Reason,
                    FieldNames = fieldNamesByLogId[r.LogId].ToList(),
                    ReturnedDate = r.CreatedDate,
                })
                .ToList();
        }
    }
}
