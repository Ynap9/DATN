using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.applications.Module.Core.Interfaces.Queries;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Services;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.infrastructure.data.Module.Core.Queries
{
    public class BackgroundTaskQuery : IBackgroundTaskQuery
    {
        private readonly ShDbContext _shDbContext;

        public BackgroundTaskQuery(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Danh sách tác vụ trong phạm vi người xem, mới nhất trước
        public async Task<BaseResponsePagingDto<ViewBackgroundTaskDto>> FindPaging(FindPagingBackgroundTaskDto dto, string? leaderUserId)
        {
            var query = FilterByViewer(_shDbContext.BackgroundTasks.AsNoTracking(), leaderUserId);
            if (!string.IsNullOrEmpty(dto.Kind))
            {
                query = query.Where(t => t.Kind == dto.Kind);
            }
            if (dto.Status.HasValue)
            {
                query = query.Where(t => t.Status == dto.Status.Value);
            }
            if (dto.ProjectId.HasValue)
            {
                query = query.Where(t => t.ProjectId == dto.ProjectId.Value);
            }
            if (dto.DocumentTypeId.HasValue)
            {
                query = query.Where(t => t.DocumentTypeId == dto.DocumentTypeId.Value);
            }
            if (dto.FromDate.HasValue)
            {
                var fromDate = dto.FromDate.Value.Date;
                query = query.Where(t => t.CreatedDate >= fromDate);
            }
            if (dto.ToDate.HasValue)
            {
                var toDateExclusive = dto.ToDate.Value.Date.AddDays(1);
                query = query.Where(t => t.CreatedDate < toDateExclusive);
            }

            var totalCount = await query.CountAsync();
            var rows = await query
                .OrderByDescending(t => t.CreatedDate)
                .ThenByDescending(t => t.Id)
                .Paging(dto)
                .Select(t => new
                {
                    t.ParametersJson,
                    Task = new ViewBackgroundTaskDto
                    {
                        Id = t.Id,
                        Kind = t.Kind,
                        Status = t.Status,
                        ProjectId = t.ProjectId,
                        ProjectName = _shDbContext.Projects.Where(p => p.Id == t.ProjectId).Select(p => p.Name).FirstOrDefault(),
                        DocumentTypeId = t.DocumentTypeId,
                        DocumentTypeName = _shDbContext.DocumentTypes.Where(d => d.Id == t.DocumentTypeId).Select(d => d.Name).FirstOrDefault(),
                        CreatedByUserId = t.CreatedByUserId,
                        CreatedByFullName = _shDbContext.Users.Where(u => u.Id == t.CreatedByUserId).Select(u => u.FullName).FirstOrDefault(),
                        Attempt = t.Attempt,
                        MaxAttempts = t.MaxAttempts,
                        Progress = t.Progress,
                        ProgressText = t.ProgressText,
                        ErrorMessage = t.ErrorMessage,
                        CreatedDate = t.CreatedDate,
                        StartedDate = t.StartedDate,
                        FinishedDate = t.FinishedDate,
                    },
                })
                .ToListAsync();

            foreach (var row in rows)
            {
                row.Task.Title = BackgroundTaskDomainService.BuildTitle(row.Task.Kind, row.ParametersJson);
            }
            return new BaseResponsePagingDto<ViewBackgroundTaskDto>
            {
                Items = rows.Select(row => row.Task).ToList(),
                TotalItems = totalCount,
            };
        }

        // Chi tiết tác vụ trong phạm vi người xem; ErrorDetail chỉ trả cho Admin
        public async Task<FindBackgroundTaskByIdDto?> FindById(int id, string? leaderUserId)
        {
            var isAdmin = leaderUserId == null;
            var backgroundTask = await FilterByViewer(_shDbContext.BackgroundTasks.AsNoTracking(), leaderUserId)
                .Where(t => t.Id == id)
                .Select(t => new FindBackgroundTaskByIdDto
                {
                    Id = t.Id,
                    Kind = t.Kind,
                    Status = t.Status,
                    ProjectId = t.ProjectId,
                    ProjectName = _shDbContext.Projects.Where(p => p.Id == t.ProjectId).Select(p => p.Name).FirstOrDefault(),
                    DocumentTypeId = t.DocumentTypeId,
                    DocumentTypeName = _shDbContext.DocumentTypes.Where(d => d.Id == t.DocumentTypeId).Select(d => d.Name).FirstOrDefault(),
                    CreatedByUserId = t.CreatedByUserId,
                    CreatedByFullName = _shDbContext.Users.Where(u => u.Id == t.CreatedByUserId).Select(u => u.FullName).FirstOrDefault(),
                    Attempt = t.Attempt,
                    MaxAttempts = t.MaxAttempts,
                    Progress = t.Progress,
                    ProgressText = t.ProgressText,
                    ErrorMessage = t.ErrorMessage,
                    CreatedDate = t.CreatedDate,
                    StartedDate = t.StartedDate,
                    FinishedDate = t.FinishedDate,
                    ParametersJson = t.ParametersJson,
                    ResultJson = t.ResultJson,
                    HangfireJobId = t.HangfireJobId,
                    ErrorDetail = isAdmin ? t.ErrorDetail : null,
                    HeartbeatDate = t.HeartbeatDate,
                })
                .FirstOrDefaultAsync();
            if (backgroundTask != null)
            {
                backgroundTask.Title = BackgroundTaskDomainService.BuildTitle(backgroundTask.Kind, backgroundTask.ParametersJson);
            }
            return backgroundTask;
        }

        // Leader chỉ thấy tác vụ có dự án mà mình là Leader đang hoạt động; tác vụ không gắn dự án chỉ Admin thấy
        private IQueryable<BackgroundTask> FilterByViewer(IQueryable<BackgroundTask> query, string? leaderUserId)
        {
            if (leaderUserId == null)
            {
                return query;
            }
            // Dự án Lưu trữ chỉ Admin thấy
            return query.Where(t => t.ProjectId != null
                && _shDbContext.Projects.Any(p => p.Id == t.ProjectId && p.Status != ProjectConst.ARCHIVED)
                && _shDbContext.ProjectMembers.Any(m => m.ProjectId == t.ProjectId
                    && m.UserId == leaderUserId && m.Role == RoleConstants.ROLE_LEADER && m.IsActive));
        }
    }
}
