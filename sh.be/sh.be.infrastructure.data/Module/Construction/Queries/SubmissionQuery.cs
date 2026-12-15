using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using sh.be.applications.Module.Construction.Dtos.DocumentField;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.domain.Module.Construction.DocumentFields.Entities;
using sh.be.domain.Module.Construction.DocumentFields.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.BaseRequest;
using System.Text.Json;

namespace sh.be.infrastructure.data.Module.Construction.Queries
{
    public class SubmissionQuery : BaseQuery, ISubmissionQuery
    {
        private readonly ILogger<SubmissionQuery> _logger;

        public SubmissionQuery(ShDbContext shDbContext, IMapper mapper, ILogger<SubmissionQuery> logger) : base(shDbContext, mapper)
        {
            _logger = logger;
        }

        private record QaReview(int SubmissionId, int NewStatusQa, string? EntryUserId, List<int> WrongDocumentFieldIds, bool IsFirstReview,
            bool IsFirstPassed, string? FirstEntryUserId, DateTime? FirstReviewDate);

        private class QaLogEntryUser
        {
            public int QaLogId { get; init; }
            public string? EntryUserId { get; init; }
        }

        private class DaySubmission
        {
            public DateTime Day { get; init; }
            public int SubmissionId { get; init; }
        }

        private class UserDaySubmission
        {
            public DateTime Day { get; init; }
            public int SubmissionId { get; init; }
            public string? UserId { get; init; }
        }

        private class ReviewerDaySubmission
        {
            public DateTime Day { get; init; }
            public int SubmissionId { get; init; }
            public int NewStatusQa { get; init; }
            public string? UserId { get; init; }
        }

        private record PairField(DocumentField DocumentField, bool IsChargeable);

        public async Task<BaseResponsePagingDto<GetListSubmissionDto>> FindPaging(FindPagingSubmissionDto dto, string? restrictedUserId = null)
        {
            var query = ApplyFilter(dto, dto.StatusCheck, dto.StatusQa, restrictedUserId);
            var totalItems = await query.CountAsync();

            var submissions = await query
                .OrderBy(s => s.Id)
                .Paging(dto)
                .Select(s => new GetListSubmissionDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    FileName = s.FileName,
                    FileUrlS3Object = s.FileUrlS3Object,
                    ProfileRange = s.ProfileRange,
                    Box = s.Box,
                    StatusCheck = s.StatusCheck,
                    StatusQa = s.StatusQa,
                    QaReason = s.QaReason,
                    CreatedDate = s.CreatedDate,
                    ModifiedDate = s.ModifiedDate,
                    SignedDate = s.SignedDate,
                    SigningBatchId = s.SigningBatchId,
                    HolderUserName = (from u in _shDbContext.SubmissionUsers
                                      join user in _shDbContext.Users on u.UserId equals user.Id
                                      where u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA
                                      select user.UserName).FirstOrDefault(),
                    ReturnCount = _shDbContext.SubmissionUsers
                        .Where(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA)
                        .Select(u => (int?)u.ReturnCount)
                        .FirstOrDefault(),
                    IsInPool = s.StatusCheck == SubmissionConst.RETURNED
                        && !_shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA),
                })
                .ToListAsync();

            var documentFields = (await FindPairFieldsAsync(dto.ProjectId, dto.DocumentTypeId))
                .Where(f => f.DocumentField.IsShowTableView)
                .OrderBy(f => f.DocumentField.OrderTableView)
                .ThenBy(f => f.DocumentField.Id)
                .Select(f =>
                {
                    var documentField = _mapper.Map<GetListDocumentFieldDto>(f.DocumentField);
                    documentField.IsChargeable = f.IsChargeable;
                    return documentField;
                })
                .ToList();
            var documentFieldIds = documentFields.Select(d => d.Id).ToList();
            var submissionIds = submissions.Select(s => s.Id).ToList();

            var submissionDatas = await _shDbContext.SubmissionDatas
                .AsNoTracking()
                .Where(sd => submissionIds.Contains(sd.SubmissionId) && documentFieldIds.Contains(sd.DocumentFieldId))
                .Select(sd => new { sd.Id, sd.SubmissionId, sd.DocumentFieldId, sd.Data, sd.IndexRow, sd.IndexGoogleSheet })
                .ToListAsync();

            foreach (var submission in submissions)
            {
                submission.SubmissionDatas = submissionDatas
                    .Where(sd => sd.SubmissionId == submission.Id)
                    .OrderBy(sd => documentFieldIds.IndexOf(sd.DocumentFieldId))
                    .Select(sd => new SubmissionDataDto
                    {
                        Id = sd.Id,
                        DocumentFieldId = sd.DocumentFieldId,
                        Data = sd.Data,
                        IndexRow = sd.IndexRow,
                        IndexGoogleSheet = sd.IndexGoogleSheet,
                        DocumentField = documentFields[documentFieldIds.IndexOf(sd.DocumentFieldId)],
                    })
                    .ToList();
            }

