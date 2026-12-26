using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.IntegrityCheck;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class IntegrityCheckService : BaseService, IIntegrityCheckService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly INotificationService _notificationService;
        private readonly IFormTemplateService _formTemplateService;
        private readonly IPackageArchiveExternal _packageArchiveExternal;

        public IntegrityCheckService(KhoDbContext khoDbContext, IMapper mapper, ILogger<IntegrityCheckService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, IBackgroundTaskService backgroundTaskService, IPackageConfigService packageConfigService,
            IPreservationEventService preservationEventService, INotificationService notificationService, IFormTemplateService formTemplateService,
            IPackageArchiveExternal packageArchiveExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _backgroundTaskService = backgroundTaskService;
            _packageConfigService = packageConfigService;
            _preservationEventService = preservationEventService;
            _notificationService = notificationService;
            _formTemplateService = formTemplateService;
            _packageArchiveExternal = packageArchiveExternal;
        }

        // Danh sách kế hoạch kiểm tra các năm, mới → cũ
        public List<GetListIntegrityCheckPlanDto> FindPlans()
        {
            _logger.LogInformation($"{nameof(FindPlans)}");
            var plans = (from p in _khoDbContext.IntegrityCheckPlans
                         join u in _khoDbContext.Users on p.CreatedBy equals u.Id into users
                         from u in users.DefaultIfEmpty()
                         orderby p.Year descending
                         select new { p.Id, p.Year, p.FondsIds, p.CreatedDate, CreatedByName = u != null ? u.FullName : null })
                        .ToList();
            return plans.Select(p => new GetListIntegrityCheckPlanDto
            {
                Id = p.Id,
                Year = p.Year,
                FondsCount = SplitFondsIds(p.FondsIds).Count,
                CreatedByName = p.CreatedByName,
                CreatedDate = p.CreatedDate,
            }).ToList();
        }

        // Kế hoạch của một năm; năm chưa lập trả null để màn lập mới
        public FindIntegrityCheckPlanByYearDto? FindPlanByYear(int year)
        {
            _logger.LogInformation($"{nameof(FindPlanByYear)} year={year}");
            var plan = (from p in _khoDbContext.IntegrityCheckPlans
                        join u in _khoDbContext.Users on p.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where p.Year == year
                        select new { p.Id, p.Year, p.FondsIds, p.Note, p.CreatedDate, CreatedByName = u != null ? u.FullName : null })
                       .FirstOrDefault();
            return plan == null ? null : new FindIntegrityCheckPlanByYearDto
            {
                Id = plan.Id,
                Year = plan.Year,
                FondsIds = SplitFondsIds(plan.FondsIds),
                Note = plan.Note,
                CreatedByName = plan.CreatedByName,
                CreatedDate = plan.CreatedDate,
            };
        }

        // Lập hoặc sửa kế hoạch năm (Đ29.1): một năm một kế hoạch, ít nhất một phông, phông phải còn trong kho
        public int SavePlan(SaveIntegrityCheckPlanDto dto)
        {
            _logger.LogInformation($"{nameof(SavePlan)} dto={JsonSerializer.Serialize(dto)}");
            var fondsIds = (dto.FondsIds ?? []).Distinct().OrderBy(id => id).ToList();
            if (fondsIds.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityPlanFondsRequired);
            }
            if (_khoDbContext.Fonds.Count(f => fondsIds.Contains(f.Id)) != fondsIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            }
            var note = String.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            if (note?.Length > IntegrityCheckConst.NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest);
            }
            var fondsIdsText = String.Join(IntegrityCheckConst.FONDS_IDS_SEPARATOR, fondsIds);

            IntegrityCheckPlan plan;
            if (dto.Id == null)
            {
                if (_khoDbContext.IntegrityCheckPlans.Any(p => p.Year == dto.Year))
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityPlanYearExists);
                }
                plan = new IntegrityCheckPlan { Year = dto.Year, FondsIds = fondsIdsText, Note = note };
                _khoDbContext.IntegrityCheckPlans.Add(plan);
                AddAuditLog(AuditLogConstants.ACTION_INTEGRITY_CHECK_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                    String.Format(IntegrityCheckConst.AUDIT_PLAN_CREATE_FORMAT, plan.Year), null, new { plan.Year, plan.FondsIds, plan.Note });
            }
            else
            {
                plan = _khoDbContext.IntegrityCheckPlans.FirstOrDefault(p => p.Id == dto.Id)
                    ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
                var oldData = new { plan.FondsIds, plan.Note };
                plan.FondsIds = fondsIdsText;
                plan.Note = note;
                plan.ModifiedBy = getCurrentUserId();
                plan.ModifiedDate = GetVietnamTime();
                AddAuditLog(AuditLogConstants.ACTION_INTEGRITY_CHECK_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(IntegrityCheckConst.AUDIT_PLAN_UPDATE_FORMAT, plan.Year), oldData, new { plan.FondsIds, plan.Note });
            }
            try
            {
                _khoDbContext.SaveChanges();
            }
            // Hai người cùng lập kế hoạch cho một năm: unique index chặn người sau
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityPlanYearExists);
            }
            return plan.Id;
        }

        // Mọi phông kèm số hồ sơ thuộc diện kiểm, lần kiểm gần nhất (đợt Hoàn thành mới nhất) và cờ chưa kiểm / quá 3 năm (Đ29.2), chỉ để cảnh báo
        public List<GetListFondsCheckStatusDto> FindFondsCheckStatus()
        {
            _logger.LogInformation($"{nameof(FindFondsCheckStatus)}");
            var currentYear = GetVietnamTime().Year;
            var items = (from f in _khoDbContext.Fonds
                         orderby f.Code
                         select new GetListFondsCheckStatusDto
                         {
                             FondsId = f.Id,
                             FondsCode = f.Code,
                             FondsName = f.Name,
                             DossierCount = _khoDbContext.ArchiveDossiers.Count(d => d.FondsId == f.Id && IntegrityCheckConst.CHECKED_DOSSIER_STATUSES.Contains(d.Status)),
                             LastCheckedDate = _khoDbContext.IntegrityCheckRuns
                                 .Where(r => r.FondsId == f.Id && r.Status == IntegrityCheckConst.STATUS_DONE)
                                 .Max(r => r.FinishedDate),
                         }).ToList();
            foreach (var item in items)
            {
                item.IsOverdue = item.LastCheckedDate == null || currentYear - item.LastCheckedDate.Value.Year >= IntegrityCheckConst.FULL_CHECK_YEARS;
            }
            return items;
        }

        // Bắt đầu đợt kiểm một phông trong kế hoạch rồi đưa vào tác vụ nền; một phông một lúc chỉ một đợt Đang kiểm
        public int StartRun(StartIntegrityCheckRunDto dto)
        {
            _logger.LogInformation($"{nameof(StartRun)} dto={JsonSerializer.Serialize(dto)}");
            // Gửi lại cùng RequestId (bấm lại sau lỗi mạng) trả đợt cũ, không tạo đợt thứ hai không có tác vụ chạy
            var currentUserId = getCurrentUserId();
            var existingRunId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_INTEGRITY_CHECK)
                .Select(t => t.RefId)
                .FirstOrDefault();
            if (existingRunId != null)
            {
                return int.Parse(existingRunId, CultureInfo.InvariantCulture);
            }
            var device = (dto.Device ?? String.Empty).Trim();
            if (device.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityDeviceRequired);
            }
            if (device.Length > IntegrityCheckConst.DEVICE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest);
            }
            var plan = _khoDbContext.IntegrityCheckPlans.FirstOrDefault(p => p.Id == dto.PlanId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            if (!SplitFondsIds(plan.FondsIds).Contains(dto.FondsId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityFondsNotInPlan);
            }
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == dto.FondsId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            if (_khoDbContext.IntegrityCheckRuns.Any(r => r.FondsId == dto.FondsId && r.Status == IntegrityCheckConst.STATUS_RUNNING))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityFondsRunning);
            }

            var run = new IntegrityCheckRun
            {
                PlanId = plan.Id,
                FondsId = fonds.Id,
                Device = device,
                Status = IntegrityCheckConst.STATUS_RUNNING,
                StartedDate = GetVietnamTime(),
            };
            _khoDbContext.IntegrityCheckRuns.Add(run);
            AddAuditLog(AuditLogConstants.ACTION_INTEGRITY_CHECK_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(IntegrityCheckConst.AUDIT_RUN_START_FORMAT, String.Format(IntegrityCheckConst.RUN_NAME_FORMAT, fonds.Code, plan.Year)),
                null, new { run.PlanId, run.FondsId, run.Device });
            _khoDbContext.SaveChanges();
            // Không đưa được vào tác vụ nền (hoặc khoá độc quyền đang bị giữ) thì chốt Lỗi để đợt không kẹt Đang kiểm, chặn lần kiểm sau
            try
            {
                run.BackgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_INTEGRITY_CHECK, IntegrityCheckConst.REF_TYPE_RUN,
                    run.Id.ToString(CultureInfo.InvariantCulture), dto.RequestId, new IntegrityCheckTaskParametersDto { RunId = run.Id },
                    String.Format(IntegrityCheckConst.EXCLUSIVE_KEY_FORMAT, fonds.Id));
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(StartRun)} runId={run.Id}");
                run.Status = IntegrityCheckConst.STATUS_FAILED;
                run.FinishedDate = GetVietnamTime();
                _khoDbContext.SaveChanges();
                throw;
            }
            return run.Id;
        }

        // Kiểm từng hồ sơ Đang lưu / Xem xét hủy của phông (Đ29.3): tệp văn bản (còn tệp, SHA-256), gói AIP (còn tệp, SHA-256, niêm phong), dữ liệu chủ.
        // Mỗi hồ sơ ghi lỗi + sự kiện + số đếm bằng một SaveChanges, không transaction cả đợt: đợt dài, dừng giữa chừng thì phần đã kiểm vẫn giữ
        public async Task<IntegrityCheckResultDto> CheckFromJob(int runId, string? userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(CheckFromJob)} runId={runId}, userId={userId}");
            var run = _khoDbContext.IntegrityCheckRuns.FirstOrDefault(r => r.Id == runId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            if (run.Status != IntegrityCheckConst.STATUS_RUNNING)
            {
                return new IntegrityCheckResultDto { RunId = run.Id, DossierCount = run.DossierCount, DocumentCount = run.DocumentCount, ErrorCount = run.ErrorCount };
            }
            var fondsCode = _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => f.Id == run.FondsId).Select(f => f.Code).First();
            var year = _khoDbContext.IntegrityCheckPlans.IgnoreQueryFilters().Where(p => p.Id == run.PlanId).Select(p => p.Year).First();
            var runName = String.Format(IntegrityCheckConst.RUN_NAME_FORMAT, fondsCode, year);

            var configs = PackageBuildConst.AIP_PACKAGE_TYPES.ToDictionary(t => t,
                t => _packageConfigService.GetVerifyConfig(t, [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT]));

            var dossierIds = _khoDbContext.ArchiveDossiers
                .Where(d => d.FondsId == run.FondsId && IntegrityCheckConst.CHECKED_DOSSIER_STATUSES.Contains(d.Status)
                    && (run.LastDossierId == null || d.Id > run.LastDossierId))
                .OrderBy(d => d.Id)
                .Select(d => d.Id)
                .ToList();
            var total = run.DossierCount + dossierIds.Count;
            foreach (var dossierId in dossierIds)
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == dossierId);
                // Danh sách lấy từ đầu đợt: hồ sơ bị huỷ trong lúc đợt đang chạy đã xoá tệp, không phải lỗi thiếu tệp
                if (!IntegrityCheckConst.CHECKED_DOSSIER_STATUSES.Contains(dossier.Status))
                {
                    total--;
                    continue;
                }
                var packageType = ArchiveConst.KIND_AIP_PACKAGE_TYPES[dossier.Kind];
                var config = configs[packageType];
                // Chỉ lấy lỗi bắt buộc / sai kiểu: bỏ độ dài và mã danh mục; thẻ hệ thống tự sinh khi dựng AIP không kiểm
                var dossierFields = ToMetadataCheckFields(config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields);
                var documentFields = ToMetadataCheckFields(config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields);
                var documents = _khoDbContext.ArchiveDocuments.AsNoTracking().Where(d => d.DossierId == dossierId).OrderBy(d => d.OrderNo).ToList();
                var documentIds = documents.Select(d => d.Id).ToList();
                var documentValues = (from v in _khoDbContext.ArchiveDocumentDatas
                                      join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                      where documentIds.Contains(v.DocumentId) && f.Source == DocumentTypeConst.SOURCE_TT05
                                      select new { v.DocumentId, f.Code, v.Value })
                                     .AsEnumerable()
                                     .GroupBy(v => v.DocumentId)
                                     .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));
                var errors = new List<IntegrityCheckError>();
                var hasFileError = false;

                foreach (var document in documents)
                {
                    string? fileError = null;
                    var kind = IntegrityCheckConst.KIND_MISSING_FILE;
                    if (!await _fileStorageExternal.ExistsAsync(document.ObjectKey))
                    {
                        fileError = IntegrityCheckConst.MISSING_FILE_MESSAGE;
                    }
                    else
                    {
                        // Băm theo luồng khi tải để tệp lớn không phải nạp cả vào bộ nhớ
                        using var sha256 = SHA256.Create();
                        await using (var hashStream = new CryptoStream(Stream.Null, sha256, CryptoStreamMode.Write))
                        {
                            await _fileStorageExternal.DownloadToAsync(document.ObjectKey, hashStream);
                        }
                        var actual = Convert.ToHexStringLower(sha256.Hash!);
                        if (!String.Equals(actual, document.Sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            kind = IntegrityCheckConst.KIND_HASH_MISMATCH;
                            fileError = String.Format(IntegrityCheckConst.HASH_MISMATCH_FORMAT, actual, document.Sha256);
                        }
                    }
                    if (fileError != null)
                    {
                        hasFileError = true;
                        errors.Add(NewError(run.Id, dossier.Id, document.Id, kind, document.FileName, document.ObjectKey, fileError));
                        // Chỉ văn bản lỗi ghi sự kiện PREMIS; văn bản đạt chỉ có kết quả trong đợt kiểm
                        _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOCUMENT, document.Id, PreservationEventConst.TYPE_FIXITY_CHECK,
                            StringUtils.Truncate(String.Format(IntegrityCheckConst.EVENT_DETAIL_FORMAT, runName, fileError), PreservationEventConst.DETAIL_MAX_LENGTH),
                            PreservationEventConst.OUTCOME_FAILURE, userId);
                    }

                    var values = documentValues.GetValueOrDefault(document.Id) ?? new Dictionary<string, string>();
                    var documentErrors = _packageConfigService.ValidateFields(packageType, documentFields, e => values.GetValueOrDefault(e, String.Empty),
                        config.CodesByGroup, dossier.FileCode).Errors;
                    if (documentErrors.Count > 0)
                    {
                        errors.Add(NewError(run.Id, dossier.Id, document.Id, IntegrityCheckConst.KIND_METADATA, document.FileName, document.ObjectKey,
                            String.Join(IntegrityCheckConst.MESSAGE_SEPARATOR, documentErrors)));
                    }
                }

                var aipFileName = dossier.AipObjectKey == null ? null : Path.GetFileName(dossier.AipObjectKey);
                var hasAipError = false;
                if (dossier.AipObjectKey == null || !await _fileStorageExternal.ExistsAsync(dossier.AipObjectKey))
                {
                    hasAipError = true;
                    errors.Add(NewError(run.Id, dossier.Id, null, IntegrityCheckConst.KIND_MISSING_AIP, aipFileName, dossier.AipObjectKey,
                        dossier.AipObjectKey == null ? IntegrityCheckConst.AIP_NOT_BUILT_MESSAGE : IntegrityCheckConst.MISSING_AIP_MESSAGE));
                }
                else
                {
                    var aipCheck = await _packageArchiveExternal.CheckAsync(dossier.AipObjectKey);
                    var aipErrors = new List<string>();
                    // Gói dựng trước khi có cột mã băm, hoặc gói chưa niêm phong thì không có gì để so
                    if (dossier.AipSha256 != null && !String.Equals(aipCheck.Sha256, dossier.AipSha256, StringComparison.OrdinalIgnoreCase))
                    {
                        aipErrors.Add(String.Format(IntegrityCheckConst.HASH_MISMATCH_FORMAT, aipCheck.Sha256.ToLowerInvariant(), dossier.AipSha256.ToLowerInvariant()));
                    }
                    if (dossier.AipSealedDate != null && aipCheck.SealErrors.Count > 0)
                    {
                        aipErrors.Add(String.Format(IntegrityCheckConst.SEAL_BROKEN_FORMAT, String.Join(IntegrityCheckConst.SEAL_ERROR_SEPARATOR, aipCheck.SealErrors)));
                    }
                    if (aipErrors.Count > 0)
                    {
                        hasAipError = true;
                        var aipError = StringUtils.Truncate(String.Join(IntegrityCheckConst.MESSAGE_SEPARATOR, aipErrors), IntegrityCheckConst.MESSAGE_MAX_LENGTH);
                        errors.Add(NewError(run.Id, dossier.Id, null, IntegrityCheckConst.KIND_HASH_MISMATCH, aipFileName, dossier.AipObjectKey, aipError));
                        _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_FIXITY_CHECK,
                            StringUtils.Truncate(String.Format(IntegrityCheckConst.EVENT_AIP_DETAIL_FORMAT, runName, aipError), PreservationEventConst.DETAIL_MAX_LENGTH),
                            PreservationEventConst.OUTCOME_FAILURE, userId);
                    }
                }

                var dossierValues = _packageConfigService.BuildDossierElementValues(dossier);
                var dossierErrors = _packageConfigService.ValidateFields(packageType, dossierFields, e => dossierValues.GetValueOrDefault(e, String.Empty),
                    config.CodesByGroup, dossier.FileCode).Errors;
                if (documents.Count != dossier.TotalDoc)
                {
                    dossierErrors.Add(String.Format(IntegrityCheckConst.TOTAL_DOC_MISMATCH_FORMAT, documents.Count, dossier.TotalDoc));
                }
                // Chỉ so số trang khi mọi văn bản có số trang hợp lệ; văn bản thiếu số trang đã báo ở lỗi trường bắt buộc
                var pages = documents
                    .Select(d => int.TryParse(documentValues.GetValueOrDefault(d.Id)?.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE), NumberStyles.None,
                        CultureInfo.InvariantCulture, out var page) ? page : (int?)null)
                    .ToList();
                if (pages.All(p => p != null) && pages.Sum() != dossier.NumberOfPage)
                {
                    dossierErrors.Add(String.Format(IntegrityCheckConst.NUMBER_OF_PAGE_MISMATCH_FORMAT, pages.Sum(), dossier.NumberOfPage));
                }
                if (dossierErrors.Count > 0)
                {
                    errors.Add(NewError(run.Id, dossier.Id, null, IntegrityCheckConst.KIND_METADATA, null, null,
                        String.Join(IntegrityCheckConst.MESSAGE_SEPARATOR, dossierErrors)));
                }

                if (errors.Count == 0)
                {
                    // Hồ sơ đạt không bật cờ gói cũ: gói đang lưu vẫn đúng, sự kiện này vào gói ở lần dựng sau
                    _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_FIXITY_CHECK,
                        String.Format(IntegrityCheckConst.EVENT_DETAIL_FORMAT, runName, IntegrityCheckConst.EVENT_PASSED_MESSAGE), PreservationEventConst.OUTCOME_SUCCESS, userId);
                }
                // Tệp hỏng thì gói AIP thiếu sự kiện vừa ghi, gói mất hoặc hỏng thì phải dựng lại
                if (hasFileError || hasAipError)
                {
                    dossier.AipOutdated = true;
                }
                _khoDbContext.IntegrityCheckErrors.AddRange(errors);
                run.DossierCount++;
                run.DocumentCount += documents.Count;
                run.ErrorCount += errors.Count;
                run.LastDossierId = dossier.Id;
                _khoDbContext.SaveChanges();
                // Bỏ theo dõi hồ sơ / lỗi đã lưu để đợt hàng nghìn hồ sơ không phình bộ nhớ, chỉ giữ đợt kiểm
                foreach (var entry in _khoDbContext.ChangeTracker.Entries().Where(e => e.Entity != run).ToList())
                {
                    entry.State = EntityState.Detached;
                }
                await progress.ReportAsync(total == 0 ? BackgroundTaskConst.PROGRESS_DONE : run.DossierCount * BackgroundTaskConst.PROGRESS_DONE / total,
                    String.Format(IntegrityCheckConst.PROGRESS_FORMAT, run.DossierCount, total));
            }

            run.Status = IntegrityCheckConst.STATUS_DONE;
            run.FinishedDate = GetVietnamTime();
            _khoDbContext.SaveChanges();
            if (run.ErrorCount > 0)
            {
                // Báo người có quyền khắc phục (kể cả được cấp qua key cha) để xử lý lỗi (Đ29.4g)
                var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
                var grants = (from r in _khoDbContext.Roles
                              join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                              select new { RoleId = r.Id, rp.PermissionKey }).ToList();
                var roleIds = grants.GroupBy(g => g.RoleId)
                    .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(PermissionConstants.FUNCTION_INTEGRITY_UPDATE))
                    .Select(g => g.Key)
                    .ToList();
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_INTEGRITY_CHECK_ERRORS,
                    RefType = IntegrityCheckConst.REF_TYPE_RUN,
                    RefId = run.Id.ToString(CultureInfo.InvariantCulture),
                    UserIds = _khoDbContext.UserRoles.Where(ur => roleIds.Contains(ur.RoleId)).Select(ur => ur.UserId).Distinct().ToList(),
                    IncludeAdmins = true,
                    ActorUserId = userId,
                    Body = String.Format(IntegrityCheckConst.NOTIFICATION_BODY_FORMAT, runName, run.ErrorCount),
                });
            }
            return new IntegrityCheckResultDto { RunId = run.Id, DossierCount = run.DossierCount, DocumentCount = run.DocumentCount, ErrorCount = run.ErrorCount };
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) mà đợt còn Đang kiểm thì chốt đợt Lỗi; lỗi đã ghi của các hồ sơ đã kiểm vẫn giữ
        public void FailInterrupted(int runId)
        {
            _logger.LogInformation($"{nameof(FailInterrupted)} runId={runId}");
            var run = _khoDbContext.IntegrityCheckRuns.FirstOrDefault(r => r.Id == runId);
            if (run == null || run.Status != IntegrityCheckConst.STATUS_RUNNING)
            {
                return;
            }
            run.Status = IntegrityCheckConst.STATUS_FAILED;
            run.FinishedDate = GetVietnamTime();
            _khoDbContext.SaveChanges();
        }

        // Phân trang đợt kiểm, lọc theo năm kế hoạch / phông, mới → cũ
        public PagingResult<GetListIntegrityCheckRunDto> FindRunPaging(FindPagingIntegrityCheckRunDto dto)
        {
            _logger.LogInformation($"{nameof(FindRunPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from r in _khoDbContext.IntegrityCheckRuns
                        join p in _khoDbContext.IntegrityCheckPlans.IgnoreQueryFilters() on r.PlanId equals p.Id
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on r.FondsId equals f.Id
                        join u in _khoDbContext.Users on r.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        // Phông đã xoá mềm vẫn hiện đợt cũ; IgnoreQueryFilters bỏ lọc của cả câu nên lọc tường minh đợt kiểm
                        where !r.Deleted && (dto.Year == null || p.Year == dto.Year) && (dto.FondsId == null || r.FondsId == dto.FondsId)
                            && (string.IsNullOrEmpty(dto.Keyword) || f.Code.Contains(dto.Keyword) || f.Name.Contains(dto.Keyword))
                        orderby r.Id descending
                        select new GetListIntegrityCheckRunDto
                        {
                            Id = r.Id,
                            Year = p.Year,
                            FondsId = r.FondsId,
                            FondsCode = f.Code,
                            FondsName = f.Name,
                            Device = r.Device,
                            Status = r.Status,
                            BackgroundTaskId = r.BackgroundTaskId,
                            StartedDate = r.StartedDate,
                            FinishedDate = r.FinishedDate,
                            DossierCount = r.DossierCount,
                            DocumentCount = r.DocumentCount,
                            ErrorCount = r.ErrorCount,
                            CreatedByName = u != null ? u.FullName : null,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.StatusName = IntegrityCheckConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
            }
            return new PagingResult<GetListIntegrityCheckRunDto> { Items = items, TotalItems = total };
        }

        // Chi tiết đợt kiểm: phông, thời gian, thiết bị, số liệu, đề xuất khắc phục
        public FindIntegrityCheckRunByIdDto FindRun(int runId)
        {
            _logger.LogInformation($"{nameof(FindRun)} runId={runId}");
            var run = (from r in _khoDbContext.IntegrityCheckRuns
                       join p in _khoDbContext.IntegrityCheckPlans.IgnoreQueryFilters() on r.PlanId equals p.Id
                       join f in _khoDbContext.Fonds.IgnoreQueryFilters() on r.FondsId equals f.Id
                       join u in _khoDbContext.Users on r.CreatedBy equals u.Id into users
                       from u in users.DefaultIfEmpty()
                       // IgnoreQueryFilters bỏ lọc xoá mềm của cả câu truy vấn nên phải lọc tường minh đợt kiểm
                       where r.Id == runId && !r.Deleted
                       select new FindIntegrityCheckRunByIdDto
                       {
                           Id = r.Id,
                           PlanId = r.PlanId,
                           Year = p.Year,
                           FondsId = r.FondsId,
                           FondsCode = f.Code,
                           FondsName = f.Name,
                           Device = r.Device,
                           Status = r.Status,
                           BackgroundTaskId = r.BackgroundTaskId,
                           StartedDate = r.StartedDate,
                           FinishedDate = r.FinishedDate,
                           DossierCount = r.DossierCount,
                           DocumentCount = r.DocumentCount,
                           ErrorCount = r.ErrorCount,
                           Proposal = r.Proposal,
                           CreatedByName = u != null ? u.FullName : null,
                           PendingErrorCount = _khoDbContext.IntegrityCheckErrors.Count(e => e.RunId == r.Id && e.FixStatus == IntegrityCheckConst.FIX_PENDING),
                       }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            run.StatusName = IntegrityCheckConst.STATUS_NAMES.GetValueOrDefault(run.Status, String.Empty);
            return run;
        }

        // Phân trang lỗi của đợt (tên tệp, địa chỉ lưu trữ — Đ29.4đ), lọc theo loại lỗi / trạng thái xử lý
        public PagingResult<GetListIntegrityCheckErrorDto> FindRunErrors(int runId, FindPagingIntegrityCheckErrorDto dto)
        {
            _logger.LogInformation($"{nameof(FindRunErrors)} runId={runId} dto={JsonSerializer.Serialize(dto)}");
            if (!_khoDbContext.IntegrityCheckRuns.Any(r => r.Id == runId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            }
            // Hồ sơ đã xoá mềm vẫn hiện mã ở lỗi cũ (lỗi là hồ sơ quá trình kiểm)
            var query = from e in _khoDbContext.IntegrityCheckErrors
                        join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on e.DossierId equals d.Id
                        join u in _khoDbContext.Users on e.FixedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where e.RunId == runId && (dto.Kind == null || e.Kind == dto.Kind) && (dto.FixStatus == null || e.FixStatus == dto.FixStatus)
                            && (string.IsNullOrEmpty(dto.Keyword) || d.FileCode.Contains(dto.Keyword) || (e.FileName != null && e.FileName.Contains(dto.Keyword)))
                        orderby e.Id
                        select new GetListIntegrityCheckErrorDto
                        {
                            Id = e.Id,
                            DossierId = e.DossierId,
                            FileCode = d.FileCode,
                            DocumentId = e.DocumentId,
                            Kind = e.Kind,
                            FileName = e.FileName,
                            ObjectKey = e.ObjectKey,
                            Message = e.Message,
                            FixStatus = e.FixStatus,
                            FixNote = e.FixNote,
                            FixedByName = u != null ? u.FullName : null,
                            FixedDate = e.FixedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.KindName = IntegrityCheckConst.KIND_NAMES.GetValueOrDefault(item.Kind, String.Empty);
                item.FixStatusName = IntegrityCheckConst.FIX_STATUS_NAMES.GetValueOrDefault(item.FixStatus, String.Empty);
            }
            return new PagingResult<GetListIntegrityCheckErrorDto> { Items = items, TotalItems = total };
        }

        // Đánh dấu lỗi Đã khắc phục kèm ghi chú cách làm (Đ29.4g); chỉ ghi nhận, không tự sửa dữ liệu
        public void MarkErrorFixed(long errorId, MarkIntegrityCheckErrorFixedDto dto)
        {
            _logger.LogInformation($"{nameof(MarkErrorFixed)} errorId={errorId} dto={JsonSerializer.Serialize(dto)}");
            var note = (dto.Note ?? String.Empty).Trim();
            if (note.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityFixNoteRequired);
            }
            if (note.Length > IntegrityCheckConst.FIX_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest);
            }
            var error = _khoDbContext.IntegrityCheckErrors.FirstOrDefault(e => e.Id == errorId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            if (!_khoDbContext.IntegrityCheckRuns.Any(r => r.Id == error.RunId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            }
            if (error.FixStatus == IntegrityCheckConst.FIX_DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityErrorAlreadyFixed);
            }
            var fileCode = _khoDbContext.ArchiveDossiers.IgnoreQueryFilters().Where(d => d.Id == error.DossierId).Select(d => d.FileCode).First();
            error.FixStatus = IntegrityCheckConst.FIX_DONE;
            error.FixNote = note;
            error.FixedBy = getCurrentUserId();
            error.FixedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_INTEGRITY_CHECK_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(IntegrityCheckConst.AUDIT_ERROR_FIX_FORMAT, IntegrityCheckConst.KIND_NAMES.GetValueOrDefault(error.Kind, String.Empty), fileCode),
                null, new { error.Id, error.RunId, error.FixNote });
            _khoDbContext.SaveChanges();
        }

        // Ghi đề xuất phương án khắc phục của biên bản; đợt phải Hoàn thành
        public void SaveRunProposal(int runId, SaveIntegrityCheckProposalDto dto)
        {
            _logger.LogInformation($"{nameof(SaveRunProposal)} runId={runId}");
            var proposal = String.IsNullOrWhiteSpace(dto.Proposal) ? null : dto.Proposal.Trim();
            if (proposal?.Length > IntegrityCheckConst.PROPOSAL_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest);
            }
            var run = _khoDbContext.IntegrityCheckRuns.FirstOrDefault(r => r.Id == runId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityNotFound);
            if (run.Status != IntegrityCheckConst.STATUS_DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityRunNotDone);
            }
            var oldData = new { run.Proposal };
            run.Proposal = proposal;
            run.ModifiedBy = getCurrentUserId();
            run.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_INTEGRITY_CHECK_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(IntegrityCheckConst.AUDIT_PROPOSAL_FORMAT, run.Id), oldData, new { run.Proposal });
            _khoDbContext.SaveChanges();
        }

        // Biên bản kiểm tra mẫu 01 PL VII (Đ29.4e) dựng mỗi lần tải, không lưu tệp: mỗi lỗi một dòng (tên tệp + địa chỉ lưu trữ, câu lỗi,
        // trạng thái khắc phục); đợt không lỗi thì một dòng Bình thường
        public byte[] ExportRunReport(int runId)
        {
            _logger.LogInformation($"{nameof(ExportRunReport)} runId={runId}");
            var run = FindRun(runId);
            if (run.Status != IntegrityCheckConst.STATUS_DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorIntegrityRunNotDone);
            }
            var errors = (from e in _khoDbContext.IntegrityCheckErrors
                          join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on e.DossierId equals d.Id
                          where e.RunId == runId
                          orderby e.Id
                          select new { e.Kind, e.FileName, e.ObjectKey, e.Message, e.FixStatus, d.FileCode })
                         .ToList();
            var rows = errors.Count == 0
                ? new List<string[]> { new[] { "1", String.Format(IntegrityCheckConst.REPORT_NORMAL_FORMAT, run.DocumentCount, run.DossierCount), IntegrityCheckConst.REPORT_CHECKED, String.Empty, String.Empty } }
                : errors.Select((e, index) => new[]
                {
                    (index + 1).ToString(CultureInfo.InvariantCulture),
                    e.FileName != null
                        ? String.Format(IntegrityCheckConst.REPORT_FILE_FORMAT, e.FileName, e.ObjectKey)
                        : String.Format(IntegrityCheckConst.REPORT_DOSSIER_FORMAT, e.FileCode),
                    String.Empty,
                    $"{IntegrityCheckConst.KIND_NAMES.GetValueOrDefault(e.Kind, String.Empty)}: {e.Message}",
                    IntegrityCheckConst.FIX_STATUS_NAMES.GetValueOrDefault(e.FixStatus, String.Empty),
                }).ToList();
            var data = new Dictionary<string, object?>
            {
                ["ThoiGian"] = String.Format(IntegrityCheckConst.REPORT_TIME_FORMAT,
                    run.StartedDate?.ToString(IntegrityCheckConst.REPORT_DATE_TIME_FORMAT, CultureInfo.InvariantCulture),
                    run.FinishedDate?.ToString(IntegrityCheckConst.REPORT_DATE_TIME_FORMAT, CultureInfo.InvariantCulture)),
                ["NguoiKiemTra"] = run.CreatedByName,
                ["DiaChiThietBi"] = run.Device,
                ["NoiDungKiemTra"] = String.Format(IntegrityCheckConst.REPORT_CONTENT_FORMAT, run.FondsCode, run.FondsName),
                ["KetQuaKiemTra"] = rows,
                ["DeXuatKhacPhuc"] = run.Proposal,
            };
            return _formTemplateService.Render(FormTemplateConst.CODE_PL7_01, data);
        }

        private static List<int> SplitFondsIds(string fondsIds)
        {
            return fondsIds.Split(IntegrityCheckConst.FONDS_IDS_SEPARATOR, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(id => int.Parse(id, CultureInfo.InvariantCulture))
                .ToList();
        }

        private static List<PackageSchemaField> ToMetadataCheckFields(List<PackageSchemaField> fields)
        {
            return fields
                .Where(f => !ArchiveConst.AIP_GENERATED_ELEMENTS.Contains(f.ElementName))
                .Select(f => new PackageSchemaField
                {
                    ElementName = f.ElementName,
                    DisplayName = f.DisplayName,
                    DataType = f.DataType,
                    Requirement = f.Requirement,
                    ConditionElement = f.ConditionElement,
                    ConditionValues = f.ConditionValues,
                })
                .ToList();
        }

        private IntegrityCheckError NewError(int runId, int dossierId, int? documentId, int kind, string? fileName, string? objectKey, string message)
        {
            return new IntegrityCheckError
            {
                RunId = runId,
                DossierId = dossierId,
                DocumentId = documentId,
                Kind = kind,
                FileName = fileName,
                ObjectKey = objectKey,
                Message = StringUtils.Truncate(message, IntegrityCheckConst.MESSAGE_MAX_LENGTH),
                FixStatus = IntegrityCheckConst.FIX_PENDING,
                CreatedDate = GetVietnamTime(),
            };
        }
    }
}
