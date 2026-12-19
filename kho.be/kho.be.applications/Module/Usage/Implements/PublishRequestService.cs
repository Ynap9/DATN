using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Usage.Dtos.PublishRequest;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    public class PublishRequestService : BaseService, IPublishRequestService
    {
        private readonly IPermissionService _permissionService;
        private readonly INotificationService _notificationService;

        public PublishRequestService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PublishRequestService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, INotificationService notificationService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _notificationService = notificationService;
        }

        // Phân trang đề xuất công bố theo trạng thái, tìm theo mã / tên người đề xuất, mới → cũ
        public PagingResult<GetListPublishRequestDto> FindRequestPaging(FindPagingPublishRequestDto dto)
        {
            _logger.LogInformation($"{nameof(FindRequestPaging)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var query = from r in _khoDbContext.PublishRequests
                        join u in _khoDbContext.Users on r.ProposedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where (dto.Status == null || r.Status == dto.Status)
                            && (string.IsNullOrEmpty(dto.Keyword) || r.Code.Contains(dto.Keyword) || (u != null && u.FullName.Contains(dto.Keyword)))
                        orderby r.ProposedDate descending, r.Id descending
                        select new GetListPublishRequestDto
                        {
                            Id = r.Id,
                            Code = r.Code,
                            Reason = r.Reason,
                            Status = r.Status,
                            ProposedByName = u != null ? u.FullName : null,
                            ProposedDate = r.ProposedDate,
                            DossierCount = _khoDbContext.PublishRequestDossiers.Count(x => x.RequestId == r.Id),
                            IsMine = r.ProposedBy == currentUserId,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.StatusName = PublishConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
            }
            return new PagingResult<GetListPublishRequestDto> { Items = items, TotalItems = total };
        }

        // Chi tiết đề xuất: người đề xuất / người xử lý, từng hồ sơ mức và khoanh vùng cũ → mới, đã áp hay bỏ qua
        public FindPublishRequestByIdDto FindRequestById(int id)
        {
            _logger.LogInformation($"{nameof(FindRequestById)} id={id}");
            var currentUserId = getCurrentUserId();
            var request = (from r in _khoDbContext.PublishRequests
                           join u in _khoDbContext.Users on r.ProposedBy equals u.Id into proposers
                           from u in proposers.DefaultIfEmpty()
                           join du in _khoDbContext.Users on r.DecidedBy equals du.Id into deciders
                           from du in deciders.DefaultIfEmpty()
                           where r.Id == id
                           select new FindPublishRequestByIdDto
                           {
                               Id = r.Id,
                               Code = r.Code,
                               Reason = r.Reason,
                               Status = r.Status,
                               ProposedByName = u != null ? u.FullName : null,
                               ProposedDate = r.ProposedDate,
                               IsMine = r.ProposedBy == currentUserId,
                               DecidedByName = du != null ? du.FullName : null,
                               DecidedDate = r.DecidedDate,
                               DecisionNote = r.DecisionNote,
                           }).FirstOrDefault()
                          ?? throw new UserFriendlyException(ErrorCodes.UsageErrorPublishRequestNotFound);
            request.StatusName = PublishConst.STATUS_NAMES.GetValueOrDefault(request.Status, String.Empty);
            // Hồ sơ đã xoá mềm vẫn hiện để đề xuất cũ còn đọc được
            request.Dossiers = (from x in _khoDbContext.PublishRequestDossiers
                                join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on x.DossierId equals d.Id
                                where x.RequestId == id
                                orderby d.FileCode, d.Id
                                select new PublishRequestDossierDto
                                {
                                    DossierId = d.Id,
                                    FileCode = d.FileCode,
                                    Title = d.Title,
                                    OldLevel = x.OldLevel,
                                    NewLevel = x.NewLevel,
                                    OldNationalityScope = x.OldNationalityScope,
                                    NewNationalityScope = x.NewNationalityScope,
                                    OldOrganizationScope = x.OldOrganizationScope,
                                    NewOrganizationScope = x.NewOrganizationScope,
                                    Applied = x.Applied,
                                    SkipReason = x.SkipReason,
                                }).ToList();
            foreach (var item in request.Dossiers)
            {
                item.OldLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(item.OldLevel, String.Empty);
                item.NewLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(item.NewLevel, String.Empty);
                item.NewNationalityScopeName = FindScopeName(ReaderConst.NATIONALITY_NAMES, item.NewNationalityScope);
                item.NewOrganizationScopeName = FindScopeName(ReaderConst.ORGANIZATION_NAMES, item.NewOrganizationScope);
            }
            return request;
        }

        // Đề xuất mức công bố + khoanh vùng cho các hồ sơ Đang lưu; người có quyền duyệt hạ mức thì đề xuất tự duyệt ngay
        public async Task<CreatePublishRequestResultDto> CreateRequest(CreatePublishRequestDto dto)
        {
            _logger.LogInformation($"{nameof(CreateRequest)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var reason = dto.Reason?.Trim() ?? String.Empty;
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorPublishReasonRequired);
            }
            if (reason.Length > PublishConst.REASON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(PublishConst.TEXT_TOO_LONG_FORMAT, PublishConst.REASON_MAX_LENGTH));
            }
            var dossierIds = (dto.DossierIds ?? []).Distinct().ToList();
            if (dossierIds.Count > PublishConst.MAX_DOSSIERS_PER_REQUEST)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(PublishConst.TOO_MANY_DOSSIERS_FORMAT, PublishConst.MAX_DOSSIERS_PER_REQUEST));
            }
            if (dossierIds.Count == 0 || !PublishConst.LEVEL_NAMES.ContainsKey(dto.Level)
                || !IsValidScope(ReaderConst.NATIONALITY_NAMES, dto.NationalityScope) || !IsValidScope(ReaderConst.ORGANIZATION_NAMES, dto.OrganizationScope))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorPublishInvalid);
            }
            var level = dto.Level;
            // Hồ sơ Ẩn không ai thấy nên khoanh vùng không còn nghĩa
            var nationalityScope = level == PublishConst.LEVEL_HIDDEN ? null : dto.NationalityScope;
            var organizationScope = level == PublishConst.LEVEL_HIDDEN ? null : dto.OrganizationScope;
            var canApprove = _permissionService.HasAnyPermission(currentUserId, [PermissionConstants.FUNCTION_PUBLISH_APPROVE]);

            PublishRequest request;
            List<PublishRequestDossier> rows;
            var autoApproved = false;
            var result = new ApprovePublishRequestResultDto();
            // Transaction giữ khoá tạo đề xuất tới lúc lưu: kiểm "đang có đề xuất chờ duyệt" và sinh số mã không bị hai người chen nhau
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                _khoDbContext.Database.ExecuteSqlRaw(PublishConst.CREATE_LOCK_SQL);
                var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id)).ToList();
                if (dossiers.Count != dossierIds.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
                }
                EnsureNoDossier(dossiers.Where(d => d.Status != ArchiveConst.STATUS_ACTIVE), ErrorCodes.UsageErrorPublishDossierNotActive);
                var pending = (from x in _khoDbContext.PublishRequestDossiers
                               join r in _khoDbContext.PublishRequests on x.RequestId equals r.Id
                               where r.Status == PublishConst.STATUS_PENDING && dossierIds.Contains(x.DossierId)
                               select new { x.DossierId, r.Code }).ToList();
                if (pending.Count > 0)
                {
                    var fileCodes = dossiers.ToDictionary(d => d.Id, d => d.FileCode);
                    throw new UserFriendlyException(ErrorCodes.UsageErrorPublishDossierPending, String.Format(PublishConst.DOSSIER_LIST_FORMAT,
                        ErrorMessages.GetMessage(ErrorCodes.UsageErrorPublishDossierPending),
                        JoinLimited(pending.OrderBy(p => fileCodes[p.DossierId]).Select(p => String.Format(PublishConst.DOSSIER_REQUEST_FORMAT, fileCodes[p.DossierId], p.Code)).ToList())));
                }
                EnsureNoDossier(dossiers.Where(d => d.Mode == PublishConst.MODE_SECRET && level != PublishConst.LEVEL_HIDDEN), ErrorCodes.UsageErrorPublishSecret);
                EnsureNoDossier(dossiers.Where(d => d.Mode == PublishConst.MODE_CONDITIONAL && level == PublishConst.LEVEL_FULL_TEXT), ErrorCodes.UsageErrorPublishConditionalFullText);
                EnsureNoDossier(dossiers.Where(d => d.PublishLevel == level && d.PublishNationalityScope == nationalityScope && d.PublishOrganizationScope == organizationScope),
                    ErrorCodes.UsageErrorPublishNoChange);

                var now = GetVietnamTime();
                // Đề xuất không xoá nhưng vẫn đếm cả dòng xoá mềm để số không lặp lại
                var number = _khoDbContext.PublishRequests.IgnoreQueryFilters().Count(r => r.Code.StartsWith(String.Format(PublishConst.CODE_PREFIX_FORMAT, now.Year))) + 1;
                request = new PublishRequest
                {
                    Code = String.Format(CultureInfo.InvariantCulture, PublishConst.CODE_FORMAT, now.Year, number),
                    Reason = reason,
                    Status = PublishConst.STATUS_PENDING,
                    ProposedBy = currentUserId,
                    ProposedDate = now,
                    CreatedBy = currentUserId,
                    CreatedDate = now,
                };
                _khoDbContext.PublishRequests.Add(request);
                _khoDbContext.SaveChanges();
                rows = dossiers.OrderBy(d => d.FileCode).Select(d => new PublishRequestDossier
                {
                    RequestId = request.Id,
                    DossierId = d.Id,
                    OldLevel = d.PublishLevel,
                    NewLevel = level,
                    OldNationalityScope = d.PublishNationalityScope,
                    NewNationalityScope = nationalityScope,
                    OldOrganizationScope = d.PublishOrganizationScope,
                    NewOrganizationScope = organizationScope,
                }).ToList();
                _khoDbContext.PublishRequestDossiers.AddRange(rows);
                AddAuditLog(AuditLogConstants.ACTION_PUBLISH_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                    String.Format(PublishConst.AUDIT_CREATE_FORMAT, request.Code, rows.Count), null,
                    new { request.Code, Level = level, NationalityScope = nationalityScope, OrganizationScope = organizationScope, Reason = reason, DossierIds = dossierIds });
                // Luật Lưu trữ 2024 Đ43: người có thẩm quyền quyết định công bố; hạ mức (vd. công bố nhầm) không phải chờ người khác duyệt
                if (canApprove && rows.All(IsLowering))
                {
                    autoApproved = true;
                    result = ApplyRequest(request, rows, currentUserId, null, now);
                }
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            if (!autoApproved)
            {
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_PUBLISH_REQUEST_CREATED,
                    RefType = PublishConst.REF_TYPE_REQUEST,
                    RefId = request.Id.ToString(CultureInfo.InvariantCulture),
                    UserIds = FindApproverUserIds(),
                    IncludeAdmins = true,
                    ActorUserId = currentUserId,
                    ExcludeActor = true,
                    Body = String.Format(PublishConst.NOTIFY_CREATED_BODY_FORMAT, request.Code, rows.Count, reason),
                });
            }
            return new CreatePublishRequestResultDto
            {
                Id = request.Id,
                Code = request.Code,
                AutoApproved = autoApproved,
                AppliedCount = result.AppliedCount,
                SkippedCount = result.SkippedCount,
            };
        }

        // Duyệt đề xuất Chờ duyệt: áp mức + khoanh vùng cho từng hồ sơ, hồ sơ không còn hợp lệ thì bỏ qua và ghi lý do; người đề xuất không tự duyệt
        public async Task<ApprovePublishRequestResultDto> ApproveRequest(int id, DecidePublishRequestDto dto)
        {
            _logger.LogInformation($"{nameof(ApproveRequest)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var note = NormalizeNote(dto.Note);
            PublishRequest request;
            ApprovePublishRequestResultDto result;
            // Khoá dòng đề xuất để hai người duyệt cùng lúc không áp hai lần; mức của mọi hồ sơ và trạng thái đề xuất cùng lưu
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                request = LockPendingRequest(id);
                if (request.ProposedBy == currentUserId)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorPublishSelfApprove);
                }
                var rows = _khoDbContext.PublishRequestDossiers.Where(x => x.RequestId == id).ToList();
                result = ApplyRequest(request, rows, currentUserId, note, GetVietnamTime());
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_PUBLISH_REQUEST_DECIDED,
                RefType = PublishConst.REF_TYPE_REQUEST,
                RefId = request.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = [request.ProposedBy],
                ActorUserId = currentUserId,
                ExcludeActor = true,
                Body = String.Format(PublishConst.NOTIFY_APPROVED_BODY_FORMAT, request.Code, result.AppliedCount, result.SkippedCount),
            });
            return result;
        }

        // Từ chối đề xuất Chờ duyệt, ý kiến bắt buộc; mức hồ sơ giữ nguyên
        public async Task RejectRequest(int id, DecidePublishRequestDto dto)
        {
            _logger.LogInformation($"{nameof(RejectRequest)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var note = NormalizeNote(dto.Note)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorPublishReasonRequired);
            PublishRequest request;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                request = LockPendingRequest(id);
                var now = GetVietnamTime();
                request.Status = PublishConst.STATUS_REJECTED;
                request.DecidedBy = currentUserId;
                request.DecidedDate = now;
                request.DecisionNote = note;
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = now;
                AddAuditLog(AuditLogConstants.ACTION_PUBLISH_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(PublishConst.AUDIT_REJECT_FORMAT, request.Code), new { Status = PublishConst.STATUS_PENDING },
                    new { request.Status, DecisionNote = note });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_PUBLISH_REQUEST_DECIDED,
                RefType = PublishConst.REF_TYPE_REQUEST,
                RefId = request.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = [request.ProposedBy],
                ActorUserId = currentUserId,
                ExcludeActor = true,
                Body = String.Format(PublishConst.NOTIFY_REJECTED_BODY_FORMAT, request.Code, note),
            });
        }

        private PublishRequest LockPendingRequest(int id)
        {
            var request = _khoDbContext.PublishRequests
                .FromSqlInterpolated($"SELECT * FROM [sudung].[PublishRequest] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorPublishRequestNotFound);
            if (request.Status != PublishConst.STATUS_PENDING)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorPublishRequestDecided);
            }
            return request;
        }

        // Áp đề xuất trong transaction của người gọi. Hồ sơ có thể đổi trạng thái / chế độ sau lúc đề xuất nên kiểm lại từng hồ sơ.
        // Mức công bố không nằm trong đặc tả / AIP: không bật AipOutdated, không ghi PREMIS, không đổi ModifiedDate (mốc phiên bản AIP)
        private ApprovePublishRequestResultDto ApplyRequest(PublishRequest request, List<PublishRequestDossier> rows, string userId, string? note, DateTime now)
        {
            var dossierIds = rows.Select(r => r.DossierId).ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id)).ToDictionary(d => d.Id);
            var result = new ApprovePublishRequestResultDto();
            foreach (var row in rows)
            {
                var dossier = dossiers.GetValueOrDefault(row.DossierId);
                row.SkipReason = dossier == null || dossier.Status != ArchiveConst.STATUS_ACTIVE ? PublishConst.SKIP_NOT_ACTIVE
                    : dossier.Mode == PublishConst.MODE_SECRET && row.NewLevel != PublishConst.LEVEL_HIDDEN ? PublishConst.SKIP_SECRET
                    : dossier.Mode == PublishConst.MODE_CONDITIONAL && row.NewLevel == PublishConst.LEVEL_FULL_TEXT ? PublishConst.SKIP_CONDITIONAL
                    : null;
                if (dossier == null || row.SkipReason != null)
                {
                    result.SkippedCount++;
                    continue;
                }
                var oldData = new { dossier.PublishLevel, dossier.PublishNationalityScope, dossier.PublishOrganizationScope };
                var oldLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(dossier.PublishLevel, String.Empty);
                dossier.PublishLevel = row.NewLevel;
                dossier.PublishNationalityScope = row.NewNationalityScope;
                dossier.PublishOrganizationScope = row.NewOrganizationScope;
                row.Applied = true;
                result.AppliedCount++;
                AddAuditLog(AuditLogConstants.ACTION_PUBLISH_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(PublishConst.AUDIT_PUBLISH_FORMAT, dossier.FileCode, oldLevelName, PublishConst.LEVEL_NAMES.GetValueOrDefault(row.NewLevel, String.Empty), request.Code),
                    oldData, new { dossier.PublishLevel, dossier.PublishNationalityScope, dossier.PublishOrganizationScope, RequestId = request.Id });
            }
            request.Status = PublishConst.STATUS_APPROVED;
            request.DecidedBy = userId;
            request.DecidedDate = now;
            request.DecisionNote = note;
            request.ModifiedBy = userId;
            request.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_PUBLISH_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(PublishConst.AUDIT_APPROVE_FORMAT, request.Code, result.AppliedCount, result.SkippedCount),
                new { Status = PublishConst.STATUS_PENDING }, new { request.Status, DecisionNote = note });
            return result;
        }

        // Hạ mức: mức mới không cao hơn và khoanh vùng không rộng hơn (về Ẩn thì luôn là hạ)
        private static bool IsLowering(PublishRequestDossier row)
        {
            return row.NewLevel <= row.OldLevel
                && (row.NewLevel == PublishConst.LEVEL_HIDDEN
                    || (IsNotWider(row.OldNationalityScope, row.NewNationalityScope) && IsNotWider(row.OldOrganizationScope, row.NewOrganizationScope)));
        }

        // Khoanh vùng null = cả hai nên mọi giá trị đều không rộng hơn; đang khoanh một giá trị thì phải giữ đúng giá trị đó
        private static bool IsNotWider(int? oldScope, int? newScope)
        {
            return oldScope == null || oldScope == newScope;
        }

        private static bool IsValidScope(IReadOnlyDictionary<int, string> names, int? scope)
        {
            return scope == null || names.ContainsKey(scope.Value);
        }

        private static string FindScopeName(IReadOnlyDictionary<int, string> names, int? scope)
        {
            return scope == null ? ReaderConst.SCOPE_ALL_NAME : names.GetValueOrDefault(scope.Value, String.Empty);
        }

        private static string? NormalizeNote(string? note)
        {
            var value = note?.Trim();
            if (value != null && value.Length > PublishConst.DECISION_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(PublishConst.TEXT_TOO_LONG_FORMAT, PublishConst.DECISION_NOTE_MAX_LENGTH));
            }
            return String.IsNullOrEmpty(value) ? null : value;
        }

        // Báo lỗi kèm mã các hồ sơ vướng để viên chức bỏ chọn đúng hồ sơ
        private static void EnsureNoDossier(IEnumerable<ArchiveDossier> invalid, int errorCode)
        {
            var fileCodes = invalid.Select(d => d.FileCode).OrderBy(c => c).ToList();
            if (fileCodes.Count > 0)
            {
                throw new UserFriendlyException(errorCode, String.Format(PublishConst.DOSSIER_LIST_FORMAT, ErrorMessages.GetMessage(errorCode), JoinLimited(fileCodes)));
            }
        }

        private static string JoinLimited(List<string> items)
        {
            var shown = String.Join(PublishConst.LIST_SEPARATOR, items.Take(PublishConst.MESSAGE_FILE_CODE_LIMIT));
            return items.Count > PublishConst.MESSAGE_FILE_CODE_LIMIT
                ? String.Format(PublishConst.MESSAGE_MORE_FORMAT, shown, items.Count - PublishConst.MESSAGE_FILE_CODE_LIMIT)
                : shown;
        }

        // Người có quyền duyệt công bố (kể cả được cấp qua key cha), không gồm SuperAdmin (gửi bằng IncludeAdmins)
        private List<string> FindApproverUserIds()
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in _khoDbContext.Roles
                          join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(PermissionConstants.FUNCTION_PUBLISH_APPROVE))
                .Select(g => g.Key)
                .ToList();
            return _khoDbContext.UserRoles.Where(ur => roleIds.Contains(ur.RoleId)).Select(ur => ur.UserId).Distinct().ToList();
        }
    }
}