            return new BaseResponsePagingDto<GetListSubmissionDto>
            {
                Items = submissions,
                TotalItems = totalItems,
                CustomData = documentFields.Select(d => new SubmissionColumnDto
                {
                    DocumentFieldId = d.Id,
                    Name = d.Name,
                    Field = d.Field,
                    OrderTableView = d.OrderTableView,
                    Width = d.Width,
                }).ToList(),
            };
        }

        public async Task<ViewSubmissionDetailDto?> FindById(int id, ISubmissionFilter filter, bool includePosition, string? restrictedUserId = null)
        {
            var detail = await _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new ViewSubmissionDetailDto
                {
                    Id = s.Id,
                    ProjectId = s.ProjectId,
                    DocumentTypeId = s.DocumentTypeId,
                    Name = s.Name,
                    FileName = s.FileName,
                    FileUrlS3Object = s.FileUrlS3Object,
                    SourceReleasedDate = s.SourceReleasedDate,
                    ProfileRange = s.ProfileRange,
                    Box = s.Box,
                    StatusCheck = s.StatusCheck,
                    StatusQa = s.StatusQa,
                    QaReason = s.QaReason,
                    CreatedDate = s.CreatedDate,
                    ModifiedDate = s.ModifiedDate,
                    ModifiedBy = s.ModifiedBy,
                    ReturnCount = _shDbContext.SubmissionUsers
                        .Where(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA)
                        .Select(u => (int?)u.ReturnCount)
                        .FirstOrDefault(),
                })
                .FirstOrDefaultAsync();
            if (detail == null)
            {
                return null;
            }

            await FillFieldsAndPositionAsync(detail, filter, includePosition, restrictedUserId);
            return detail;
        }

        public Task<int?> FindNextId(int id, ISubmissionFilter filter, string? restrictedUserId = null)
        {
            return ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId)
                .Where(s => s.Id > id)
                .OrderBy(s => s.Id)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync();
        }

        public Task<int?> FindPreviousId(int id, ISubmissionFilter filter, string? restrictedUserId = null)
        {
            return ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId)
                .Where(s => s.Id < id)
                .OrderByDescending(s => s.Id)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<ViewCountSubmissionDto> Count(ISubmissionFilter filter, string? restrictedUserId = null)
        {
            var counts = await ApplyFilter(filter, null, filter.StatusQa, restrictedUserId)
                .GroupBy(_ => 1)
                .Select(g => new ViewCountSubmissionDto
                {
                    TotalChecked = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED),
                    TotalNotChecked = g.Count(s => s.StatusCheck == SubmissionConst.NOT_CHECKED),
                    TotalReturned = g.Count(s => s.StatusCheck == SubmissionConst.RETURNED),
                })
                .SingleOrDefaultAsync() ?? new ViewCountSubmissionDto();

            counts.Total = filter.StatusCheck switch
            {
                SubmissionConst.CHECKED => counts.TotalChecked,
                SubmissionConst.NOT_CHECKED => counts.TotalNotChecked,
                SubmissionConst.RETURNED => counts.TotalReturned,
                _ => counts.TotalChecked + counts.TotalNotChecked + counts.TotalReturned,
            };
            return counts;
        }

        // Văn bản người gọi lưu kiểm / chấm QA gần nhất trong các cặp mà còn mở được
        public Task<ViewLatestWorkingSubmissionDto?> FindLatestWorking(List<SubmissionPairDto>? pairs, string type, string userId, string? restrictedUserId)
        {
            var logs = type == SubmissionConst.LATEST_WORKING_TYPE_CHECK
                ? _shDbContext.SubmissionLogs.AsNoTracking()
                    .Where(l => l.UserId == userId)
                    .Select(l => new { l.Id, l.SubmissionId, l.CreatedDate })
                : _shDbContext.SubmissionQaLogs.AsNoTracking()
                    .Where(l => l.UserId == userId)
                    .Select(l => new { l.Id, l.SubmissionId, l.CreatedDate });

            // Lọc văn bản còn mở được trước khi sắp xếp: văn bản gần nhất đã xoá / không còn giữ đúng vai tự bị bỏ qua, lấy văn bản kế tiếp
            var submissions = _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs);
            if (restrictedUserId != null)
            {
                var holderRole = type == SubmissionConst.LATEST_WORKING_TYPE_CHECK ? RoleConstants.ROLE_DATA : RoleConstants.ROLE_QA;
                submissions = submissions.Where(s => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == holderRole
                    && u.UserId == restrictedUserId));
            }

            return (from l in logs
                    join s in submissions on l.SubmissionId equals s.Id
                    orderby l.CreatedDate descending, l.Id descending
                    select new ViewLatestWorkingSubmissionDto
                    {
                        SubmissionId = s.Id,
                        ProjectId = s.ProjectId,
                        DocumentTypeId = s.DocumentTypeId,
                        Name = s.Name,
                        FileName = s.FileName,
                        ProfileRange = s.ProfileRange,
                        Box = s.Box,
                        StatusCheck = s.StatusCheck,
                        StatusQa = s.StatusQa,
                        WorkedDate = l.CreatedDate,
                    })
                .FirstOrDefaultAsync();
        }

        public async Task<BaseResponsePagingDto<GetListSubmissionLogDto>> FindLogPaging(int submissionId, FindPagingSubmissionLogDto dto)
        {
            var query = _shDbContext.SubmissionLogs
                .AsNoTracking()
                .Where(l => l.SubmissionId == submissionId);
            var totalItems = await query.CountAsync();

            var logs = await query
                .OrderByDescending(l => l.CreatedDate)
                .ThenByDescending(l => l.Id)
                .Paging(dto)
                .Select(l => new GetListSubmissionLogDto
                {
                    Id = l.Id,
                    SubmissionId = l.SubmissionId,
                    UserId = l.UserId,
                    UserName = _shDbContext.Users.Where(u => u.Id == l.UserId).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == l.UserId).Select(u => u.FullName).FirstOrDefault(),
                    OldStatus = l.OldStatus,
                    NewStatus = l.NewStatus,
                    Description = l.Description,
                    Note = l.Note,
                    ChangedDataCount = l.ChangedDataCount,
                    CreatedDate = l.CreatedDate,
                })
                .ToListAsync();

            return new BaseResponsePagingDto<GetListSubmissionLogDto>
            {
                Items = logs,
                TotalItems = totalItems,
            };
        }

        public async Task<BaseResponsePagingDto<GetListQaSubmissionDto>> FindQaPaging(FindPagingQaSubmissionDto dto, string? restrictedUserId = null)
        {
            var query = ApplyFilter(dto, dto.StatusCheck, dto.StatusQa, restrictedUserId);
            var totalItems = await query.CountAsync();

            var submissions = await (from s in query.OrderBy(s => s.Id).Paging(dto)
                                     let lastLog = _shDbContext.SubmissionLogs
                                         .Where(l => l.SubmissionId == s.Id)
                                         .OrderByDescending(l => l.CreatedDate)
                                         .ThenByDescending(l => l.Id)
                                         .FirstOrDefault()
                                     select new GetListQaSubmissionDto
                                     {
                                         Id = s.Id,
                                         Name = s.Name,
                                         FileName = s.FileName,
                                         FileUrlS3Object = s.FileUrlS3Object,
                                         ProfileRange = s.ProfileRange,
                                         Box = s.Box,
                                         StatusCheck = s.StatusCheck,
                                         StatusQa = s.StatusQa,
                                         QaReason = s.QaReason,
                                         QaBy = s.QaBy,
                                         QaUserName = _shDbContext.Users.Where(u => u.Id == s.QaBy).Select(u => u.UserName).FirstOrDefault(),
                                         QaDate = s.QaDate,
                                         CheckedBy = lastLog != null ? lastLog.UserId : null,
                                         CheckedUserName = lastLog != null
                                             ? _shDbContext.Users.Where(u => u.Id == lastLog.UserId).Select(u => u.UserName).FirstOrDefault()
                                             : null,
                                         CheckedDate = lastLog != null ? lastLog.CreatedDate : null,
                                     })
                .ToListAsync();

            var qaCounts = await ApplyFilter(dto, dto.StatusCheck, null, restrictedUserId)
                .GroupBy(_ => 1)
                .Select(g => new ViewQaCountDto
                {
                    TotalNotReviewed = g.Count(s => s.StatusQa == SubmissionConst.QA_NOT_REVIEWED),
                    TotalPassed = g.Count(s => s.StatusQa == SubmissionConst.QA_PASSED),
                    TotalFailed = g.Count(s => s.StatusQa == SubmissionConst.QA_FAILED),
                })
                .SingleOrDefaultAsync() ?? new ViewQaCountDto();

            return new BaseResponsePagingDto<GetListQaSubmissionDto>
            {
                Items = submissions,
                TotalItems = totalItems,
                CustomData = qaCounts,
            };
        }

        public async Task<ViewQaSubmissionDetailDto?> FindQaById(int id, ISubmissionFilter filter, bool includePosition, string? restrictedUserId = null)
        {
            var detail = await (from s in _shDbContext.Submissions.AsNoTracking().Where(s => s.Id == id)
                                let lastLog = _shDbContext.SubmissionLogs
                                    .Where(l => l.SubmissionId == s.Id)
                                    .OrderByDescending(l => l.CreatedDate)
                                    .ThenByDescending(l => l.Id)
                                    .FirstOrDefault()
                                select new ViewQaSubmissionDetailDto
                                {
                                    Id = s.Id,
                                    ProjectId = s.ProjectId,
                                    DocumentTypeId = s.DocumentTypeId,
                                    Name = s.Name,
                                    FileName = s.FileName,
                                    FileUrlS3Object = s.FileUrlS3Object,
                                    SourceReleasedDate = s.SourceReleasedDate,
                                    ProfileRange = s.ProfileRange,
                                    Box = s.Box,
                                    StatusCheck = s.StatusCheck,
                                    StatusQa = s.StatusQa,
                                    QaReason = s.QaReason,
                                    CreatedDate = s.CreatedDate,
                                    ModifiedDate = s.ModifiedDate,
                                    ModifiedBy = s.ModifiedBy,
                                    QaBy = s.QaBy,
                                    QaUserName = _shDbContext.Users.Where(u => u.Id == s.QaBy).Select(u => u.UserName).FirstOrDefault(),
                                    QaDate = s.QaDate,
                                    CheckedBy = lastLog != null ? lastLog.UserId : null,
                                    CheckedUserName = lastLog != null
                                        ? _shDbContext.Users.Where(u => u.Id == lastLog.UserId).Select(u => u.UserName).FirstOrDefault()
                                        : null,
                                    CheckedDate = lastLog != null ? lastLog.CreatedDate : null,
                                    CheckNote = lastLog != null ? lastLog.Note : null,
                                })
                .FirstOrDefaultAsync();
            if (detail == null)
            {
                return null;
            }

            await FillFieldsAndPositionAsync(detail, filter, includePosition, restrictedUserId);
            return detail;
        }

        public async Task<BaseResponsePagingDto<GetListSubmissionQaLogDto>> FindQaLogPaging(int submissionId, FindPagingSubmissionQaLogDto dto)
        {
            var query = _shDbContext.SubmissionQaLogs
                .AsNoTracking()
                .Where(l => l.SubmissionId == submissionId);
            var totalItems = await query.CountAsync();

            var logs = await query
                .OrderByDescending(l => l.CreatedDate)
                .ThenByDescending(l => l.Id)
                .Paging(dto)
                .Select(l => new GetListSubmissionQaLogDto
                {
                    Id = l.Id,
                    SubmissionId = l.SubmissionId,
                    UserId = l.UserId,
                    UserName = _shDbContext.Users.Where(u => u.Id == l.UserId).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == l.UserId).Select(u => u.FullName).FirstOrDefault(),
                    OldStatusQa = l.OldStatusQa,
                    NewStatusQa = l.NewStatusQa,
                    OldStatusCheck = l.OldStatusCheck,
                    NewStatusCheck = l.NewStatusCheck,
                    Reason = l.Reason,
                    Description = l.Description,
                    CreatedDate = l.CreatedDate,
                })
                .ToListAsync();

            var qaLogIds = logs.Select(l => l.Id).ToList();
            var wrongFields = await _shDbContext.SubmissionQaLogFields
                .AsNoTracking()
                .Where(f => qaLogIds.Contains(f.SubmissionQaLogId))
                .OrderBy(f => f.DocumentFieldId)
                .Select(f => new { f.SubmissionQaLogId, f.DocumentFieldId })
                .ToListAsync();
            foreach (var log in logs)
            {
                log.WrongDocumentFieldIds = wrongFields
                    .Where(f => f.SubmissionQaLogId == log.Id)
                    .Select(f => f.DocumentFieldId)
                    .ToList();
            }

            return new BaseResponsePagingDto<GetListSubmissionQaLogDto>
            {
                Items = logs,
                TotalItems = totalItems,
            };
        }

        public Task<List<GetListSubmissionFieldValueDto>> FindFieldValues(FindSubmissionFieldValueDto dto, string? restrictedUserId = null)
        {
            var submissionIds = ApplyFilter(dto, dto.StatusCheck, dto.StatusQa, restrictedUserId, false, dto.DocumentFieldId).Select(s => s.Id);
            var query = _shDbContext.SubmissionDatas
                .AsNoTracking()
                .Where(sd => sd.ProjectId == dto.ProjectId && sd.DocumentTypeId == dto.DocumentTypeId && sd.DocumentFieldId == dto.DocumentFieldId
                    && sd.Data != String.Empty && submissionIds.Contains(sd.SubmissionId));

            var keyword = dto.Keyword?.Trim();
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(sd => sd.Data.Contains(keyword));
            }

            return query
                .GroupBy(sd => sd.Data)
                .Select(g => new GetListSubmissionFieldValueDto
                {
                    Value = g.Key,
                    SubmissionCount = g.Count(),
                })
                .OrderBy(v => v.Value)
                .Take(SubmissionConst.FIELD_VALUE_MAX_ITEMS)
                .ToListAsync();
        }

        public async Task<ViewSubmissionTreeDto> FindTree(ISubmissionFilter filter, string? restrictedUserId = null)
        {
            var boxCounts = await ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId)
                .GroupBy(s => new { s.ProfileRange, s.Box })
                .Select(g => new
                {
                    g.Key.ProfileRange,
                    g.Key.Box,
                    Count = new SubmissionTreeCountDto
                    {
                        Total = g.Count(),
                        TotalNotChecked = g.Count(s => s.StatusCheck == SubmissionConst.NOT_CHECKED),
                        TotalChecked = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED),
                        TotalReturned = g.Count(s => s.StatusCheck == SubmissionConst.RETURNED),
                        TotalQaPassed = g.Count(s => s.StatusQa == SubmissionConst.QA_PASSED),
                        TotalQaFailed = g.Count(s => s.StatusQa == SubmissionConst.QA_FAILED),
                    },
                })
                .OrderBy(b => b.ProfileRange)
                .ThenBy(b => b.Box)
                .ToListAsync();

            var profileRanges = boxCounts
                .GroupBy(b => b.ProfileRange)
                .Select(g => new SubmissionProfileRangeNodeDto
                {
                    ProfileRange = g.Key,
                    Count = SumTreeCounts(g.Select(b => b.Count)),
                    Boxes = g.Select(b => new SubmissionBoxNodeDto { Box = b.Box, Count = b.Count }).ToList(),
                })
                .ToList();

            return new ViewSubmissionTreeDto
            {
                ProfileRanges = profileRanges,
                Total = SumTreeCounts(profileRanges.Select(p => p.Count)),
            };
        }

        public async Task<BaseResponsePagingDto<GetListProjectSubmissionLogDto>> FindProjectLogPaging(FindPagingProjectSubmissionLogDto dto, string? restrictedUserId = null)
        {
            var query = _shDbContext.SubmissionLogs
                .AsNoTracking()
                .Where(l => l.ProjectId == dto.ProjectId && l.DocumentTypeId == dto.DocumentTypeId);

            if (restrictedUserId != null)
            {
                query = query.Where(l => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == l.SubmissionId && u.UserId == restrictedUserId));
            }

            var userId = dto.UserId?.Trim();
            if (!string.IsNullOrEmpty(userId))
            {
                query = query.Where(l => l.UserId == userId);
            }
            if (dto.OldStatus.HasValue)
            {
                query = query.Where(l => l.OldStatus == dto.OldStatus.Value);
            }
            if (dto.FromDate.HasValue)
            {
                var fromDate = dto.FromDate.Value.Date;
                query = query.Where(l => l.CreatedDate >= fromDate);
            }
            if (dto.ToDate.HasValue)
            {
                var toDateExclusive = dto.ToDate.Value.Date.AddDays(1);
                query = query.Where(l => l.CreatedDate < toDateExclusive);
            }

            var totalItems = await query.CountAsync();
            var logs = await (from l in query.OrderByDescending(l => l.CreatedDate).ThenByDescending(l => l.Id).Paging(dto)
                              let submission = _shDbContext.Submissions.IgnoreQueryFilters().FirstOrDefault(s => s.Id == l.SubmissionId)
                              select new GetListProjectSubmissionLogDto
                              {
                                  Id = l.Id,
                                  SubmissionId = l.SubmissionId,
                                  FileName = submission != null ? submission.FileName : String.Empty,
                                  ProfileRange = submission != null ? submission.ProfileRange : String.Empty,
                                  Box = submission != null ? submission.Box : String.Empty,
                                  UserId = l.UserId,
                                  UserName = _shDbContext.Users.Where(u => u.Id == l.UserId).Select(u => u.UserName).FirstOrDefault(),
                                  FullName = _shDbContext.Users.Where(u => u.Id == l.UserId).Select(u => u.FullName).FirstOrDefault(),
                                  OldStatus = l.OldStatus,
                                  NewStatus = l.NewStatus,
                                  Description = l.Description,
                                  Note = l.Note,
                                  ChangedDataCount = l.ChangedDataCount,
                                  CreatedDate = l.CreatedDate,
                              })
                .ToListAsync();

            return new BaseResponsePagingDto<GetListProjectSubmissionLogDto>
            {
                Items = logs,
                TotalItems = totalItems,
            };
        }

        public async Task<ViewSubmissionSummaryDto> FindSummary(int projectId, int documentTypeId, string? restrictedUserId = null)
        {
            var submissions = _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId && s.DocumentTypeId == documentTypeId);
            if (restrictedUserId != null)
            {
                submissions = submissions.Where(s => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.UserId == restrictedUserId));
            }

            var summary = await submissions
                .GroupBy(_ => 1)
                .Select(g => new ViewSubmissionSummaryDto
                {
                    TotalSubmissions = g.Count(),
                    TotalNotChecked = g.Count(s => s.StatusCheck == SubmissionConst.NOT_CHECKED),
                    TotalChecked = g.Count(s => s.StatusCheck == SubmissionConst.CHECKED),
                    TotalReturned = g.Count(s => s.StatusCheck == SubmissionConst.RETURNED),
                    TotalQaNotReviewed = g.Count(s => s.StatusQa == SubmissionConst.QA_NOT_REVIEWED),
                    TotalQaPassed = g.Count(s => s.StatusQa == SubmissionConst.QA_PASSED),
                    TotalQaFailed = g.Count(s => s.StatusQa == SubmissionConst.QA_FAILED),
                })
                .SingleOrDefaultAsync() ?? new ViewSubmissionSummaryDto();

            // Trường và cờ Tính tiền theo dòng cấu hình của dự án, gồm trường đã xoá mà dự án đã chốt còn giữ cấu hình
            var isChargeableByFieldId = await _shDbContext.ProjectDocumentTypeDocumentFields
                .AsNoTracking()
                .Where(pf => pf.ProjectId == projectId && pf.DocumentTypeId == documentTypeId)
                .ToDictionaryAsync(pf => pf.DocumentFieldId, pf => pf.IsChargeable);

            var filledCellCounts = await (from sd in _shDbContext.SubmissionDatas.AsNoTracking()
                                          join s in submissions on sd.SubmissionId equals s.Id
                                          where sd.ProjectId == projectId && sd.DocumentTypeId == documentTypeId && sd.Data != String.Empty
                                          group sd by new { sd.DocumentFieldId, s.StatusCheck } into g
                                          select new { g.Key.DocumentFieldId, g.Key.StatusCheck, FilledCells = g.Count() })
                .ToListAsync();
            var configuredCellCounts = filledCellCounts.Where(c => isChargeableByFieldId.ContainsKey(c.DocumentFieldId)).ToList();

            summary.CheckedPercent = summary.TotalSubmissions == 0 ? 0 : Math.Round(summary.TotalChecked * 100m / summary.TotalSubmissions, 2);
            summary.TotalFields = isChargeableByFieldId.Count;
            summary.TotalChargeableFields = isChargeableByFieldId.Count(f => f.Value);
            summary.TotalFilledCells = configuredCellCounts.Sum(c => c.FilledCells);
            summary.TotalChargeableFilledCellsOfChecked = configuredCellCounts
                .Where(c => isChargeableByFieldId[c.DocumentFieldId] && c.StatusCheck == SubmissionConst.CHECKED)
                .Sum(c => c.FilledCells);
            return summary;
        }

        // Số văn bản khác nhau được kiểm / QA đạt theo từng ngày và cả khoảng; ngày không có số vẫn trả 0
        public async Task<ViewProgressDailyStatsDto> FindProgressDailyStats(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDate,
            string? restrictedUserId)
        {
            var toDateExclusive = toDate.AddDays(1);
            var checkedDays = QueryCheckedDays(pairs, fromDate, toDateExclusive, restrictedUserId);
            var qaPassedDays = QueryQaPassedDays(pairs, fromDate, toDateExclusive, restrictedUserId);

            var checkedCountByDay = await CountByDayAsync(checkedDays);
            var qaPassedCountByDay = await CountByDayAsync(qaPassedDays);
            var totalChecked = await checkedDays.Select(x => x.SubmissionId).Distinct().CountAsync();
            var totalQaPassed = await qaPassedDays.Select(x => x.SubmissionId).Distinct().CountAsync();

            var stats = new ViewProgressDailyStatsDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                TotalChecked = totalChecked,
                TotalQaPassed = totalQaPassed,
            };
            for (var day = fromDate.Date; day <= toDate.Date; day = day.AddDays(1))
            {
                stats.Days.Add(new GetListProgressDailyDto
                {
                    Date = day,
                    CheckedCount = checkedCountByDay.GetValueOrDefault(day),
                    QaPassedCount = qaPassedCountByDay.GetValueOrDefault(day),
                });
            }
            return stats;
        }

        // Năng suất theo người trong khoảng ngày, không phụ thuộc QA. Lượt kiểm / chấm tính cho người bấm nếu họ là thành viên đúng vai trò của cặp
        // (kể cả đã gỡ), không thì cho người đang giữ văn bản vai trò đó (không đổi DB nên là người giữ HIỆN TẠI); không có ai giữ → dòng userId = null
        public async Task<ViewProgressUserStatsDto> FindProgressUserStats(int projectId, int documentTypeId, DateTime fromDate, DateTime toDate,
            string? restrictedUserId)
        {
            var toDateExclusive = toDate.AddDays(1);
            var stats = new ViewProgressUserStatsDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                IsQaEnabled = await _shDbContext.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(p => p.IsQaEnabled).FirstAsync(),
            };

            var pairs = ToPairs(projectId, documentTypeId);
            var dataLogs = QueryEntryLogs(pairs, fromDate, toDateExclusive);
            if (restrictedUserId != null)
            {
                dataLogs = dataLogs.Where(x => x.UserId == restrictedUserId);
            }

            var dataRows = await dataLogs
                .GroupBy(x => x.UserId)
                .Select(g => new GetListProgressDataUserDto
                {
                    UserId = g.Key,
                    UserName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.FullName).FirstOrDefault(),
                    DocumentCount = g.Select(x => x.SubmissionId).Distinct().Count(),
                    WorkingDays = g.Select(x => x.Day).Distinct().Count(),
                })
                .ToListAsync();
            // Ô có dữ liệu của trường tính tiền theo cấu hình dự án đọc giá trị hiện tại, mỗi văn bản của một người cộng một lần như tiền công
            var fieldCountByUserId = (await dataLogs
                    .Select(x => new { x.UserId, x.SubmissionId })
                    .Distinct()
                    .Select(x => new
                    {
                        x.UserId,
                        FieldCount = _shDbContext.SubmissionDatas.Count(d => d.SubmissionId == x.SubmissionId && d.Data.Trim() != ""
                            && _shDbContext.ProjectDocumentTypeDocumentFields.Any(pf => pf.ProjectId == projectId && pf.DocumentTypeId == documentTypeId
                                && pf.DocumentFieldId == d.DocumentFieldId && pf.IsChargeable)),
                    })
                    .GroupBy(x => x.UserId)
                    .Select(g => new { UserId = g.Key, FieldCount = g.Sum(x => x.FieldCount) })
                    .ToListAsync())
                .ToLookup(x => (string?)x.UserId, x => x.FieldCount);
            foreach (var dataRow in dataRows)
            {
                dataRow.FieldCount = fieldCountByUserId[dataRow.UserId].FirstOrDefault();
            }
            stats.DataUsers = MergeProgressUserRows(await FindProgressMembersAsync(projectId, documentTypeId, RoleConstants.ROLE_DATA, restrictedUserId), dataRows)
                .OrderBy(row => row.UserId == null)
                .ThenByDescending(row => row.DocumentCount)
                .ThenByDescending(row => row.FieldCount)
                .ThenBy(row => row.UserName)
                .ToList();

            if (!stats.IsQaEnabled)
            {
                return stats;
            }

            var qaLogs = QueryReviewerLogs(pairs, fromDate, toDateExclusive);
            if (restrictedUserId != null)
            {
                qaLogs = qaLogs.Where(x => x.UserId == restrictedUserId);
            }

            var qaRows = await qaLogs
                .GroupBy(x => x.UserId)
                .Select(g => new GetListProgressQaUserDto
                {
                    UserId = g.Key,
                    UserName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.FullName).FirstOrDefault(),
                    ReviewCount = g.Count(),
                    ReviewDocumentCount = g.Select(x => x.SubmissionId).Distinct().Count(),
                    PassedCount = g.Count(x => x.NewStatusQa == SubmissionConst.QA_PASSED),
                    FailedCount = g.Count(x => x.NewStatusQa == SubmissionConst.QA_FAILED),
                    WorkingDays = g.Select(x => x.Day).Distinct().Count(),
                })
                .ToListAsync();
            stats.QaUsers = MergeProgressUserRows(await FindProgressMembersAsync(projectId, documentTypeId, RoleConstants.ROLE_QA, restrictedUserId), qaRows)
                .OrderBy(row => row.UserId == null)
                .ThenByDescending(row => row.ReviewCount)
                .ThenBy(row => row.UserName)
                .ToList();
            return stats;
        }

        // Số văn bản khác nhau và số ngày làm theo người nhập trong khoảng, cùng luật "ai được tính" của năng suất theo người; userIds null = mọi người
        public async Task<List<GetListEntryUserCountDto>> FindEntryUserCounts(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDate,
            List<string>? userIds)
        {
            var entryLogs = QueryEntryLogs(pairs, fromDate, toDate.AddDays(1));
            if (userIds != null)
            {
                entryLogs = entryLogs.Where(x => x.UserId != null && userIds.Contains(x.UserId));
            }

            return await entryLogs
                .GroupBy(x => x.UserId)
                .Select(g => new GetListEntryUserCountDto
                {
                    UserId = g.Key,
                    UserName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.FullName).FirstOrDefault(),
                    DocumentCount = g.Select(x => x.SubmissionId).Distinct().Count(),
                    WorkingDays = g.Select(x => x.Day).Distinct().Count(),
                })
                .ToListAsync();
        }

        // Số văn bản khác nhau được tính cho một người nhập theo từng ngày (ngày không có số không có trong kết quả)
        public Task<Dictionary<DateTime, int>> FindEntryDailyCounts(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDate, string userId)
        {
            return CountByDayAsync(QueryEntryLogs(pairs, fromDate, toDate.AddDays(1))
                .Where(x => x.UserId == userId)
                .Select(x => new DaySubmission { Day = x.Day, SubmissionId = x.SubmissionId }));
        }

        // Lượt Đạt / Không đạt được tính cho một người chấm theo từng ngày
        public Task<List<GetListReviewerDailyDto>> FindReviewerDailyCounts(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDate, string userId)
        {
            return QueryReviewerLogs(pairs, fromDate, toDate.AddDays(1))
                .Where(x => x.UserId == userId)
                .GroupBy(x => x.Day)
                .Select(g => new GetListReviewerDailyDto
                {
                    Date = g.Key,
                    PassedCount = g.Count(x => x.NewStatusQa == SubmissionConst.QA_PASSED),
                    FailedCount = g.Count(x => x.NewStatusQa == SubmissionConst.QA_FAILED),
                })
                .ToListAsync();
        }

        // Văn bản có lượt chấm đầu tiên trong khoảng (như thống kê QA), gộp theo ngày của lượt đầu: số lượt đầu và số lượt đầu Đạt
        public async Task<List<GetListFirstReviewDailyDto>> FindFirstReviewDailyCounts(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDate)
        {
            var reviews = await FindQaReviewsAsync(pairs, fromDate, toDate.AddDays(1), null);
            return reviews
                .Where(r => r.IsFirstReview)
                .GroupBy(r => r.FirstReviewDate!.Value.Date)
                .Select(g => new GetListFirstReviewDailyDto
                {
                    Date = g.Key,
                    FirstReviewCount = g.Count(),
                    FirstPassCount = g.Count(r => r.IsFirstPassed),
                })
                .ToList();
        }

        // Trường bị đánh sai nhiều nhất: mỗi lượt Không đạt, mỗi trường bị đánh dấu trong lượt tính 1; lọc theo người nhập (xác định như thống kê QA)
        // hoặc người chấm. Tên trường trùng giữa hai loại văn bản thì kèm tên loại
        public async Task<List<GetListWrongFieldCountDto>> FindTopWrongFields(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDate,
            string? entryUserId, string? reviewerUserId, int limit)
        {
            var toDateExclusive = toDate.AddDays(1);
            var failedLogs = from q in _shDbContext.SubmissionQaLogs.AsNoTracking()
                             join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on q.SubmissionId equals s.Id
                             where q.NewStatusQa == SubmissionConst.QA_FAILED && q.CreatedDate >= fromDate && q.CreatedDate < toDateExclusive
                                 && (reviewerUserId == null || q.UserId == reviewerUserId)
                             select q;
            if (entryUserId != null)
            {
                failedLogs = from q in failedLogs
                             join e in QueryQaLogEntryUsers(failedLogs) on q.Id equals e.QaLogId
                             where e.EntryUserId == entryUserId
                             select q;
            }

            var wrongCounts = await (from f in _shDbContext.SubmissionQaLogFields.AsNoTracking()
                                     join q in failedLogs on f.SubmissionQaLogId equals q.Id
                                     select new { f.SubmissionQaLogId, f.DocumentFieldId })
                .Distinct()
                .GroupBy(x => x.DocumentFieldId)
                .Select(g => new { DocumentFieldId = g.Key, WrongCount = g.Count() })
                .OrderByDescending(x => x.WrongCount)
                .ThenBy(x => x.DocumentFieldId)
                .Take(limit)
                .ToListAsync();
            var fieldIds = wrongCounts.Select(x => x.DocumentFieldId).ToList();
            var fields = await (from d in _shDbContext.DocumentFields.IgnoreQueryFilters().AsNoTracking()
                                join t in _shDbContext.DocumentTypes.IgnoreQueryFilters().AsNoTracking() on d.DocumentTypeId equals t.Id
                                where fieldIds.Contains(d.Id)
                                select new { d.Id, d.Name, d.Deleted, d.DocumentTypeId, DocumentTypeName = t.Name })
                .ToDictionaryAsync(x => x.Id);
            var duplicatedNames = fields.Values
                .GroupBy(x => x.Name)
                .Where(g => g.Select(x => x.DocumentTypeId).Distinct().Count() > 1)
                .Select(g => g.Key)
                .ToHashSet();

            return wrongCounts
                .Where(x => fields.ContainsKey(x.DocumentFieldId))
                .Select(x =>
                {
                    var field = fields[x.DocumentFieldId];
                    var name = field.Deleted ? field.Name + SubmissionConst.DELETED_FIELD_NAME_SUFFIX : field.Name;
                    return new GetListWrongFieldCountDto
                    {
                        DocumentFieldId = x.DocumentFieldId,
                        Name = duplicatedNames.Contains(field.Name) ? string.Format(SubmissionConst.FIELD_NAME_WITH_DOCUMENT_TYPE_FORMAT, name, field.DocumentTypeName) : name,
                        WrongCount = x.WrongCount,
                    };
                })
                .ToList();
        }

        // Mọi người từng là thành viên vai trò này của cặp (kể cả dòng đã gỡ): IsRemoved = không còn dòng nào chưa gỡ
        private async Task<List<ProgressUserDto>> FindProgressMembersAsync(int projectId, int documentTypeId, string role, string? restrictedUserId)
        {
            return await _shDbContext.ProjectMembers
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.Role == role
                    && (restrictedUserId == null || m.UserId == restrictedUserId))
                .GroupBy(m => m.UserId)
                .Select(g => new ProgressUserDto
                {
                    UserId = g.Key,
                    UserName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.UserName).FirstOrDefault(),
                    FullName = _shDbContext.Users.Where(u => u.Id == g.Key).Select(u => u.FullName).FirstOrDefault(),
                    IsRemoved = !g.Any(m => !m.Deleted),
                })
                .ToListAsync();
        }

        // Dòng có số thì giữ (đánh dấu đã gỡ nếu là thành viên đã gỡ); thành viên chưa gỡ chưa làm gì vẫn có dòng 0; thành viên đã gỡ mà 0 thì bỏ
        private static List<TRow> MergeProgressUserRows<TRow>(List<ProgressUserDto> members, List<TRow> countedRows) where TRow : ProgressUserDto, new()
        {
            var removedUserIds = members.Where(member => member.IsRemoved).Select(member => member.UserId).ToHashSet();
            foreach (var countedRow in countedRows)
            {
                countedRow.IsRemoved = removedUserIds.Contains(countedRow.UserId);
            }

            var countedUserIds = countedRows.Select(countedRow => countedRow.UserId).ToHashSet();
            var emptyRows = members
                .Where(member => !member.IsRemoved && !countedUserIds.Contains(member.UserId))
                .Select(member => new TRow { UserId = member.UserId, UserName = member.UserName, FullName = member.FullName });
            return countedRows.Concat(emptyRows).ToList();
        }

        public async Task<ViewQaStatsSummaryDto> FindQaStatsSummary(FindQaStatsDto dto, DateTime fromDate, DateTime toDateExclusive, string? restrictedUserId = null)
        {
            var reviews = await FindQaReviewsAsync(ToPairs(dto.ProjectId, dto.DocumentTypeId), fromDate, toDateExclusive, restrictedUserId);
            var chargeableFieldIds = await FindConfiguredFieldIdsAsync(dto.ProjectId, dto.DocumentTypeId, true);

            var entryUserId = dto.EntryUserId?.Trim();
            var isAllEntryUsers = string.IsNullOrEmpty(entryUserId);
            var summary = BuildQaStats<ViewQaStatsSummaryDto>(
                reviews.Where(r => isAllEntryUsers || r.EntryUserId == entryUserId).ToList(),
                reviews.Where(r => r.IsFirstReview && (isAllEntryUsers || r.FirstEntryUserId == entryUserId)).ToList(),
                chargeableFieldIds);
            summary.ChargeableFieldCount = chargeableFieldIds.Count;
            return summary;
        }

        public async Task<List<GetListQaFieldStatsDto>> FindQaFieldStats(FindQaStatsDto dto, DateTime fromDate, DateTime toDateExclusive, string? restrictedUserId = null)
        {
            var entryUserId = dto.EntryUserId?.Trim();
            var reviews = (await FindQaReviewsAsync(ToPairs(dto.ProjectId, dto.DocumentTypeId), fromDate, toDateExclusive, restrictedUserId))
                .Where(r => string.IsNullOrEmpty(entryUserId) || r.EntryUserId == entryUserId)
                .ToList();
            var configuredFieldIds = await FindConfiguredFieldIdsAsync(dto.ProjectId, dto.DocumentTypeId, false);
            var chargeableFieldIds = await FindConfiguredFieldIdsAsync(dto.ProjectId, dto.DocumentTypeId, true);
            var wrongCountByFieldId = reviews
                .SelectMany(r => r.WrongDocumentFieldIds)
                .GroupBy(documentFieldId => documentFieldId)
                .ToDictionary(g => g.Key, g => g.Count());
            var documentFieldIds = configuredFieldIds.Union(wrongCountByFieldId.Keys).ToList();

            var documentFields = await _shDbContext.DocumentFields
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(d => documentFieldIds.Contains(d.Id))
                .Select(d => new { d.Id, d.Name, d.Field, d.IsChargeable, d.OrderListView, d.Deleted })
                .ToListAsync();

            return documentFields
                .OrderByDescending(d => wrongCountByFieldId.GetValueOrDefault(d.Id))
                .ThenBy(d => d.OrderListView)
                .ThenBy(d => d.Id)
                .Select(d =>
                {
                    var wrongCount = wrongCountByFieldId.GetValueOrDefault(d.Id);
                    return new GetListQaFieldStatsDto
                    {
                        DocumentFieldId = d.Id,
                        Name = d.Deleted ? d.Name + SubmissionConst.DELETED_FIELD_NAME_SUFFIX : d.Name,
                        Field = d.Field,
                        IsConfigured = configuredFieldIds.Contains(d.Id),
                        // Trường có cấu hình theo cờ của dự án; trường chỉ còn trong lượt chấm cũ không có cấu hình thì theo cờ của trường
                        IsChargeable = configuredFieldIds.Contains(d.Id) ? chargeableFieldIds.Contains(d.Id) : d.IsChargeable,
                        ReviewCount = reviews.Count,
                        WrongCount = wrongCount,
                        WrongRate = ToPercent(wrongCount, reviews.Count),
                        AccuracyRate = ToPercent(reviews.Count - wrongCount, reviews.Count),
                    };
                })
                .ToList();
        }

        public async Task<BaseResponsePagingDto<GetListQaEntryUserStatsDto>> FindQaEntryUserStatsPaging(FindPagingQaEntryUserStatsDto dto, DateTime fromDate,
            DateTime toDateExclusive, string? restrictedUserId = null)
        {
            var reviews = await FindQaReviewsAsync(ToPairs(dto.ProjectId, dto.DocumentTypeId), fromDate, toDateExclusive, restrictedUserId);
            var chargeableFieldIds = await FindConfiguredFieldIdsAsync(dto.ProjectId, dto.DocumentTypeId, true);

            var entryUserIds = reviews.Select(r => r.EntryUserId)
                .Concat(reviews.Where(r => r.IsFirstReview).Select(r => r.FirstEntryUserId))
                .Distinct()
                .ToList();
            var knownUserIds = entryUserIds.Where(userId => userId != null).Select(userId => userId!).ToList();
            var userById = await _shDbContext.Users
                .AsNoTracking()
                .Where(u => knownUserIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => new { u.UserName, u.FullName });

            var entryUsers = entryUserIds
                .Select(userId =>
                {
                    var entryUser = BuildQaStats<GetListQaEntryUserStatsDto>(
                        reviews.Where(r => r.EntryUserId == userId).ToList(),
                        reviews.Where(r => r.IsFirstReview && r.FirstEntryUserId == userId).ToList(),
                        chargeableFieldIds);
                    var user = userId != null ? userById.GetValueOrDefault(userId) : null;
                    entryUser.UserId = userId;
                    entryUser.UserName = userId == null ? SubmissionConst.UNKNOWN_ENTRY_USER_NAME : user?.UserName;
                    entryUser.FullName = user?.FullName;
                    return entryUser;
                })
                .Where(u => string.IsNullOrEmpty(dto.Keyword)
                    || (u.UserName?.Contains(dto.Keyword, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (u.FullName?.Contains(dto.Keyword, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();

            var orderedEntryUsers = dto.OrderBy == SubmissionConst.QA_STATS_ORDER_ACCURACY
                ? entryUsers.OrderBy(u => u.FieldAccuracyRate)
                : entryUsers.OrderByDescending(u => u.ReviewCount);

            return new BaseResponsePagingDto<GetListQaEntryUserStatsDto>
            {
                Items = orderedEntryUsers
                    .ThenBy(u => u.UserName, StringComparer.OrdinalIgnoreCase)
                    .Skip(dto.GetSkip())
                    .Take(dto.PageSize)
                    .ToList(),
                TotalItems = entryUsers.Count,
            };
        }

        public async Task<List<GetListSubmissionTimelineDto>> FindTimeline(int submissionId)
        {
            var checkLogs = await _shDbContext.SubmissionLogs
                .AsNoTracking()
                .Where(l => l.SubmissionId == submissionId)
                .Select(l => new { l.Id, l.UserId, l.OldStatus, l.NewStatus, l.Note, l.ChangedDataCount, l.ChangedDatas, l.Description, l.CreatedDate })
                .ToListAsync();
            var qaLogs = await _shDbContext.SubmissionQaLogs
                .AsNoTracking()
                .Where(l => l.SubmissionId == submissionId)
                .Select(l => new { l.Id, l.UserId, l.NewStatusQa, l.Reason, l.Description, l.CreatedDate })
                .ToListAsync();

            var qaLogIds = qaLogs.Select(l => l.Id).ToList();
            var wrongFieldsByQaLogId = (await (from f in _shDbContext.SubmissionQaLogFields.AsNoTracking()
                                               join d in _shDbContext.DocumentFields.IgnoreQueryFilters().AsNoTracking() on f.DocumentFieldId equals d.Id
                                               where qaLogIds.Contains(f.SubmissionQaLogId)
                                               orderby d.OrderListView, d.Id
                                               select new
                                               {
                                                   f.SubmissionQaLogId,
                                                   d.Id,
                                                   Name = d.Deleted ? d.Name + SubmissionConst.DELETED_FIELD_NAME_SUFFIX : d.Name,
                                               })
                .ToListAsync())
                .ToLookup(f => f.SubmissionQaLogId, f => new SubmissionTimelineWrongFieldDto { DocumentFieldId = f.Id, Name = f.Name });

            // ChangedDatas null = log có trước khi lưu chi tiết sửa; JSON hỏng cũng coi như null để timeline vẫn trả được
            var changesByCheckLogId = new Dictionary<int, List<SubmissionDataChange>?>();
            foreach (var log in checkLogs)
            {
                try
                {
                    changesByCheckLogId[log.Id] = log.ChangedDatas == null
                        ? null
                        : JsonSerializer.Deserialize<List<SubmissionDataChange>>(log.ChangedDatas, JsonSerializerOptions.Web);
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, $"{nameof(FindTimeline)}, ChangedDatas hỏng, submissionLogId={log.Id}");
                    changesByCheckLogId[log.Id] = null;
                }
            }
            var changedFieldIds = changesByCheckLogId.Values
                .SelectMany(changes => changes ?? [])
                .Select(change => change.DocumentFieldId)
                .Distinct()
                .ToList();
            var changedFieldById = await _shDbContext.DocumentFields
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(d => changedFieldIds.Contains(d.Id))
                .Select(d => new
                {
                    d.Id,
                    d.OrderListView,
                    Name = d.Deleted ? d.Name + SubmissionConst.DELETED_FIELD_NAME_SUFFIX : d.Name,
                })
                .ToDictionaryAsync(d => d.Id);

            var entryUserIdByQaLogId = await QueryQaLogEntryUsers(_shDbContext.SubmissionQaLogs.Where(l => l.SubmissionId == submissionId))
                .ToDictionaryAsync(e => e.QaLogId, e => e.EntryUserId);

            var userIds = checkLogs.Select(l => l.UserId)
                .Concat(qaLogs.Select(l => l.UserId))
                .Concat(entryUserIdByQaLogId.Values.Where(userId => userId != null).Select(userId => userId!))
                .Distinct()
                .ToList();
            var userById = await _shDbContext.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => new { u.UserName, u.FullName });

            var checkEvents = checkLogs.Select(l => new GetListSubmissionTimelineDto
            {
                EventType = SubmissionConst.TIMELINE_EVENT_CHECK,
                LogId = l.Id,
                CreatedDate = l.CreatedDate,
                UserId = l.UserId,
                UserName = userById.GetValueOrDefault(l.UserId)?.UserName,
                FullName = userById.GetValueOrDefault(l.UserId)?.FullName,
                Description = l.Description,
                OldStatusCheck = l.OldStatus,
                NewStatusCheck = l.NewStatus,
                Note = l.Note,
                ChangedDataCount = l.ChangedDataCount,
                ChangedFields = changesByCheckLogId[l.Id]?
                    .Where(change => changedFieldById.ContainsKey(change.DocumentFieldId))
                    .OrderBy(change => changedFieldById[change.DocumentFieldId].OrderListView)
                    .ThenBy(change => change.DocumentFieldId)
                    .Select(change => new SubmissionTimelineChangedFieldDto
                    {
                        DocumentFieldId = change.DocumentFieldId,
                        Name = changedFieldById[change.DocumentFieldId].Name,
                        OldData = change.OldData,
                        NewData = change.NewData,
                    })
                    .ToList(),
            });
            var qaEvents = qaLogs.Select(l =>
            {
                var entryUserId = entryUserIdByQaLogId[l.Id];
                return new GetListSubmissionTimelineDto
                {
                    EventType = SubmissionConst.TIMELINE_EVENT_QA,
                    LogId = l.Id,
                    CreatedDate = l.CreatedDate,
                    UserId = l.UserId,
                    UserName = userById.GetValueOrDefault(l.UserId)?.UserName,
                    FullName = userById.GetValueOrDefault(l.UserId)?.FullName,
                    Description = l.Description,
                    NewStatusQa = l.NewStatusQa,
                    Reason = l.Reason,
                    WrongFields = wrongFieldsByQaLogId[l.Id].ToList(),
                    EntryUserId = entryUserId,
                    EntryUserName = entryUserId == null ? SubmissionConst.UNKNOWN_ENTRY_USER_NAME : userById.GetValueOrDefault(entryUserId)?.UserName,
                };
            });

            return checkEvents
                .Concat(qaEvents)
                .OrderBy(e => e.CreatedDate)
                .ThenBy(e => e.EventType == SubmissionConst.TIMELINE_EVENT_CHECK ? 0 : 1)
                .ThenBy(e => e.LogId)
                .Take(SubmissionConst.TIMELINE_MAX_EVENTS)
                .ToList();
        }

        // Số văn bản sẽ xuất, cùng tập văn bản với FindExportTable để kiểm trần trước khi đọc dữ liệu
        public Task<int> CountExport(ExportSubmissionDto filter, string? restrictedUserId)
        {
            return ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId).CountAsync();
        }

        // restrictedUserId khác null thì chỉ xuất văn bản người đó đang giữ (như số "Sẽ xuất" của Count)
        public async Task<SubmissionExportTableDto> FindExportTable(ExportSubmissionDto filter, string? restrictedUserId)
        {
            var columns = filter.Columns ?? [];
            var query = ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId);
            var submissions = await query
                .OrderBy(s => s.Id)
                .Select(s => new
                {
                    s.Id,
                    s.FileName,
                    s.ProfileRange,
                    s.Box,
                    s.FileUrlS3Object,
                    s.StatusCheck,
                    s.StatusQa,
                    s.QaBy,
                    s.QaDate,
                    s.QaReason,
                    s.ModifiedBy,
                    s.ModifiedDate,
                })
                .ToListAsync();

            // Lần kiểm tra gần nhất chỉ đọc khi chọn cột người / thời gian kiểm tra, tránh subquery SubmissionLog trên toàn bộ văn bản
            var lastLogBySubmissionId = new Dictionary<int, (string? UserId, DateTime? CreatedDate)>();
            if (columns.Contains(SubmissionConst.EXPORT_COLUMN_CHECKED_BY) || columns.Contains(SubmissionConst.EXPORT_COLUMN_CHECKED_DATE))
            {
                lastLogBySubmissionId = await (from s in query
                                               let lastLog = _shDbContext.SubmissionLogs
                                                   .Where(l => l.SubmissionId == s.Id)
                                                   .OrderByDescending(l => l.CreatedDate)
                                                   .ThenByDescending(l => l.Id)
                                                   .FirstOrDefault()
                                               select new { SubmissionId = s.Id, lastLog.UserId, lastLog.CreatedDate })
                    .ToDictionaryAsync(l => l.SubmissionId, l => ((string?)l.UserId, l.CreatedDate));
            }

            var documentFields = (await FindPairFieldsAsync(filter.ProjectId, filter.DocumentTypeId))
                .Select(f => f.DocumentField)
                .Where(d => d.IsShowTableView)
                .OrderBy(d => d.OrderTableView)
                .ThenBy(d => d.Id)
                .ToList();
            var documentFieldIds = documentFields.Select(d => d.Id).ToList();

            // Không lọc SubmissionId IN (truy vấn lọc) ở SQL: plan dựng cho dự án nhỏ dùng lại cho dự án lớn chạy quá CommandTimeout.
            // Đọc ô của cặp theo luồng, chỉ giữ ô của văn bản đã nạp ở trên
            var submissionIds = submissions.Select(s => s.Id).ToHashSet();
            var dataByCell = new Dictionary<(int SubmissionId, int DocumentFieldId), string>();
            await foreach (var sd in _shDbContext.SubmissionDatas
                .AsNoTracking()
                .Where(sd => sd.ProjectId == filter.ProjectId && sd.DocumentTypeId == filter.DocumentTypeId && documentFieldIds.Contains(sd.DocumentFieldId))
                .Select(sd => new { sd.SubmissionId, sd.DocumentFieldId, sd.Data })
                .AsAsyncEnumerable())
            {
                if (submissionIds.Contains(sd.SubmissionId))
                {
                    dataByCell.Add((sd.SubmissionId, sd.DocumentFieldId), sd.Data);
                }
            }

            var userIds = new List<string?>();
            if (columns.Contains(SubmissionConst.EXPORT_COLUMN_CHECKED_BY))
            {
                userIds.AddRange(lastLogBySubmissionId.Values.Select(l => l.UserId));
            }
            if (columns.Contains(SubmissionConst.EXPORT_COLUMN_QA_BY))
            {
                userIds.AddRange(submissions.Select(s => s.QaBy));
            }
            if (columns.Contains(SubmissionConst.EXPORT_COLUMN_MODIFIED_BY))
            {
                userIds.AddRange(submissions.Select(s => s.ModifiedBy));
            }
            var distinctUserIds = userIds.OfType<string>().Distinct().ToList();
            // Hiện họ tên, trống thì tên đăng nhập; user đã xoá không có trong dictionary nên ô để trống
            var displayNameById = await _shDbContext.Users
                .AsNoTracking()
                .Where(u => distinctUserIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.UserName })
                .ToDictionaryAsync(u => u.Id, u => String.IsNullOrWhiteSpace(u.FullName) ? u.UserName ?? String.Empty : u.FullName);

            return new SubmissionExportTableDto
            {
                ProjectName = await _shDbContext.Projects.AsNoTracking().Where(p => p.Id == filter.ProjectId).Select(p => p.Name).FirstOrDefaultAsync()
                    ?? String.Empty,
                DocumentTypeName = await _shDbContext.DocumentTypes.AsNoTracking().Where(d => d.Id == filter.DocumentTypeId).Select(d => d.Name).FirstOrDefaultAsync()
                    ?? String.Empty,
                Headers = SubmissionConst.EXPORT_BASE_HEADERS.Concat(columns.Select(column => SubmissionConst.EXPORT_COLUMN_HEADERS[column])).Concat(documentFields.Select(d => d.Name)).ToList(),
                Rows = submissions.Select((s, index) => new List<string>
                    {
                        (index + 1).ToString(),
                        s.FileName,
                        s.ProfileRange,
                        s.Box,
                    }
                    .Concat(columns.Select(column => column switch
                    {
                        SubmissionConst.EXPORT_COLUMN_FILE_URL => s.FileUrlS3Object,
                        SubmissionConst.EXPORT_COLUMN_CHECK_STATUS => SubmissionConst.CHECK_STATUS_NAMES.GetValueOrDefault(s.StatusCheck, String.Empty),
                        SubmissionConst.EXPORT_COLUMN_CHECKED_BY => lastLogBySubmissionId.GetValueOrDefault(s.Id).UserId is string checkedBy
                            ? displayNameById.GetValueOrDefault(checkedBy, String.Empty) : String.Empty,
                        SubmissionConst.EXPORT_COLUMN_CHECKED_DATE => lastLogBySubmissionId.GetValueOrDefault(s.Id).CreatedDate?.ToString(SubmissionConst.EXPORT_DATE_FORMAT) ?? String.Empty,
                        SubmissionConst.EXPORT_COLUMN_QA_STATUS => SubmissionConst.QA_STATUS_NAMES.GetValueOrDefault(s.StatusQa, String.Empty),
                        SubmissionConst.EXPORT_COLUMN_QA_BY => s.QaBy != null ? displayNameById.GetValueOrDefault(s.QaBy, String.Empty) : String.Empty,
                        SubmissionConst.EXPORT_COLUMN_QA_DATE => s.QaDate?.ToString(SubmissionConst.EXPORT_DATE_FORMAT) ?? String.Empty,
                        SubmissionConst.EXPORT_COLUMN_QA_REASON => s.QaReason ?? String.Empty,
                        SubmissionConst.EXPORT_COLUMN_MODIFIED_BY => s.ModifiedBy != null ? displayNameById.GetValueOrDefault(s.ModifiedBy, String.Empty) : String.Empty,
                        SubmissionConst.EXPORT_COLUMN_MODIFIED_DATE => s.ModifiedDate?.ToString(SubmissionConst.EXPORT_DATE_FORMAT) ?? String.Empty,
                        _ => String.Empty,
                    }))
                    .Concat(documentFieldIds.Select(fieldId => dataByCell.GetValueOrDefault((s.Id, fieldId), String.Empty)))
                    .ToList())
                    .ToList(),
            };
        }

        // Dữ liệu cho bảng gộp theo hồ sơ: đúng tập văn bản của FindExportTable (cùng bộ lọc) nhưng đọc mọi trường của cặp, không phụ thuộc cột đã chọn
        public async Task<SubmissionProfileSummarySourceDto> FindProfileSummarySource(ExportSubmissionDto filter, string? restrictedUserId)
        {
            var query = ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId);
            var submissions = await query
                .OrderBy(s => s.Id)
                .Select(s => new { s.Id, s.Box, s.ProfileRange, s.PageCount })
                .ToListAsync();

            var documentFields = (await FindPairFieldsAsync(filter.ProjectId, filter.DocumentTypeId))
                .Select(f => f.DocumentField)
                .OrderBy(d => d.OrderTableView)
                .ThenBy(d => d.Id)
                .ToList();
            var documentFieldIds = documentFields.Select(d => d.Id).ToList();
            var fieldNameById = documentFields.ToDictionary(d => d.Id, d => d.Name);

            // Như FindExportTable: đọc ô của cặp theo luồng, chỉ giữ ô của văn bản đã nạp (không lọc SubmissionId IN ở SQL)
            var valuesBySubmissionId = submissions.ToDictionary(s => s.Id, _ => new List<ProfileSummaryValue>());
            await foreach (var sd in _shDbContext.SubmissionDatas
                .AsNoTracking()
                .Where(sd => sd.ProjectId == filter.ProjectId && sd.DocumentTypeId == filter.DocumentTypeId && documentFieldIds.Contains(sd.DocumentFieldId))
                .Select(sd => new { sd.SubmissionId, sd.DocumentFieldId, sd.Data })
                .AsAsyncEnumerable())
            {
                if (valuesBySubmissionId.TryGetValue(sd.SubmissionId, out var values))
                {
                    values.Add(new ProfileSummaryValue(fieldNameById[sd.DocumentFieldId], sd.Data));
                }
            }

            return new SubmissionProfileSummarySourceDto
            {
                FieldNames = documentFields.Select(d => d.Name).ToList(),
                Submissions = submissions
                    .Select(s => new ProfileSummarySubmission(s.Box, s.ProfileRange, s.PageCount, valuesBySubmissionId[s.Id]))
                    .ToList(),
            };
        }

        public async Task<SubmissionExportNameDto?> FindExportName(int projectId, int documentTypeId)
        {
            return await (from p in _shDbContext.Projects.AsNoTracking()
                          from d in _shDbContext.DocumentTypes.AsNoTracking()
                          where p.Id == projectId && d.Id == documentTypeId
                          select new SubmissionExportNameDto { ProjectName = p.Name, DocumentTypeName = d.Name })
                .FirstOrDefaultAsync();
        }

        // restrictedUserId khác null thì chỉ lấy lượt chấm trên văn bản người đó đang giữ (như ApplyFilter); lượt tự đạt theo mẫu không phải QA chấm nên bỏ
        private async Task<List<QaReview>> FindQaReviewsAsync(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDateExclusive,
            string? restrictedUserId)
        {
            var qaLogs = from q in _shDbContext.SubmissionQaLogs.AsNoTracking()
                         join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on q.SubmissionId equals s.Id
                         where !q.IsAutoPassed && q.CreatedDate >= fromDate && q.CreatedDate < toDateExclusive
                             && (restrictedUserId == null || _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.UserId == restrictedUserId))
                         select q;

            var reviewLogs = await (from q in qaLogs
                                    join e in QueryQaLogEntryUsers(qaLogs) on q.Id equals e.QaLogId
                                    select new
                                    {
                                        q.Id,
                                        q.SubmissionId,
                                        q.NewStatusQa,
                                        q.CreatedDate,
                                        e.EntryUserId,
                                        IsFirstReview = !_shDbContext.SubmissionQaLogs.Any(o => o.SubmissionId == q.SubmissionId && o.Id < q.Id && !o.IsAutoPassed),
                                    })
                .ToListAsync();

            var wrongFieldIdsByQaLogId = (await (from f in _shDbContext.SubmissionQaLogFields.AsNoTracking()
                                                 join q in qaLogs on f.SubmissionQaLogId equals q.Id
                                                 select new { f.SubmissionQaLogId, f.DocumentFieldId })
                .ToListAsync())
                .ToLookup(f => f.SubmissionQaLogId, f => f.DocumentFieldId);

            return reviewLogs
                .GroupBy(l => l.SubmissionId)
                .Select(g =>
                {
                    var lastLog = g.MaxBy(l => l.Id)!;
                    var firstLog = g.FirstOrDefault(l => l.IsFirstReview);
                    return new QaReview(g.Key, lastLog.NewStatusQa, lastLog.EntryUserId, wrongFieldIdsByQaLogId[lastLog.Id].ToList(),
                        firstLog != null, firstLog?.NewStatusQa == SubmissionConst.QA_PASSED, firstLog?.EntryUserId, firstLog?.CreatedDate);
                })
                .ToList();
        }

        private static List<SubmissionPairDto> ToPairs(int projectId, int documentTypeId)
        {
            return [new SubmissionPairDto { ProjectId = projectId, DocumentTypeId = documentTypeId }];
        }

        // Lượt kiểm đưa văn bản vào Đã kiểm (bỏ tái kiểm văn bản đang Đã kiểm); restrictedUserId khác null thì chỉ văn bản người đó đang giữ
        private IQueryable<DaySubmission> QueryCheckedDays(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDateExclusive,
            string? restrictedUserId)
        {
            return from l in _shDbContext.SubmissionLogs.AsNoTracking()
                   join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on l.SubmissionId equals s.Id
                   where l.NewStatus == SubmissionConst.CHECKED && l.OldStatus != SubmissionConst.CHECKED
                       && l.CreatedDate >= fromDate && l.CreatedDate < toDateExclusive
                       && (restrictedUserId == null || _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.UserId == restrictedUserId))
                   select new DaySubmission { Day = l.CreatedDate!.Value.Date, SubmissionId = l.SubmissionId };
        }

        // Lượt chuyển văn bản sang QA Đạt (chấm Đạt lại văn bản đang Đạt không tính); restrictedUserId khác null thì chỉ văn bản người đó đang giữ
        private IQueryable<DaySubmission> QueryQaPassedDays(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDateExclusive,
            string? restrictedUserId)
        {
            return from q in _shDbContext.SubmissionQaLogs.AsNoTracking()
                   join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on q.SubmissionId equals s.Id
                   where q.NewStatusQa == SubmissionConst.QA_PASSED && q.OldStatusQa != SubmissionConst.QA_PASSED
                       && q.CreatedDate >= fromDate && q.CreatedDate < toDateExclusive
                       && (restrictedUserId == null || _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.UserId == restrictedUserId))
                   select new DaySubmission { Day = q.CreatedDate!.Value.Date, SubmissionId = q.SubmissionId };
        }

        // Lượt kiểm đưa văn bản vào Đã kiểm, tính cho người bấm nếu họ là thành viên Data của cặp (kể cả đã gỡ), không thì cho người
        // đang giữ Data HIỆN TẠI; không ai giữ → UserId = null
        private IQueryable<UserDaySubmission> QueryEntryLogs(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDateExclusive)
        {
            // IgnoreQueryFilters tắt lọc xoá mềm cho cả câu, nên log / văn bản / người giữ phải tự lọc Deleted
            return from l in _shDbContext.SubmissionLogs.AsNoTracking()
                   join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on l.SubmissionId equals s.Id
                   where !l.Deleted && !s.Deleted
                       && l.NewStatus == SubmissionConst.CHECKED && l.OldStatus != SubmissionConst.CHECKED
                       && l.CreatedDate >= fromDate && l.CreatedDate < toDateExclusive
                   select new UserDaySubmission
                   {
                       SubmissionId = l.SubmissionId,
                       Day = l.CreatedDate!.Value.Date,
                       UserId = _shDbContext.ProjectMembers.IgnoreQueryFilters().Any(m => m.ProjectId == s.ProjectId && m.DocumentTypeId == s.DocumentTypeId
                               && m.UserId == l.UserId && m.Role == RoleConstants.ROLE_DATA)
                           ? l.UserId
                           : _shDbContext.SubmissionUsers.Where(u => u.SubmissionId == l.SubmissionId && u.Role == RoleConstants.ROLE_DATA && !u.Deleted)
                               .Select(u => u.UserId).FirstOrDefault(),
                   };
        }

        // Lượt chấm QA tính cho người bấm nếu họ là thành viên QA của cặp (kể cả đã gỡ), không thì cho người đang giữ QA; lượt Đạt → Đạt
        // (Admin chấm lại văn bản đang Đạt) không tính, cùng luật tiền QA; lượt tự đạt theo mẫu không tính năng suất (vẫn tính tiền công)
        private IQueryable<ReviewerDaySubmission> QueryReviewerLogs(List<SubmissionPairDto>? pairs, DateTime fromDate, DateTime toDateExclusive)
        {
            // Dự án không QA thì lượt chấm không được tính, như khối lượng tiền QA; IgnoreQueryFilters tắt lọc xoá mềm cho cả câu nên tự lọc Deleted
            return from q in _shDbContext.SubmissionQaLogs.AsNoTracking()
                   join s in _shDbContext.Submissions.AsNoTracking().ScopePairs(pairs) on q.SubmissionId equals s.Id
                   where !q.Deleted && !s.Deleted && !q.IsAutoPassed
                       && q.CreatedDate >= fromDate && q.CreatedDate < toDateExclusive
                       && (q.OldStatusQa != SubmissionConst.QA_PASSED || q.NewStatusQa != SubmissionConst.QA_PASSED)
                       && _shDbContext.Projects.Any(p => p.Id == s.ProjectId && p.IsQaEnabled && !p.Deleted)
                   select new ReviewerDaySubmission
                   {
                       SubmissionId = q.SubmissionId,
                       NewStatusQa = q.NewStatusQa,
                       Day = q.CreatedDate!.Value.Date,
                       UserId = _shDbContext.ProjectMembers.IgnoreQueryFilters().Any(m => m.ProjectId == s.ProjectId && m.DocumentTypeId == s.DocumentTypeId
                               && m.UserId == q.UserId && m.Role == RoleConstants.ROLE_QA)
                           ? q.UserId
                           : _shDbContext.SubmissionUsers.Where(u => u.SubmissionId == q.SubmissionId && u.Role == RoleConstants.ROLE_QA && !u.Deleted)
                               .Select(u => u.UserId).FirstOrDefault(),
                   };
        }

        // Số văn bản khác nhau theo ngày (một văn bản nhiều lượt trong ngày tính 1), đếm ở SQL
        private static Task<Dictionary<DateTime, int>> CountByDayAsync(IQueryable<DaySubmission> daySubmissions)
        {
            return daySubmissions
                .Distinct()
                .GroupBy(x => x.Day)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Day, x => x.Count);
        }

        private IQueryable<QaLogEntryUser> QueryQaLogEntryUsers(IQueryable<SubmissionQaLog> qaLogs)
        {
            return qaLogs.Select(q => new QaLogEntryUser
            {
                QaLogId = q.Id,
                EntryUserId = _shDbContext.SubmissionLogs
                    .Where(l => l.SubmissionId == q.SubmissionId && l.CreatedDate <= q.CreatedDate)
                    .OrderByDescending(l => l.CreatedDate)
                    .ThenByDescending(l => l.Id)
                    .Select(l => l.UserId)
                    .FirstOrDefault(),
            });
        }

        // Id trường có dòng cấu hình của cặp (kể cả trường đã xoá mà dự án đã chốt còn giữ cấu hình); isChargeableOnly lọc theo cờ Tính tiền của dự án
        private async Task<HashSet<int>> FindConfiguredFieldIdsAsync(int projectId, int documentTypeId, bool isChargeableOnly)
        {
            return (await _shDbContext.ProjectDocumentTypeDocumentFields
                .AsNoTracking()
                .Where(pf => pf.ProjectId == projectId && pf.DocumentTypeId == documentTypeId && (!isChargeableOnly || pf.IsChargeable))
                .Select(pf => pf.DocumentFieldId)
                .ToListAsync())
                .ToHashSet();
        }

        // Trường của cặp theo dòng cấu hình kèm cờ Tính tiền của dự án, gồm trường đã xoá mà dự án đã chốt còn giữ cấu hình.
        // Đọc trường ở truy vấn riêng vì IgnoreQueryFilters áp cho cả truy vấn, gộp chung sẽ lấy cả dòng cấu hình đã xoá mềm
        private async Task<List<PairField>> FindPairFieldsAsync(int projectId, int documentTypeId)
        {
            var isChargeableByFieldId = await _shDbContext.ProjectDocumentTypeDocumentFields
                .AsNoTracking()
                .Where(pf => pf.ProjectId == projectId && pf.DocumentTypeId == documentTypeId)
                .ToDictionaryAsync(pf => pf.DocumentFieldId, pf => pf.IsChargeable);
            var documentFieldIds = isChargeableByFieldId.Keys.ToList();
            var documentFields = await _shDbContext.DocumentFields
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(d => documentFieldIds.Contains(d.Id))
                .ToListAsync();
            return documentFields.Select(d => new PairField(d, isChargeableByFieldId[d.Id])).ToList();
        }

        private static TStats BuildQaStats<TStats>(IReadOnlyCollection<QaReview> reviews, IReadOnlyCollection<QaReview> firstReviews,
            IReadOnlySet<int> chargeableFieldIds) where TStats : QaStatsMetricDto, new()
        {
            var reviewedDocumentCount = reviews.Select(r => r.SubmissionId).Distinct().Count();
            var failedCount = reviews.Count(r => r.NewStatusQa == SubmissionConst.QA_FAILED);
            var firstPassCount = firstReviews.Count(r => r.IsFirstPassed);
            var wrongFieldCount = reviews.Sum(r => r.WrongDocumentFieldIds.Count(chargeableFieldIds.Contains));
            var reviewedCellCount = reviews.Count * chargeableFieldIds.Count;

            return new TStats
            {
                ReviewCount = reviews.Count,
                PassedCount = reviews.Count(r => r.NewStatusQa == SubmissionConst.QA_PASSED),
                FailedCount = failedCount,
                ReviewedDocumentCount = reviewedDocumentCount,
                FirstReviewCount = firstReviews.Count,
                FirstPassCount = firstPassCount,
                FirstPassRate = ToPercent(firstPassCount, firstReviews.Count),
                WrongFieldCount = wrongFieldCount,
                ReviewedCellCount = reviewedCellCount,
                FieldAccuracyRate = ToPercent(reviewedCellCount - wrongFieldCount, reviewedCellCount),
                AvgReturnPerDocument = reviewedDocumentCount == 0 ? 0 : Math.Round((decimal)failedCount / reviewedDocumentCount, 2),
            };
        }

        private static decimal ToPercent(int value, int total)
        {
            return total == 0 ? 0 : Math.Round(value * 100m / total, 2);
        }

        private static SubmissionTreeCountDto SumTreeCounts(IEnumerable<SubmissionTreeCountDto> counts)
        {
            var countList = counts.ToList();
            return new SubmissionTreeCountDto
            {
                Total = countList.Sum(c => c.Total),
                TotalNotChecked = countList.Sum(c => c.TotalNotChecked),
                TotalChecked = countList.Sum(c => c.TotalChecked),
                TotalReturned = countList.Sum(c => c.TotalReturned),
                TotalQaPassed = countList.Sum(c => c.TotalQaPassed),
                TotalQaFailed = countList.Sum(c => c.TotalQaFailed),
            };
        }

        private async Task FillFieldsAndPositionAsync(ViewSubmissionDetailDto detail, ISubmissionFilter filter, bool includePosition, string? restrictedUserId)
        {
            var pairFields = await FindPairFieldsAsync(detail.ProjectId, detail.DocumentTypeId);
            var dataByFieldId = await _shDbContext.SubmissionDatas
                .AsNoTracking()
                .Where(sd => sd.SubmissionId == detail.Id)
                .ToDictionaryAsync(sd => sd.DocumentFieldId);
            detail.VersionDate = SubmissionDomainService.GetVersionDate(detail.ModifiedDate, detail.CreatedDate,
                dataByFieldId.Values.Select(sd => sd.ModifiedDate ?? sd.CreatedDate));
            if (detail.ModifiedBy != null)
            {
                detail.ModifiedUserName = await _shDbContext.Users
                    .AsNoTracking()
                    .Where(u => u.Id == detail.ModifiedBy)
                    .Select(u => u.UserName)
                    .FirstOrDefaultAsync();
            }
            var enumIds = pairFields.Where(f => f.DocumentField.EnumId != null).Select(f => f.DocumentField.EnumId!.Value).Distinct().ToList();
            var enumValuesJsonById = await _shDbContext.DocumentEnums
                .AsNoTracking()
                .Where(e => enumIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id, e => e.ValuesJson);
            detail.Fields = pairFields
                .OrderBy(f => f.DocumentField.OrderListView)
                .ThenBy(f => f.DocumentField.Id)
                .Select(f =>
                {
                    var d = f.DocumentField;
                    var sd = dataByFieldId.GetValueOrDefault(d.Id);
                    var enumValuesJson = d.EnumId != null ? enumValuesJsonById.GetValueOrDefault(d.EnumId.Value) : null;
                    return new SubmissionFieldDto
                    {
                        DocumentFieldId = d.Id,
                        Name = d.Name,
                        Field = d.Field,
                        FieldType = d.FieldType,
                        IsShow = d.IsShow,
                        IsChargeable = f.IsChargeable,
                        OrderListView = d.OrderListView,
                        IsShowListView = d.IsShowListView,
                        Width = d.Width,
                        SubmissionDataId = sd?.Id,
                        Data = sd?.Data ?? String.Empty,
                        IndexGoogleSheet = sd?.IndexGoogleSheet,
                        EnumValues = enumValuesJson != null ? DocumentFieldDomainService.ParseEnumValues(enumValuesJson) : null,
                    };
                })
                .ToList();

            if (detail.StatusQa == SubmissionConst.QA_FAILED)
            {
                detail.QaWrongDocumentFieldIds = await _shDbContext.SubmissionQaLogFields
                    .AsNoTracking()
                    .Where(f => f.SubmissionQaLogId == _shDbContext.SubmissionQaLogs
                        .Where(l => l.SubmissionId == detail.Id)
                        .OrderByDescending(l => l.CreatedDate)
                        .ThenByDescending(l => l.Id)
                        .Select(l => l.Id)
                        .FirstOrDefault())
                    .OrderBy(f => f.DocumentFieldId)
                    .Select(f => f.DocumentFieldId)
                    .ToListAsync();
            }

            if (includePosition)
            {
                var counts = await ApplyFilter(filter, filter.StatusCheck, filter.StatusQa, restrictedUserId)
                    .GroupBy(_ => 1)
                    .Select(g => new
                    {
                        TotalItems = g.Count(),
                        BeforeCount = g.Count(s => s.Id < detail.Id),
                        IsMatched = g.Count(s => s.Id == detail.Id),
                    })
                    .SingleOrDefaultAsync();

                detail.TotalItems = counts?.TotalItems ?? 0;
                detail.Position = counts is { IsMatched: > 0 } ? counts.BeforeCount + 1 : null;
            }
        }

        // Lọc văn bản của cặp theo bộ lọc chung; restrictedUserId khác null thì chỉ giữ văn bản người đó đang giữ
        private IQueryable<Submission> ApplyFilter(ISubmissionFilter filter, int? statusCheck, int? statusQa, string? restrictedUserId, bool includeKeyword = true,
            int? excludedDocumentFieldId = null)
        {
            var query = _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == filter.ProjectId && s.DocumentTypeId == filter.DocumentTypeId);

            if (statusCheck.HasValue)
            {
                query = query.Where(s => s.StatusCheck == statusCheck.Value);
            }

            if (statusQa.HasValue)
            {
                query = query.Where(s => s.StatusQa == statusQa.Value);
            }

            var keyword = filter.Keyword?.Trim();
            if (includeKeyword && !string.IsNullOrEmpty(keyword))
            {
                query = query.Where(s => s.FileName.Contains(keyword) || s.ProfileRange.Contains(keyword) || s.Box.Contains(keyword));
            }

            if (filter.QaTicketId is int qaTicketId)
            {
                query = query.Where(s => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_QA
                    && u.TicketId == qaTicketId));
            }

            if (filter.IsSample is bool isSample)
            {
                query = query.Where(s => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_QA
                    && u.IsSample == isSample && (filter.QaTicketId == null || u.TicketId == filter.QaTicketId)));
            }

            if (restrictedUserId != null)
            {
                query = query.Where(s => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.UserId == restrictedUserId));
            }

            if (filter.AssignmentTicketId is int assignmentTicketId)
            {
                query = query.Where(s => _shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA
                    && u.TicketId == assignmentTicketId));
            }

            // Về pool: bị trả và không còn người nhập giữ; Data / QA đã bị giới hạn theo người giữ nên bỏ qua lọc này
            if (filter.InPool == true && restrictedUserId == null)
            {
                query = query.Where(s => s.StatusCheck == SubmissionConst.RETURNED
                    && !_shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_DATA));
            }

            query = ApplyFieldFilter(query, filter.DocumentFieldId1, filter.FieldValue1, filter.IsEmpty1, excludedDocumentFieldId);
            return ApplyFieldFilter(query, filter.DocumentFieldId2, filter.FieldValue2, filter.IsEmpty2, excludedDocumentFieldId);
        }

        private IQueryable<Submission> ApplyFieldFilter(IQueryable<Submission> query, int? documentFieldId, string? fieldValue, bool? isEmpty,
            int? excludedDocumentFieldId)
        {
            if (!documentFieldId.HasValue || documentFieldId == excludedDocumentFieldId)
            {
                return query;
            }

            var fieldId = documentFieldId.Value;
            // Trường trống = không có dòng dữ liệu của trường, hoặc dữ liệu chỉ toàn khoảng trắng
            if (isEmpty == true)
            {
                return query.Where(s => !_shDbContext.SubmissionDatas.Any(sd => sd.SubmissionId == s.Id && sd.DocumentFieldId == fieldId
                    && sd.Data.Trim() != String.Empty));
            }

            var value = fieldValue?.Trim();
            if (string.IsNullOrEmpty(value))
            {
                return query;
            }

            return query.Where(s => _shDbContext.SubmissionDatas.Any(sd => sd.SubmissionId == s.Id && sd.DocumentFieldId == fieldId && sd.Data == value));
        }
    }
}
