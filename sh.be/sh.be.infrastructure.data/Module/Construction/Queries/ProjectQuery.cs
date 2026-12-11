using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Construction.Dtos.Project;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.BaseRequest;
using System.Text.Json;

namespace sh.be.infrastructure.data.Module.Construction.Queries
{
    public class ProjectQuery : BaseQuery, IProjectQuery
    {
        public ProjectQuery(ShDbContext shDbContext, IMapper mapper) : base(shDbContext, mapper)
        {
        }

        // Danh sách dự án: Admin mọi dự án, còn lại dự án mình là thành viên chưa gỡ; link chỉ Admin / Leader của chính dự án đó thấy
        public Task<List<GetListProjectDto>> GetList(string userId, bool isAdmin)
        {
            return _shDbContext.Projects
                .AsNoTracking()
                .Where(p => isAdmin || (p.Status != ProjectConst.ARCHIVED && _shDbContext.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == userId)))
                .OrderByDescending(p => p.CreatedDate)
                .ThenByDescending(p => p.Id)
                .Select(p => new GetListProjectDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    StartedAt = p.StartedAt,
                    EndedAt = p.EndedAt,
                    Status = p.Status,
                    UrlGoogleSheetSync = isAdmin || _shDbContext.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == userId && m.Role == RoleConstants.ROLE_LEADER)
                        ? p.UrlGoogleSheetSync
                        : null,
                    IsQaEnabled = p.IsQaEnabled,
                })
                .ToListAsync();
        }

        // Dropdown dự án: Admin mọi dự án, còn lại dự án mình là thành viên chưa gỡ
        public Task<List<GetListProjectDropDownDto>> GetProjectDropDown(string userId, bool isAdmin)
        {
            return _shDbContext.Projects
                .AsNoTracking()
                .Where(p => isAdmin || (p.Status != ProjectConst.ARCHIVED && _shDbContext.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == userId)))
                .OrderBy(p => p.Name)
                .ProjectTo<GetListProjectDropDownDto>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        // Paging cặp (dự án, loại văn bản): Admin mọi cặp, còn lại cặp mình là thành viên; Admin / Leader xem số tổng, Data / QA xem số văn bản mình giữ.
        // Lấy trang cặp trước rồi đếm cho đúng các cặp của trang bằng GROUP BY, số câu SQL cố định
        public async Task<BaseResponsePagingDto<GetListProjectPairDto>> FindPaging(FindPagingProjectDto dto, string userId, bool isAdmin)
        {
            var query = from pd in _shDbContext.ProjectDocumentTypes.AsNoTracking()
                        join p in _shDbContext.Projects on pd.ProjectId equals p.Id
                        join d in _shDbContext.DocumentTypes on pd.DocumentTypeId equals d.Id into documentTypes
                        from d in documentTypes.DefaultIfEmpty()
                        // Dự án Lưu trữ chỉ Admin thấy
                        where isAdmin || (p.Status != ProjectConst.ARCHIVED
                            && _shDbContext.ProjectMembers.Any(m => m.ProjectId == pd.ProjectId && m.DocumentTypeId == pd.DocumentTypeId && m.UserId == userId))
                        select new { Project = p, pd.DocumentTypeId, DocumentTypeName = d != null ? d.Name : null };
            if (dto.Status.HasValue)
            {
                query = query.Where(x => x.Project.Status == dto.Status);
            }
            if (!string.IsNullOrEmpty(dto.Keyword))
            {
                query = query.Where(x => x.Project.Name.Contains(dto.Keyword));
            }
            if (dto.DocumentTypeId.HasValue)
            {
                query = query.Where(x => x.DocumentTypeId == dto.DocumentTypeId);
            }
            if (!string.IsNullOrEmpty(dto.CreatorKeyword))
            {
                query = query.Where(x => _shDbContext.Users.Any(u => u.Id == x.Project.CreatedBy && u.UserName!.Contains(dto.CreatorKeyword)));
            }
            // Lọc ngày bao gồm hai đầu: cận trên là đầu ngày hôm sau; dự án không có ngày tự bị loại vì so sánh với NULL là sai
            if (dto.StartedFrom.HasValue)
            {
                var startedFrom = dto.StartedFrom.Value.Date;
                query = query.Where(x => x.Project.StartedAt >= startedFrom);
            }
            if (dto.StartedTo.HasValue)
            {
                var startedToExclusive = dto.StartedTo.Value.Date.AddDays(1);
                query = query.Where(x => x.Project.StartedAt < startedToExclusive);
            }
            if (dto.EndedFrom.HasValue)
            {
                var endedFrom = dto.EndedFrom.Value.Date;
                query = query.Where(x => x.Project.EndedAt >= endedFrom);
            }
            if (dto.EndedTo.HasValue)
            {
                var endedToExclusive = dto.EndedTo.Value.Date.AddDays(1);
                query = query.Where(x => x.Project.EndedAt < endedToExclusive);
            }

            var totalCount = await query.CountAsync();

            // Loại văn bản đã xoá (tên null qua query filter) xếp cuối trong dự án, như tổng hợp nghiệm thu
            var pairs = await query
                .OrderByDescending(x => x.Project.CreatedDate)
                .ThenByDescending(x => x.Project.Id)
                .ThenBy(x => x.DocumentTypeName == null)
                .ThenBy(x => x.DocumentTypeName)
                .Paging(dto)
                .Select(x => new GetListProjectPairDto
                {
                    ProjectId = x.Project.Id,
                    ProjectName = x.Project.Name,
                    Status = x.Project.Status,
                    StartedAt = x.Project.StartedAt,
                    EndedAt = x.Project.EndedAt,
                    IsQaEnabled = x.Project.IsQaEnabled,
                    IsQaSamplingEnabled = _shDbContext.QaSamplingConfigs.Any(c => c.ProjectId == x.Project.Id && c.IsEnabled),
                    UrlGoogleSheetSync = x.Project.UrlGoogleSheetSync,
                    CreatorName = _shDbContext.Users.Where(u => u.Id == x.Project.CreatedBy).Select(u => u.UserName).FirstOrDefault(),
                    DocumentTypeId = x.DocumentTypeId,
                    ViewerRole = isAdmin
                        ? RoleConstants.ROLE_ADMIN
                        : _shDbContext.ProjectMembers
                            .Where(m => m.ProjectId == x.Project.Id && m.DocumentTypeId == x.DocumentTypeId && m.UserId == userId)
                            .Select(m => m.Role)
                            .FirstOrDefault() ?? String.Empty,
                })
                .ToListAsync();

            var projectIds = pairs.Select(x => x.ProjectId).Distinct().ToList();
            var documentTypeIds = pairs.Select(x => x.DocumentTypeId).Distinct().ToList();
            var documentTypeNames = await _shDbContext.DocumentTypes
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(d => documentTypeIds.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Name);
            var memberCounts = await _shDbContext.ProjectMembers
                .AsNoTracking()
                .Where(m => projectIds.Contains(m.ProjectId) && documentTypeIds.Contains(m.DocumentTypeId))
                .GroupBy(m => new { m.ProjectId, m.DocumentTypeId })
                .Select(g => new { g.Key.ProjectId, g.Key.DocumentTypeId, Count = g.Count() })
                .ToDictionaryAsync(c => (c.ProjectId, c.DocumentTypeId), c => c.Count);
            var totalCounts = await _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => projectIds.Contains(s.ProjectId) && documentTypeIds.Contains(s.DocumentTypeId))
                .GroupBy(s => new { s.ProjectId, s.DocumentTypeId })
                .Select(g => new
                {
                    g.Key.ProjectId,
                    g.Key.DocumentTypeId,
                    Counts = new PairCounts(
                        g.Count(),
                        g.Select(s => s.Box).Distinct().Count(),
                        g.Select(s => s.Box + "|" + s.ProfileRange).Distinct().Count(),
                        g.Count(s => s.StatusCheck == SubmissionConst.CHECKED),
                        g.Count(s => s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_PASSED),
                        g.Sum(s => s.PageCount ?? 0)),
                })
                .ToDictionaryAsync(c => (c.ProjectId, c.DocumentTypeId), c => c.Counts);

            var signedCounts = await _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => projectIds.Contains(s.ProjectId) && documentTypeIds.Contains(s.DocumentTypeId) && s.FileUrlS3Object != string.Empty)
                .GroupBy(s => new { s.ProjectId, s.DocumentTypeId })
                .Select(g => new { g.Key.ProjectId, g.Key.DocumentTypeId, Signable = g.Count(), Signed = g.Count(s => s.SignedObjectKey != null) })
                .ToDictionaryAsync(c => (c.ProjectId, c.DocumentTypeId), c => (c.Signable, c.Signed));

            var (myCounts, myFilledFieldCounts) = await CountMyHeldSubmissionsAsync(projectIds, documentTypeIds, userId);

            foreach (var pair in pairs)
            {
                var key = (pair.ProjectId, pair.DocumentTypeId);
                var isTotalViewer = pair.ViewerRole is RoleConstants.ROLE_ADMIN or RoleConstants.ROLE_LEADER;
                var counts = (isTotalViewer ? totalCounts.GetValueOrDefault(key) : myCounts.GetValueOrDefault((pair.ProjectId, pair.DocumentTypeId, pair.ViewerRole)))
                    ?? new PairCounts(0, 0, 0, 0, 0, 0);

                pair.DocumentTypeName = documentTypeNames.GetValueOrDefault(pair.DocumentTypeId) ?? String.Empty;
                pair.UrlGoogleSheetSync = isTotalViewer ? pair.UrlGoogleSheetSync : null;
                pair.MemberCount = memberCounts.GetValueOrDefault(key);
                pair.TotalBox = counts.TotalBox;
                pair.TotalProfileRange = counts.TotalProfileRange;
                pair.TotalSubmission = counts.Total;
                pair.TotalPages = counts.TotalPages;
                pair.CheckedCount = counts.Checked;
                pair.SignableCount = isTotalViewer ? signedCounts.GetValueOrDefault(key).Signable : null;
                pair.SignedCount = isTotalViewer ? signedCounts.GetValueOrDefault(key).Signed : null;
                pair.QaPassedCount = isTotalViewer && pair.IsQaEnabled ? counts.QaPassed : null;
                pair.ProgressPercent = counts.Total == 0 ? 0 : Math.Round(counts.Checked * 100m / counts.Total, 2);
                pair.FilledFieldCount = pair.ViewerRole == RoleConstants.ROLE_DATA ? myFilledFieldCounts.GetValueOrDefault(key) : null;
            }

            return new BaseResponsePagingDto<GetListProjectPairDto>
            {
                Items = pairs,
                TotalItems = totalCount,
            };
        }

        public async Task<FindProjectByIdDto?> FindById(int id)
        {
            var project = await _shDbContext.Projects
                .AsNoTracking()
                .Where(p => p.Id == id)
                .ProjectTo<FindProjectByIdDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
            if (project != null)
            {
                project.IsQaSamplingEnabled = await _shDbContext.QaSamplingConfigs.AnyAsync(c => c.ProjectId == id && c.IsEnabled);
            }
            return project;
        }

        // Tiến trình của tôi theo từng cặp mình là Data / QA chưa gỡ của dự án, cùng số với cột "của tôi" ở paging
        public async Task<List<GetListProjectMyProgressDto>> FindMyProgresses(int projectId, string userId)
        {
            // Loại văn bản đã xoá (tên null qua query filter) xếp cuối, như paging
            var pairs = await (from m in _shDbContext.ProjectMembers.AsNoTracking()
                               join pd in _shDbContext.ProjectDocumentTypes on new { m.ProjectId, m.DocumentTypeId } equals new { pd.ProjectId, pd.DocumentTypeId }
                               join d in _shDbContext.DocumentTypes on m.DocumentTypeId equals d.Id into documentTypes
                               from d in documentTypes.DefaultIfEmpty()
                               where m.ProjectId == projectId && m.UserId == userId && (m.Role == RoleConstants.ROLE_DATA || m.Role == RoleConstants.ROLE_QA)
                               select new { m.DocumentTypeId, m.Role, DocumentTypeName = d != null ? d.Name : null })
                               .OrderBy(x => x.DocumentTypeName == null)
                               .ThenBy(x => x.DocumentTypeName)
                               .ToListAsync();

            var documentTypeIds = pairs.Select(x => x.DocumentTypeId).ToList();
            var documentTypeNames = await _shDbContext.DocumentTypes
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(d => documentTypeIds.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Name);
            var (myCounts, myFilledFieldCounts) = await CountMyHeldSubmissionsAsync(new List<int> { projectId }, documentTypeIds, userId);

            return pairs.Select(pair =>
            {
                var counts = myCounts.GetValueOrDefault((projectId, pair.DocumentTypeId, pair.Role)) ?? new PairCounts(0, 0, 0, 0, 0, 0);
                return new GetListProjectMyProgressDto
                {
                    DocumentTypeId = pair.DocumentTypeId,
                    DocumentTypeName = documentTypeNames.GetValueOrDefault(pair.DocumentTypeId) ?? String.Empty,
                    ViewerRole = pair.Role,
                    TotalBox = counts.TotalBox,
                    TotalProfileRange = counts.TotalProfileRange,
                    TotalSubmission = counts.Total,
                    CheckedCount = counts.Checked,
                    ProgressPercent = counts.Total == 0 ? 0 : Math.Round(counts.Checked * 100m / counts.Total, 2),
                    FilledFieldCount = pair.Role == RoleConstants.ROLE_DATA ? myFilledFieldCounts.GetValueOrDefault((projectId, pair.DocumentTypeId)) : null,
                };
            }).ToList();
        }

        public Task<List<GetListProjectViewerRoleDto>> FindViewerRoles(int projectId, string userId, bool isAdmin)
        {
            // Admin: mọi loại văn bản đang gắn dự án; người khác: vai trò thành viên ở từng loại đang gắn (mỗi người một vai một cặp)
            return (from pd in _shDbContext.ProjectDocumentTypes.AsNoTracking()
                    where pd.ProjectId == projectId
                    let viewerRole = isAdmin
                        ? RoleConstants.ROLE_ADMIN
                        : _shDbContext.ProjectMembers
                            .Where(m => m.ProjectId == projectId && m.DocumentTypeId == pd.DocumentTypeId && m.UserId == userId)
                            .Select(m => m.Role)
                            .FirstOrDefault()
                    where viewerRole != null
                    orderby pd.DocumentTypeId
                    select new GetListProjectViewerRoleDto
                    {
                        DocumentTypeId = pd.DocumentTypeId,
                        ViewerRole = viewerRole,
                    })
                .ToListAsync();
        }

        public async Task<ViewProjectAcceptanceDto> FindAcceptanceSummary(int projectId)
        {
            var countsByDocumentTypeId = await _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId)
                .GroupBy(s => s.DocumentTypeId)
                .Select(g => new GetListProjectAcceptanceSummaryDto
                {
                    DocumentTypeId = g.Key,
                    TotalSubmissions = g.Count(),
                    TotalNotChecked = g.Count(s => s.StatusCheck == SubmissionConst.NOT_CHECKED),
                    TotalChecked = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED),
                    TotalReturned = g.Count(s => s.StatusCheck == SubmissionConst.RETURNED),
                    TotalQaNotReviewed = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_NOT_REVIEWED),
                    TotalQaPassed = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_PASSED),
                    TotalQaFailed = g.Count(s => s.StatusQa == SubmissionConst.QA_FAILED),
                })
                .ToDictionaryAsync(c => c.DocumentTypeId!.Value);

            // Loại văn bản đã gỡ khỏi dự án mà còn văn bản vẫn hiện (IsRemoved) để dòng tổng bằng tổng các dòng
            var attachedDocumentTypeIds = await _shDbContext.ProjectDocumentTypes
                .AsNoTracking()
                .Where(pd => pd.ProjectId == projectId)
                .Select(pd => pd.DocumentTypeId)
                .ToListAsync();
            var documentTypeIds = attachedDocumentTypeIds.Union(countsByDocumentTypeId.Keys).ToList();
            var documentTypeNames = await _shDbContext.DocumentTypes
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(d => documentTypeIds.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Name);

            var documentTypes = documentTypeIds
                .Select(documentTypeId =>
                {
                    var row = countsByDocumentTypeId.GetValueOrDefault(documentTypeId) ?? new GetListProjectAcceptanceSummaryDto { DocumentTypeId = documentTypeId };
                    row.DocumentTypeName = documentTypeNames.GetValueOrDefault(documentTypeId);
                    row.IsRemoved = !attachedDocumentTypeIds.Contains(documentTypeId);
                    row.QaPassedPercent = CalculateQaPassedPercent(row.TotalQaPassed, row.TotalSubmissions);
                    return row;
                })
                .OrderBy(row => row.IsRemoved)
                .ThenBy(row => row.DocumentTypeName)
                .ToList();

            var total = new GetListProjectAcceptanceSummaryDto
            {
                TotalSubmissions = documentTypes.Sum(row => row.TotalSubmissions),
                TotalNotChecked = documentTypes.Sum(row => row.TotalNotChecked),
                TotalChecked = documentTypes.Sum(row => row.TotalChecked),
                TotalReturned = documentTypes.Sum(row => row.TotalReturned),
                TotalQaNotReviewed = documentTypes.Sum(row => row.TotalQaNotReviewed),
                TotalQaPassed = documentTypes.Sum(row => row.TotalQaPassed),
                TotalQaFailed = documentTypes.Sum(row => row.TotalQaFailed),
            };
            total.QaPassedPercent = CalculateQaPassedPercent(total.TotalQaPassed, total.TotalSubmissions);

            return new ViewProjectAcceptanceDto
            {
                ProjectId = projectId,
                DocumentTypes = documentTypes,
                Total = total,
            };
        }

        // Số ô có dữ liệu theo loại văn bản: ô trim khác rỗng của trường tính tiền theo cấu hình dự án, trên văn bản đã kiểm chưa xoá của dự án
        public Task<Dictionary<int, int>> FindAcceptanceFilledFieldCounts(int projectId)
        {
            return (from v in _shDbContext.SubmissionDatas.AsNoTracking()
                    join s in _shDbContext.Submissions on v.SubmissionId equals s.Id
                    where s.ProjectId == projectId && s.StatusCheck == SubmissionConst.CHECKED
                        && v.Data.Trim() != String.Empty
                        && _shDbContext.ProjectDocumentTypeDocumentFields.Any(pf => pf.ProjectId == s.ProjectId && pf.DocumentTypeId == s.DocumentTypeId
                            && pf.DocumentFieldId == v.DocumentFieldId && pf.IsChargeable)
                    group v by s.DocumentTypeId into g
                    select new { DocumentTypeId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(c => c.DocumentTypeId, c => c.Count);
        }

        // Lần chuyển trạng thái nghiệm thu gần nhất của dự án
        public async Task<ViewProjectAcceptanceTransitionDto?> FindLastAcceptanceTransition(int projectId)
        {
            var auditRow = await QueryAcceptanceAuditRows(projectId)
                .OrderByDescending(a => a.CreatedDate)
                .ThenByDescending(a => a.Id)
                .FirstOrDefaultAsync();
            return auditRow == null ? null : ToAcceptanceTransition(auditRow);
        }

        // Mọi lần chuyển trạng thái nghiệm thu của dự án, cũ → mới
        public async Task<List<ViewProjectAcceptanceTransitionDto>> FindAcceptanceTransitions(int projectId)
        {
            var auditRows = await QueryAcceptanceAuditRows(projectId)
                .OrderBy(a => a.CreatedDate)
                .ThenBy(a => a.Id)
                .ToListAsync();
            return auditRows.Select(ToAcceptanceTransition).ToList();
        }

        // Audit chuyển trạng thái nghiệm thu của dự án kèm tên người thao tác, chưa sắp xếp
        private IQueryable<AcceptanceAuditRow> QueryAcceptanceAuditRows(int projectId)
        {
            // Audit nghiệm thu luôn ghi ProjectId là trường đầu của NewData, nên lọc theo tiền tố JSON thay cho cột ProjectId mà AuditLog không có
            var newDataPrefix = $"{{\"ProjectId\":{projectId},";
            return _shDbContext.AuditLogs
                .AsNoTracking()
                .Where(a => AuditLogConstants.PROJECT_ACCEPTANCE_ACTIONS.Contains(a.Action) && a.NewData!.StartsWith(newDataPrefix))
                .Select(a => new AcceptanceAuditRow
                {
                    Id = a.Id,
                    Action = a.Action,
                    CreatedDate = a.CreatedDate,
                    UserId = a.UserId,
                    UserName = _shDbContext.Users.Where(u => u.Id == a.UserId).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == a.UserId).Select(u => u.FullName).FirstOrDefault(),
                    OldData = a.OldData,
                    NewData = a.NewData,
                });
        }

        // Đọc trạng thái cũ / mới, cờ cho phép, tự động, lý do từ JSON audit ra DTO lần chuyển
        private static ViewProjectAcceptanceTransitionDto ToAcceptanceTransition(AcceptanceAuditRow auditRow)
        {
            var oldData = JsonSerializer.Deserialize<AcceptanceAuditData>(auditRow.OldData ?? "{}");
            var newData = JsonSerializer.Deserialize<AcceptanceAuditData>(auditRow.NewData!);
            return new ViewProjectAcceptanceTransitionDto
            {
                Action = auditRow.Action,
                CreatedDate = auditRow.CreatedDate,
                UserId = auditRow.UserId,
                UserName = auditRow.UserName,
                FullName = auditRow.FullName,
                OldStatus = oldData?.Status,
                NewStatus = newData?.Status,
                IsForced = newData?.IsForced ?? false,
                IsAutomatic = newData?.IsAutomatic ?? false,
                Reason = newData?.Reason,
            };
        }

        // Đếm "của tôi" trên văn bản mình đang giữ theo cặp, dùng chung paging và tiến trình của tôi ở chi tiết dự án
        private async Task<(Dictionary<(int ProjectId, int DocumentTypeId, string Role), PairCounts> MyCounts, Dictionary<(int ProjectId, int DocumentTypeId), int> MyFilledFieldCounts)>
            CountMyHeldSubmissionsAsync(List<int> projectIds, List<int> documentTypeIds, string userId)
        {
            // Số "của tôi" theo vai trò giữ: Data đếm văn bản đã kiểm, QA đếm văn bản đã chấm
            var myCounts = await (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                                  join s in _shDbContext.Submissions on u.SubmissionId equals s.Id
                                  where u.UserId == userId && projectIds.Contains(u.ProjectId) && documentTypeIds.Contains(u.DocumentTypeId)
                                  group s by new { u.ProjectId, u.DocumentTypeId, u.Role } into g
                                  select new
                                  {
                                      g.Key.ProjectId,
                                      g.Key.DocumentTypeId,
                                      g.Key.Role,
                                      Counts = new PairCounts(
                                          g.Count(),
                                          g.Select(s => s.Box).Distinct().Count(),
                                          g.Select(s => s.Box + "|" + s.ProfileRange).Distinct().Count(),
                                          g.Count(s => g.Key.Role == RoleConstants.ROLE_QA
                                              ? s.StatusQa != SubmissionConst.QA_NOT_REVIEWED
                                              : s.StatusCheck == SubmissionConst.CHECKED),
                                          0,
                                          g.Sum(s => s.PageCount ?? 0)),
                                  })
                                  .ToDictionaryAsync(c => (c.ProjectId, c.DocumentTypeId, c.Role), c => c.Counts);
            // Ô có dữ liệu chỉ tính trường tính tiền theo cấu hình dự án; dòng cấu hình đã xoá mềm bị query filter loại
            var myFilledFieldCounts = await (from v in _shDbContext.SubmissionDatas.AsNoTracking()
                                             join u in _shDbContext.SubmissionUsers on v.SubmissionId equals u.SubmissionId
                                             join s in _shDbContext.Submissions on v.SubmissionId equals s.Id
                                             where u.UserId == userId && u.Role == RoleConstants.ROLE_DATA && s.StatusCheck == SubmissionConst.CHECKED
                                                 && v.Data.Trim() != String.Empty
                                                 && _shDbContext.ProjectDocumentTypeDocumentFields.Any(pf => pf.ProjectId == v.ProjectId && pf.DocumentTypeId == v.DocumentTypeId
                                                     && pf.DocumentFieldId == v.DocumentFieldId && pf.IsChargeable)
                                                 && projectIds.Contains(v.ProjectId) && documentTypeIds.Contains(v.DocumentTypeId)
                                             group v by new { v.ProjectId, v.DocumentTypeId } into g
                                             select new { g.Key.ProjectId, g.Key.DocumentTypeId, Count = g.Count() })
                                             .ToDictionaryAsync(c => (c.ProjectId, c.DocumentTypeId), c => c.Count);
            return (myCounts, myFilledFieldCounts);
        }

        private static decimal CalculateQaPassedPercent(int totalQaPassed, int totalSubmissions)
        {
            return totalSubmissions == 0 ? 0 : Math.Round(totalQaPassed * 100m / totalSubmissions, 1);
        }

        private record AcceptanceAuditData(int? Status, bool? IsForced, bool? IsAutomatic, string? Reason);

        private class AcceptanceAuditRow
        {
            public long Id { get; init; }
            public string Action { get; init; } = String.Empty;
            public DateTime CreatedDate { get; init; }
            public string? UserId { get; init; }
            public string? UserName { get; init; }
            public string? FullName { get; init; }
            public string? OldData { get; init; }
            public string? NewData { get; init; }
        }

        private record PairCounts(int Total, int TotalBox, int TotalProfileRange, int Checked, int QaPassed, int TotalPages);
    }
}
