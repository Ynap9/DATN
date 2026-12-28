using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.Constants.Packaging;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class ArchiveDossierService : BaseService, IArchiveDossierService
    {
        private readonly IPreservationEventService _preservationEventService;
        private readonly IArchiveAipService _archiveAipService;
        private readonly INotificationService _notificationService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IFondsService _fondsService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IDocumentFileLinkService _documentFileLinkService;
        private readonly IPermissionService _permissionService;
        private readonly IAccessLogService _accessLogService;
        private readonly IDisposalListService _disposalListService;
        private readonly ISearchIndexService _searchIndexService;

        public ArchiveDossierService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveDossierService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPreservationEventService preservationEventService, IArchiveAipService archiveAipService, INotificationService notificationService,
            IFileStorageExternal fileStorageExternal, IFondsService fondsService, IPackageConfigService packageConfigService,
            IDocumentFileLinkService documentFileLinkService, IPermissionService permissionService, IAccessLogService accessLogService,
            IDisposalListService disposalListService, ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _preservationEventService = preservationEventService;
            _archiveAipService = archiveAipService;
            _notificationService = notificationService;
            _fileStorageExternal = fileStorageExternal;
            _fondsService = fondsService;
            _packageConfigService = packageConfigService;
            _documentFileLinkService = documentFileLinkService;
            _accessLogService = accessLogService;
            _disposalListService = disposalListService;
            _searchIndexService = searchIndexService;
        }

        // Hai mục lục cạnh nhau của hồ sơ chờ xử lý trùng và hồ sơ đang lưu cùng mã, đánh dấu văn bản khác nhau theo số thứ tự
        public FindArchiveDuplicateDto FindDuplicate(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindDuplicate)} dossierId={dossierId}");
            var newDossier = _khoDbContext.ArchiveDossiers.FirstOrDefault(d => d.Id == dossierId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            if (newDossier.DuplicateOfId == null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorNotPendingDuplicate);
            }
            // Hồ sơ cũ lấy theo mã đang lưu lúc xem; không còn thì lấy hồ sơ ghi lúc nạp
            var oldDossierId = _khoDbContext.ArchiveDossiers
                .Where(d => d.FileCode == newDossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE && d.Id != newDossier.Id)
                .Select(d => (int?)d.Id)
                .FirstOrDefault() ?? newDossier.DuplicateOfId;
            var result = new FindArchiveDuplicateDto
            {
                New = BuildDuplicateSide(newDossier.Id),
                Old = oldDossierId != null ? BuildDuplicateSide(oldDossierId.Value) : null,
                RecordStatus = newDossier.RecordStatus ?? ArchiveConst.RECORD_STATUS_NEW,
                Undecided = IsUndecidedDuplicate(newDossier),
            };
            if (result.Old != null)
            {
                // Kho ký lại / gia hạn dấu thời gian làm mã băm bản hiện hành đổi, nên gói nộp lại y hệt phải so được với phiên bản trước
                var documentIds = result.New.Documents.Concat(result.Old.Documents).Select(d => d.Id).ToList();
                var previousShas = _khoDbContext.ArchiveDocumentVersions.Where(v => documentIds.Contains(v.DocumentId))
                    .Select(v => new { v.DocumentId, v.Sha256 }).AsEnumerable().ToLookup(v => v.DocumentId, v => v.Sha256);
                MarkDifferences(result.New, result.Old, previousShas);
                MarkDifferences(result.Old, result.New, previousShas);
                var matchedCount = result.New.Documents.Count(d => d.IsSameFile);
                result.CompareResult = matchedCount == 0 ? ArchiveConst.COMPARE_RESULT_DIFFERENT
                    : matchedCount == result.New.Documents.Count && matchedCount == result.Old.Documents.Count ? ArchiveConst.COMPARE_RESULT_IDENTICAL
                    : ArchiveConst.COMPARE_RESULT_PARTIAL;
                result.CompareResultName = ArchiveConst.COMPARE_RESULT_NAMES[result.CompareResult.Value];
                // Gợi ý chỉ khi hồ sơ cũ còn Đang lưu: nộp lại y hệt thì không nhận; gói khai thay thế / bổ sung thì thay thế; còn lại thêm phụ tố
                if (IsUndecidedDuplicate(newDossier) && result.Old.Status == ArchiveConst.STATUS_ACTIVE)
                {
                    result.SuggestedDecision = result.CompareResult == ArchiveConst.COMPARE_RESULT_IDENTICAL ? ArchiveConst.DUPLICATE_DECISION_REJECT
                        : result.RecordStatus is ArchiveConst.RECORD_STATUS_REPLACEMENT or ArchiveConst.RECORD_STATUS_SUPPLEMENT ? ArchiveConst.DUPLICATE_DECISION_REPLACE
                        : ArchiveConst.DUPLICATE_DECISION_SUFFIX;
                }
            }
            if (IsUndecidedDuplicate(newDossier))
            {
                result.SuffixFileCode = FindSuffixFileCode(newDossier.FileCode);
            }
            return result;
        }

        private static bool IsUndecidedDuplicate(ArchiveDossier dossier)
        {
            return dossier.Status == ArchiveConst.STATUS_PENDING_DUPLICATE
                || (dossier.Status == ArchiveConst.STATUS_PENDING_APPROVAL && dossier.DuplicateDecision == null);
        }

        // Mã thêm phụ tố <mã>.<n>, n nhỏ nhất từ 1 chưa có hồ sơ nào mang mã đó (mọi trạng thái, kể cả đã xoá); không kiểm độ dài
        public string FindSuffixFileCode(string fileCode)
        {
            var prefix = fileCode + ".";
            // Mã đã xoá mềm vẫn giữ chỗ để mã cũ không bị dùng lại cho hồ sơ khác
            var usedCodes = _khoDbContext.ArchiveDossiers.IgnoreQueryFilters()
                .Where(d => d.FileCode.StartsWith(prefix))
                .Select(d => d.FileCode)
                .AsEnumerable()
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var n = 1;
            while (usedCodes.Contains(String.Format(ArchiveConst.SUFFIX_FILE_CODE_FORMAT, fileCode, n)))
            {
                n++;
            }
            return String.Format(ArchiveConst.SUFFIX_FILE_CODE_FORMAT, fileCode, n);
        }

        // Quyết hồ sơ chờ xử lý trùng: Không tiếp nhận (xoá PDF đã tách), Tiếp nhận thay thế (hồ sơ cũ sang Xem xét hủy) hoặc Tiếp nhận thêm phụ tố (hồ sơ mới đổi mã, hồ sơ cũ giữ nguyên)
        public async Task Decide(int dossierId, DecideArchiveDuplicateDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Decide)} dossierId={dossierId}, decision={dto.Decision}, userId={currentUserId}");
            if (!ArchiveConst.DUPLICATE_DECISION_NAMES.ContainsKey(dto.Decision))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDuplicateDecisionInvalid);
            }
            var accepted = dto.Decision != ArchiveConst.DUPLICATE_DECISION_REJECT;
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorReasonRequired);
            }
            if (reason.Length > ArchiveConst.DECISION_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, ArchiveConst.DECISION_NOTE_MAX_LENGTH));
            }
            // Lần nạp đang chạy có thể đang ghi hồ sơ cùng mã: quyết lúc này dễ ra hai hồ sơ Đang lưu cùng mã
            var runningImportId = _khoDbContext.BackgroundTasks.Where(t => t.ExclusiveKey == ArchiveConst.IMPORT_EXCLUSIVE_KEY).Select(t => (int?)t.Id).FirstOrDefault();
            if (runningImportId != null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning, String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningImportId));
            }

            ArchiveDossier newDossier;
            ArchiveDossier? oldDossier = null;
            // Khoá dòng hồ sơ mới để hai người bấm cùng lúc không quyết hai lần
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                newDossier = _khoDbContext.ArchiveDossiers
                    .FromSqlInterpolated($"SELECT * FROM [baoquan].[ArchiveDossier] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {dossierId}")
                    .FirstOrDefault()
                    ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
                if (newDossier.Status != ArchiveConst.STATUS_PENDING_DUPLICATE)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorNotPendingDuplicate);
                }
                var now = GetVietnamTime();
                newDossier.DecisionNote = reason;
                newDossier.DecidedBy = currentUserId;
                newDossier.DecidedDate = now;
                newDossier.ModifiedBy = currentUserId;
                newDossier.ModifiedDate = now;
                if (dto.Decision == ArchiveConst.DUPLICATE_DECISION_SUFFIX)
                {
                    // Hồ sơ mới giữ nhóm Chưa phân loại. Đổi mã trước khi sang Đang lưu trong cùng lần lưu: index một mã một hồ sơ Đang lưu chỉ thấy mã mới
                    ApplySuffixFileCode(newDossier, reason, currentUserId, now);
                    newDossier.Status = ArchiveConst.STATUS_ACTIVE;
                    newDossier.AipOutdated = true;
                }
                else if (dto.Decision == ArchiveConst.DUPLICATE_DECISION_REPLACE)
                {
                    _preservationEventService.Add(newDossier.Id, PreservationEventConst.OBJECT_DOSSIER, newDossier.Id, PreservationEventConst.TYPE_ACCESSION,
                        String.Format(ArchiveConst.EVENT_DECISION_FORMAT, reason), PreservationEventConst.OUTCOME_SUCCESS, currentUserId);
                    oldDossier = ReplaceOldDossier(newDossier, reason, currentUserId, now);
                    newDossier.Status = ArchiveConst.STATUS_ACTIVE;
                    newDossier.AipOutdated = true;
                }
                else
                {
                    newDossier.Status = ArchiveConst.STATUS_REJECTED;
                    _preservationEventService.Add(newDossier.Id, PreservationEventConst.OBJECT_DOSSIER, newDossier.Id, PreservationEventConst.TYPE_DEACCESSION,
                        String.Format(ArchiveConst.EVENT_DECISION_FORMAT, reason), PreservationEventConst.OUTCOME_SUCCESS, currentUserId);
                }
                // Số liệu lần nộp: hồ sơ hết chờ trùng; tiếp nhận thì tính vào số hồ sơ / văn bản đã vào kho
                var accession = _khoDbContext.Accessions.First(a => a.Id == newDossier.AccessionId);
                accession.PendingDuplicateCount = Math.Max(0, accession.PendingDuplicateCount - 1);
                if (accepted)
                {
                    _searchIndexService.Enqueue(newDossier.Id);
                    accession.DossierCount++;
                    accession.DocumentCount += _khoDbContext.ArchiveDocuments.Count(d => d.DossierId == newDossier.Id);
                }
                accession.ModifiedBy = currentUserId;
                accession.ModifiedDate = now;
                AddAuditLog(AuditLogConstants.ACTION_ARCHIVE_DUPLICATE_DECIDE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(ArchiveConst.AUDIT_DECIDE_FORMAT, newDossier.FileCode, ArchiveConst.DUPLICATE_DECISION_NAMES[dto.Decision]),
                    null, new { newDossier.Id, newDossier.FileCode, newDossier.Status, dto.Decision, OldDossierId = oldDossier?.Id, Reason = reason });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            // Ngoài transaction: tác vụ nền, MinIO và thông báo không được làm hỏng quyết định đã lưu
            if (accepted)
            {
                try
                {
                    _archiveAipService.EnqueueBuild(newDossier.Id, Guid.NewGuid());
                }
                catch (Exception ex)
                {
                    // Hồ sơ còn AipOutdated nên viên chức bấm Cập nhật AIP sau được
                    _logger.LogError(ex, $"{nameof(Decide)} enqueue AIP dossierId={newDossier.Id}");
                }
                if (oldDossier != null)
                {
                    await NotifyDisposalReviewAsync(oldDossier, currentUserId);
                }
            }
            else
            {
                try
                {
                    await _fileStorageExternal.DeleteByPrefixAsync(String.Format(ArchiveConst.ACCESSION_DOSSIER_FILES_PREFIX_FORMAT, newDossier.AccessionId, newDossier.FileCode));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(Decide)} delete files dossierId={newDossier.Id}");
                }
            }
        }

        // Tiếp nhận thay thế: hồ sơ Đang lưu cùng mã sang Xem xét hủy (TT05 Đ48.2), hồ sơ mới lấy nhóm phân loại của hồ sơ cũ. Lưu hồ sơ cũ
        // ra khỏi Đang lưu ngay (người gọi phải đang mở transaction), người gọi chốt trạng thái hồ sơ mới. Không còn hồ sơ cũ thì trả null
        public ArchiveDossier? ReplaceOldDossier(ArchiveDossier newDossier, string reason, string userId, DateTime now)
        {
            // Hồ sơ cũ lấy lại theo mã lúc quyết (không tin DuplicateOfId: hai hồ sơ có thể cùng chờ trùng một hồ sơ cũ)
            var oldDossier = _khoDbContext.ArchiveDossiers
                .FirstOrDefault(d => d.FileCode == newDossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE && d.Id != newDossier.Id);
            if (oldDossier == null)
            {
                return null;
            }
            // Hồ sơ thay thế nằm đúng nhóm phân loại của hồ sơ cũ; khác phông thì nhóm cũ không dùng được, giữ Chưa phân loại
            if (oldDossier.FondsId == newDossier.FondsId)
            {
                newDossier.GroupId = oldDossier.GroupId;
            }
            // TT05 Đ48.2: hồ sơ trùng lặp chuyển Xem xét hủy, vẫn xem được, không sửa được; chuyên đề giữ tham chiếu.
            // Hồ sơ cũ đang là hồ sơ gốc của tệp thì gỡ các liên kết đó, lưu cùng lần quyết này; viên chức chọn lại hồ sơ gốc
            oldDossier.Status = ArchiveConst.STATUS_DISPOSAL_REVIEW;
            oldDossier.ModifiedBy = userId;
            oldDossier.ModifiedDate = now;
            _documentFileLinkService.RemoveByOriginalDossier(oldDossier.Id);
            _preservationEventService.Add(oldDossier.Id, PreservationEventConst.OBJECT_DOSSIER, oldDossier.Id, PreservationEventConst.TYPE_APPRAISAL,
                String.Format(ArchiveConst.EVENT_DISPOSAL_FORMAT, newDossier.FileCode, reason), PreservationEventConst.OUTCOME_SUCCESS, userId);
            _disposalListService.AddForDuplicate(oldDossier.Id, newDossier.Id);
            _searchIndexService.Enqueue(oldDossier.Id);
            // Lưu hồ sơ cũ ra khỏi Đang lưu trước: index một mã một hồ sơ Đang lưu kiểm theo từng câu lệnh
            _khoDbContext.SaveChanges();
            return oldDossier;
        }

        // Báo người xử lý trùng + Admin: hồ sơ cũ vừa sang Xem xét hủy vì bị thay thế
        public async Task NotifyDisposalReviewAsync(ArchiveDossier oldDossier, string actorUserId)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_ARCHIVE_DISPOSAL_REVIEW,
                RefType = ArchiveConst.REF_TYPE_DOSSIER,
                RefId = oldDossier.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = FindDuplicateHandlerUserIds(),
                IncludeAdmins = true,
                ActorUserId = actorUserId,
                SubjectName = oldDossier.FileCode,
            });
        }

        // Thêm phụ tố (CV 903/VTLTNN-QLII mục 3d): hồ sơ mới mang mã <mã>.<n>, mã văn bản đổi theo; hồ sơ cũ giữ nguyên. Chỉ đổi mã và ghi
        // sự kiện PREMIS, người gọi lưu và chốt trạng thái trong transaction của mình
        public void ApplySuffixFileCode(ArchiveDossier dossier, string reason, string userId, DateTime now)
        {
            var oldFileCode = dossier.FileCode;
            var suffixFileCode = FindSuffixFileCode(oldFileCode);
            if (suffixFileCode.Length > ArchiveConst.FILE_CODE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorSuffixFileCodeTooLong);
            }
            // Mã văn bản TT05 = mã hồ sơ + số thứ tự nên đổi theo mã mới; giá trị trường docId đổi cùng để màn văn bản và AIP khớp nhau.
            // Không ghi Lịch sử sửa: mã không phải trường sửa được, khôi phục một dòng có mã sẽ đưa mã về trùng
            var documents = _khoDbContext.ArchiveDocuments.Where(d => d.DossierId == dossier.Id).ToList();
            var newDocIds = documents.ToDictionary(d => d.Id, d => String.Format(ArchiveConst.SUFFIX_FILE_CODE_FORMAT, suffixFileCode, d.DocId[(d.DocId.LastIndexOf('.') + 1)..]));
            if (newDocIds.Values.Any(docId => docId.Length > ArchiveConst.DOC_ID_MAX_LENGTH))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorSuffixDocIdTooLong);
            }
            var documentIds = newDocIds.Keys.ToList();
            var docIdValues = (from v in _khoDbContext.ArchiveDocumentDatas
                               join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                               where documentIds.Contains(v.DocumentId) && f.Code == ArchiveConst.ELEMENT_DOC_ID
                               select v).ToList();
            foreach (var document in documents)
            {
                document.DocId = newDocIds[document.Id];
                document.ModifiedBy = userId;
                document.ModifiedDate = now;
            }
            foreach (var value in docIdValues)
            {
                value.Value = newDocIds[value.DocumentId];
                value.ShortValue = value.Value;
            }
            dossier.FileCode = suffixFileCode;
            _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_ACCESSION,
                String.Format(ArchiveConst.EVENT_SUFFIX_FORMAT, oldFileCode, suffixFileCode, documents.Count, reason), PreservationEventConst.OUTCOME_SUCCESS, userId);
        }

        // Người có quyền quyết hồ sơ trùng (kể cả được cấp qua key cha), không gồm SuperAdmin (gửi bằng IncludeAdmins)
        public List<string> FindDuplicateHandlerUserIds()
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in _khoDbContext.Roles
                          join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(PermissionConstants.FUNCTION_ARCHIVE_DUPLICATE))
                .Select(g => g.Key)
                .ToList();
            return _khoDbContext.UserRoles.Where(ur => roleIds.Contains(ur.RoleId)).Select(ur => ur.UserId).Distinct().ToList();
        }

        // Cây kho: phông (số hồ sơ Đang lưu) → nhóm (số hồ sơ Đang lưu cộng dồn nhóm con), kèm số hồ sơ Chờ xử lý trùng toàn kho
        public ViewArchiveTreeDto FindTree()
        {
            _logger.LogInformation($"{nameof(FindTree)}");
            var fondsList = _khoDbContext.Fonds.OrderBy(f => f.Code).Select(f => new { f.Id, f.Code, f.Name, f.Status }).ToList();
            var countsByGroup = _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE)
                .GroupBy(d => d.GroupId).Select(g => new { GroupId = g.Key, Count = g.Count() })
                .ToDictionary(g => g.GroupId, g => g.Count);
            var result = new ViewArchiveTreeDto
            {
                PendingDuplicateCount = _permissionService.CanViewInternalArchive(getCurrentUserId())
                    ? _khoDbContext.ArchiveDossiers.Count(d => d.Status == ArchiveConst.STATUS_PENDING_DUPLICATE)
                    : 0,
            };
            foreach (var fonds in fondsList)
            {
                // Dùng cây nhóm của phông để giữ đúng số thứ tự nhóm như màn Phông; số hồ sơ tính lại theo cộng dồn
                var groups = _fondsService.FindGroupTree(fonds.Id).Select(g => new ViewArchiveTreeGroupDto
                {
                    Id = g.Id,
                    ParentId = g.ParentId,
                    Level = g.Level,
                    Number = g.Number,
                    Name = g.Name,
                    IsSystem = g.IsSystem,
                    HasChildren = g.HasChildren,
                    DossierCount = countsByGroup.GetValueOrDefault(g.Id),
                }).ToList();
                var byId = groups.ToDictionary(g => g.Id);
                // Danh sách theo thứ tự cha trước con: đi ngược để cộng con vào cha
                for (var i = groups.Count - 1; i >= 0; i--)
                {
                    if (groups[i].ParentId is int parentId && byId.TryGetValue(parentId, out var parent))
                    {
                        parent.DossierCount += groups[i].DossierCount;
                    }
                }
                result.Fonds.Add(new ViewArchiveTreeFondsDto
                {
                    Id = fonds.Id,
                    Code = fonds.Code,
                    Name = fonds.Name,
                    Status = fonds.Status,
                    DossierCount = groups.Where(g => g.ParentId == null).Sum(g => g.DossierCount),
                    Groups = groups,
                });
            }
            return result;
        }

        public PagingResult<GetListArchiveDossierDto> FindPaging(FindPagingArchiveDossierDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var status = dto.Status ?? ArchiveConst.STATUS_ACTIVE;
            if (status != ArchiveConst.STATUS_ACTIVE && !_permissionService.CanViewInternalArchive(getCurrentUserId()))
            {
                return new PagingResult<GetListArchiveDossierDto>();
            }
            var groupIds = dto.GroupId != null ? _fondsService.FindGroupWithDescendantIds(dto.GroupId.Value) : null;
            var query = from d in _khoDbContext.ArchiveDossiers
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        where d.Status == status
                            && (dto.FondsId == null || d.FondsId == dto.FondsId)
                            && (groupIds == null || groupIds.Contains(d.GroupId))
                            && (string.IsNullOrEmpty(dto.Keyword) || d.FileCode.Contains(dto.Keyword) || d.Title.Contains(dto.Keyword)
                                || (d.Keyword != null && d.Keyword.Contains(dto.Keyword)))
                            && (string.IsNullOrEmpty(dto.Mode) || d.Mode == dto.Mode)
                            && (string.IsNullOrEmpty(dto.Maintenance) || d.Maintenance == dto.Maintenance)
                            && (dto.PublishLevel == null || d.PublishLevel == dto.PublishLevel)
                        orderby d.FileCode, d.Id
                        select new GetListArchiveDossierDto
                        {
                            Id = d.Id,
                            FileCode = d.FileCode,
                            Title = d.Title,
                            FondsId = d.FondsId,
                            FondsCode = f.Code,
                            GroupId = d.GroupId,
                            FromYear = d.StartDate != null ? d.StartDate.Value.Year : null,
                            ToYear = d.EndDate != null ? d.EndDate.Value.Year : null,
                            // Câu truy vấn đã tắt lọc xoá mềm vì phông: văn bản đã huỷ phải tự loại
                            DocumentCount = _khoDbContext.ArchiveDocuments.Count(x => x.DossierId == d.Id && !x.Deleted),
                            NumberOfPage = d.NumberOfPage,
                            Maintenance = d.Maintenance,
                            ExpiryYear = d.ExpiryYear,
                            Mode = d.Mode,
                            Status = d.Status,
                            AipOutdated = d.AipOutdated,
                            PublishLevel = d.PublishLevel,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            var codeGroups = FindDossierSchemaFields(ArchiveConst.KIND_DOSSIER).Where(f => f.CodeGroup != null).ToDictionary(f => f.ElementName, f => f.CodeGroup!);
            var codeNames = _packageConfigService.FindCodeNames(codeGroups.Values.ToList());
            foreach (var item in items)
            {
                item.MaintenanceName = _packageConfigService.FindCodeName(codeNames, codeGroups.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE), item.Maintenance);
                item.ModeName = _packageConfigService.FindCodeName(codeNames, codeGroups.GetValueOrDefault(ArchiveConst.ELEMENT_MODE), item.Mode);
                item.StatusName = ArchiveConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
                item.PublishLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(item.PublishLevel, String.Empty);
            }
            return new PagingResult<GetListArchiveDossierDto> { Items = items, TotalItems = total };
        }

        // Chi tiết hồ sơ: đường dẫn phông › nhóm, trạng thái, AIP, 18 trường kèm tên mã và danh sách mã cho hộp sửa, số văn bản, lần sửa cuối
        public FindArchiveDossierByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            _permissionService.EnsureDossierVisible(getCurrentUserId(), id);
            var item = (from d in _khoDbContext.ArchiveDossiers
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        join a in _khoDbContext.Accessions.IgnoreQueryFilters() on d.AccessionId equals a.Id
                        join g in _khoDbContext.Agencies.IgnoreQueryFilters() on d.AgencyId equals g.Id
                        where d.Id == id
                        select new { Dossier = d, FondsCode = f.Code, FondsName = f.Name, a.AccessionNo, AgencyName = g.Name })
                       .FirstOrDefault()
                       ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            var dossier = item.Dossier;
            var schemaFields = FindDossierSchemaFields(dossier.Kind);
            var codeNames = _packageConfigService.FindCodeNames(schemaFields.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList());
            var codesByGroup = codeNames.GroupBy(c => c.Key.Group)
                .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Key.Code).Select(c => new ArchiveFilterCodeDto { Code = c.Key.Code, Name = c.Value }).ToList());
            // Số lần sửa đếm sửa + khôi phục; nhãn tab Lịch sử sửa đếm mọi dòng của hồ sơ (cả chuyển nhóm, giữ lại)
            var editLogs = _khoDbContext.ArchiveEditLogs
                .Where(l => l.TargetType == ArchiveEditLogConst.TARGET_DOSSIER && l.TargetId == dossier.Id)
                .Select(l => new { l.Kind, l.CreatedDate, l.CreatedBy })
                .ToList();
            var lastEdit = editLogs.Where(l => !ArchiveEditLogConst.NON_EDIT_KINDS.Contains(l.Kind)).OrderByDescending(l => l.CreatedDate).FirstOrDefault();
            var lastEditByName = lastEdit?.CreatedBy != null
                ? _khoDbContext.Users.Where(u => u.Id == lastEdit.CreatedBy).Select(u => u.FullName).FirstOrDefault()
                : null;
            var values = _packageConfigService.BuildDossierElementValues(dossier);
            values[ArchiveConst.ELEMENT_FILE_CODE] = dossier.FileCode;
            var codeGroups = schemaFields.Where(f => f.CodeGroup != null).ToDictionary(f => f.ElementName, f => f.CodeGroup!);
            return new FindArchiveDossierByIdDto
            {
                Id = dossier.Id,
                FondsId = dossier.FondsId,
                FondsCode = item.FondsCode,
                FondsName = item.FondsName,
                GroupId = dossier.GroupId,
                GroupPath = _fondsService.FindGroupPath(dossier.FondsId, dossier.GroupId),
                FileCode = dossier.FileCode,
                Kind = dossier.Kind,
                KindName = ArchiveConst.KIND_NAMES.GetValueOrDefault(dossier.Kind, String.Empty),
                Title = dossier.Title,
                Mode = dossier.Mode,
                ModeName = _packageConfigService.FindCodeName(codeNames, codeGroups.GetValueOrDefault(ArchiveConst.ELEMENT_MODE), dossier.Mode),
                Maintenance = dossier.Maintenance,
                MaintenanceName = _packageConfigService.FindCodeName(codeNames, codeGroups.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE), dossier.Maintenance),
                ExpiryYear = dossier.ExpiryYear,
                Status = dossier.Status,
                StatusName = ArchiveConst.STATUS_NAMES.GetValueOrDefault(dossier.Status, String.Empty),
                AipOutdated = dossier.AipOutdated,
                PublishLevel = dossier.PublishLevel,
                PublishLevelName = PublishConst.LEVEL_NAMES.GetValueOrDefault(dossier.PublishLevel, String.Empty),
                SipObjid = dossier.SipObjid,
                AipBuiltDate = dossier.AipBuiltDate,
                AipSealedDate = dossier.AipSealedDate,
                DuplicateOfId = dossier.DuplicateOfId,
                DecisionNote = dossier.DecisionNote,
                AccessionId = dossier.AccessionId,
                AccessionNo = item.AccessionNo,
                AgencyName = item.AgencyName,
                DocumentCount = _khoDbContext.ArchiveDocuments.Count(x => x.DossierId == dossier.Id),
                EditCount = editLogs.Count(l => !ArchiveEditLogConst.NON_EDIT_KINDS.Contains(l.Kind)),
                EditLogCount = editLogs.Count,
                LastEditDate = lastEdit?.CreatedDate,
                LastEditByName = lastEditByName,
                Fields = schemaFields.Select(f =>
                {
                    var value = values.GetValueOrDefault(f.ElementName);
                    return new ArchiveDossierFieldDto
                    {
                        Code = f.ElementName,
                        Label = f.DisplayName,
                        DataType = f.DataType,
                        CodeGroup = f.CodeGroup,
                        AllowMultipleValues = f.AllowMultipleValues,
                        MaxLength = f.MaxLength,
                        Codes = f.CodeGroup != null ? codesByGroup.GetValueOrDefault(f.CodeGroup) ?? [] : [],
                        Value = String.IsNullOrEmpty(value) ? null : value,
                        ValueName = f.CodeGroup != null && !String.IsNullOrEmpty(value)
                            ? String.Join(", ", (f.AllowMultipleValues ? value.Split(',', StringSplitOptions.TrimEntries) : [value])
                                .Select(code => _packageConfigService.FindCodeName(codeNames, f.CodeGroup, code) ?? code))
                            : null,
                    };
                }).ToList(),
            };
        }

        // Văn bản của hồ sơ theo số thứ tự, mỗi trang 50: trích yếu, ngày, số trang đọc từ giá trị trường cùng mã
        public PagingResult<GetListArchiveDossierDocumentDto> FindDocuments(int dossierId, FindPagingArchiveDossierDocumentDto dto)
        {
            _logger.LogInformation($"{nameof(FindDocuments)} dossierId={dossierId}, dto={JsonSerializer.Serialize(dto)}");
            _permissionService.EnsureDossierVisible(getCurrentUserId(), dossierId);
            var query = _khoDbContext.ArchiveDocuments.Where(x => x.DossierId == dossierId).OrderBy(x => x.OrderNo).ThenBy(x => x.Id)
                .Select(x => new GetListArchiveDossierDocumentDto
                {
                    Id = x.Id,
                    DocId = x.DocId,
                    OrderNo = x.OrderNo,
                    FileName = x.FileName,
                    FileSize = x.FileSize,
                    Sha256 = x.Sha256,
                    Warning = x.Warning,
                });
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            var values = FindDocumentValues(items.Select(i => i.Id).ToList(),
                [ArchiveConst.ELEMENT_SUBJECT, ArchiveConst.ELEMENT_ISSUED_DATE, ArchiveConst.ELEMENT_NUMBER_OF_PAGE]);
            foreach (var item in items)
            {
                var documentValues = values.GetValueOrDefault(item.Id);
                item.Subject = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_SUBJECT);
                item.IssuedDate = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_ISSUED_DATE);
                item.NumberOfPage = documentValues?.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE);
            }
            return new PagingResult<GetListArchiveDossierDocumentDto> { Items = items, TotalItems = total };
        }

        // URL tạm 10 phút mở PDF của văn bản ngay trên trình duyệt; hồ sơ Không tiếp nhận đã xoá tệp nên không có
        public ViewArchiveFileUrlDto FindDocumentFileUrl(int documentId)
        {
            _logger.LogInformation($"{nameof(FindDocumentFileUrl)} documentId={documentId}");
            _permissionService.EnsureDocumentVisible(getCurrentUserId(), documentId);
            var document = (from x in _khoDbContext.ArchiveDocuments
                            join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                            where x.Id == documentId && d.Status != ArchiveConst.STATUS_REJECTED
                            select new { x.ObjectKey, x.FileName, x.DossierId })
                           .FirstOrDefault()
                           ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            _permissionService.EnsureDossierNotDestroyed(document.DossierId);
            _accessLogService.Add(AccessLogConst.ACTION_VIEW_DOCUMENT, document.DossierId, documentId);
            return new ViewArchiveFileUrlDto
            {
                Url = _fileStorageExternal.GetTemporaryUrl(document.ObjectKey, document.FileName,
                    TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                FileName = document.FileName,
            };
        }

        // Đường dẫn tạm để tải gói AIP hiện hành, ghi nhật ký truy cập
        public ViewArchiveFileUrlDto FindAipUrl(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindAipUrl)} dossierId={dossierId}");
            var dossier = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => new { d.FileCode, d.Kind, d.AipObjectKey }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            _permissionService.EnsureDossierNotDestroyed(dossierId);
            if (dossier.AipObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorAipNotBuilt);
            }
            var fileName = String.Format(PackageBuildConst.AIP_FILE_NAME_FORMATS[ArchiveConst.KIND_AIP_PACKAGE_TYPES[dossier.Kind]], dossier.FileCode);
            _accessLogService.Add(AccessLogConst.ACTION_VIEW_AIP, dossierId);
            return new ViewArchiveFileUrlDto
            {
                Url = _fileStorageExternal.GetTemporaryUrl(dossier.AipObjectKey, fileName, TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES)),
                FileName = fileName,
            };
        }

        private List<PackageSchemaField> FindDossierSchemaFields(int kind)
        {
            return _packageConfigService.GetVerifyConfig(ArchiveConst.KIND_SIP_PACKAGE_TYPES[kind], [PackageSchemaConst.METADATA_PACKAGE])
                .Schemas.First().Fields.OrderBy(f => f.SortOrder).ToList();
        }

        // Mục lục một bên: lần nộp, số văn bản, tổng trang, văn bản theo số thứ tự kèm trích yếu / ngày / số trang
        private ArchiveDuplicateSideDto BuildDuplicateSide(int dossierId)
        {
            var side = (from d in _khoDbContext.ArchiveDossiers
                        join a in _khoDbContext.Accessions.IgnoreQueryFilters() on d.AccessionId equals a.Id
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        where d.Id == dossierId
                        select new ArchiveDuplicateSideDto
                        {
                            DossierId = d.Id,
                            FileCode = d.FileCode,
                            Title = d.Title,
                            Status = d.Status,
                            FondsCode = f.Code,
                            PublishLevel = d.PublishLevel,
                            AccessionNo = a.AccessionNo,
                            AccessionDate = a.CreatedDate,
                        }).First();
            side.StatusName = ArchiveConst.STATUS_NAMES.GetValueOrDefault(side.Status, String.Empty);
            var documents = _khoDbContext.ArchiveDocuments.Where(d => d.DossierId == dossierId).OrderBy(d => d.OrderNo)
                .Select(d => new { d.Id, d.OrderNo, d.DocId, d.Sha256 }).ToList();
            var values = FindDocumentValues(documents.Select(d => d.Id).ToList(),
                [ArchiveConst.ELEMENT_SUBJECT, ArchiveConst.ELEMENT_ISSUED_DATE, ArchiveConst.ELEMENT_NUMBER_OF_PAGE]);
            side.Documents = documents.Select(d =>
            {
                var documentValues = values.GetValueOrDefault(d.Id) ?? new Dictionary<string, string>();
                return new ArchiveDuplicateDocumentDto
                {
                    Id = d.Id,
                    OrderNo = d.OrderNo,
                    DocIdSuffix = $".{d.OrderNo}",
                    DocId = d.DocId,
                    Subject = documentValues.GetValueOrDefault(ArchiveConst.ELEMENT_SUBJECT),
                    IssuedDate = documentValues.GetValueOrDefault(ArchiveConst.ELEMENT_ISSUED_DATE),
                    NumberOfPage = documentValues.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE),
                    Sha256 = d.Sha256,
                };
            }).ToList();
            side.DocumentCount = side.Documents.Count;
            side.TotalPage = side.Documents.Sum(d => int.TryParse(d.NumberOfPage, out var page) ? page : 0);
            return side;
        }

        // Văn bản của bên này khác bên kia: bên kia thiếu số thứ tự đó, hoặc khác trích yếu / ngày / số trang / tệp
        private static void MarkDifferences(ArchiveDuplicateSideDto side, ArchiveDuplicateSideDto other, ILookup<int, string> previousShas)
        {
            var otherDocuments = other.Documents.GroupBy(d => d.OrderNo).ToDictionary(g => g.Key, g => g.First());
            foreach (var document in side.Documents)
            {
                if (!otherDocuments.TryGetValue(document.OrderNo, out var otherDocument))
                {
                    document.IsDifferent = true;
                    continue;
                }
                document.IsSameFile = previousShas[document.Id].Append(document.Sha256)
                    .Intersect(previousShas[otherDocument.Id].Append(otherDocument.Sha256), StringComparer.OrdinalIgnoreCase).Any();
                document.IsDifferent = document.Subject != otherDocument.Subject
                    || document.IssuedDate != otherDocument.IssuedDate
                    || document.NumberOfPage != otherDocument.NumberOfPage
                    || !document.IsSameFile;
            }
        }

        // Giá trị một số thẻ TT05 của các văn bản: văn bản → (mã trường → giá trị)
        private Dictionary<int, Dictionary<string, string>> FindDocumentValues(List<int> documentIds, List<string> fieldCodes)
        {
            return (from v in _khoDbContext.ArchiveDocumentDatas
                    join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                    where documentIds.Contains(v.DocumentId) && fieldCodes.Contains(f.Code)
                    select new { v.DocumentId, f.Code, v.Value })
                   .AsEnumerable()
                   .GroupBy(v => v.DocumentId)
                   .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));
        }
    }
}
