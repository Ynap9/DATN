using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Package;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Submission.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Submission;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Implements
{
    // Nộp gói theo đăng ký đã đồng ý, kiểm gói, đối chiếu mục lục và tài liệu kèm theo (TT05 Đ22)
    public class SubmissionPackageService : BaseService, ISubmissionPackageService
    {
        private static readonly string[] ViewPermissions =
            [PermissionConstants.FUNCTION_REGISTRATION_VIEW, PermissionConstants.FUNCTION_REGISTRATION_REVIEW, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE];
        private static readonly string[] ReceivePermissions = [PermissionConstants.FUNCTION_SUBMISSION_RECEIVE];

        private readonly IPermissionService _permissionService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly ISignatureValidatorExternal _signatureValidatorExternal;
        private readonly INotificationService _notificationService;
        private readonly IArchiveImportService _archiveImportService;

        public SubmissionPackageService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionPackageService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IPermissionService permissionService, IFileStorageExternal fileStorageExternal, IBackgroundTaskService backgroundTaskService,
            IPackageConfigService packageConfigService, IPreservationEventService preservationEventService, ISignatureValidatorExternal signatureValidatorExternal,
            INotificationService notificationService, IArchiveImportService archiveImportService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _archiveImportService = archiveImportService;
            _permissionService = permissionService;
            _fileStorageExternal = fileStorageExternal;
            _backgroundTaskService = backgroundTaskService;
            _packageConfigService = packageConfigService;
            _preservationEventService = preservationEventService;
            _signatureValidatorExternal = signatureValidatorExternal;
            _notificationService = notificationService;
        }

        // Cơ quan nộp (hoặc viên chức khi nộp trực tiếp) tải một hoặc nhiều ZIP: tạo gói Đang kiểm, tải lên kho tệp rồi đưa cả lượt vào
        // một tác vụ nền kiểm
        public async Task<UploadSubmissionPackageResultDto> UploadPackages(int registrationId, UploadSubmissionPackageDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(UploadPackages)} registrationId={registrationId}, fileCount={dto.Files.Count}, requestId={dto.RequestId}, userId={currentUserId}");
            var registration = GetWritableRegistration(registrationId);
            var existingTaskId = _khoDbContext.BackgroundTasks
                .Where(t => t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_SUBMISSION_PACKAGE_CHECK)
                .Select(t => (int?)t.Id).FirstOrDefault();
            if (existingTaskId != null)
            {
                var existingPackages = _khoDbContext.AccessionPackages.Where(p => p.BackgroundTaskId == existingTaskId).ToList();
                return new UploadSubmissionPackageResultDto
                {
                    AccessionId = existingPackages.Select(p => p.AccessionId).FirstOrDefault(),
                    BackgroundTaskId = existingTaskId,
                    PackageIds = existingPackages.Select(p => p.Id).ToList(),
                };
            }
            if (!SubmissionConst.PACKAGE_UPLOAD_STATUSES.Contains(registration.Status))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotAllowed);
            }
            if (dto.Files.Count == 0 || dto.Files.Any(f => !string.Equals(Path.GetExtension(f.FileName), ArchiveConst.ZIP_EXTENSION, StringComparison.OrdinalIgnoreCase)))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageZipOnly);
            }
            var totalSize = dto.Files.Sum(f => f.Length);
            if (totalSize > ArchiveConst.MAX_UPLOAD_BYTES)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorUploadTooLarge);
            }
            var fonds = registration.FondsId == null ? null : _khoDbContext.Fonds.FirstOrDefault(f => f.Id == registration.FondsId);
            if (fonds == null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            }
            if (fonds.Status != FondsConst.STATUS_OPEN)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsClosedForImport);
            }

            var accession = _khoDbContext.Accessions.FirstOrDefault(a => a.RegistrationId == registrationId);
            var ranges = Enumerable.Range(0, dto.Files.Count).Select(i => i < dto.Ranges.Count ? dto.Ranges[i] : new PackageRangeDto()).ToList();
            CheckRanges(registrationId, accession?.Id, ranges);
            // Báo bận trước khi tạo gì: kiểm gói dùng chung khoá với nạp gói của kho để hai lượt không cùng thấy "chưa trùng"
            var runningTaskId = _khoDbContext.BackgroundTasks.Where(t => t.ExclusiveKey == ArchiveConst.IMPORT_EXCLUSIVE_KEY).Select(t => (int?)t.Id).FirstOrDefault();
            if (runningTaskId != null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning, String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningTaskId));
            }

            var now = GetVietnamTime();
            if (accession == null)
            {
                // Mọi gói của một đăng ký chung một lần nộp; số lần nộp cấp khi phê duyệt (lô 2)
                accession = new Accession
                {
                    FondsId = fonds.Id,
                    AgencyId = registration.AgencyId,
                    RegistrationId = registrationId,
                    RequestId = Guid.NewGuid(),
                    Status = AccessionConst.STATUS_PROCESSING,
                    CreatedBy = currentUserId,
                    CreatedDate = now,
                };
                _khoDbContext.Accessions.Add(accession);
                _khoDbContext.SaveChanges();
            }
            var nextSortOrder = (_khoDbContext.AccessionPackages.IgnoreQueryFilters().Where(p => p.AccessionId == accession.Id).Max(p => (int?)p.SortOrder) ?? 0) + 1;
            var uploads = dto.Files.Select((file, index) =>
            {
                var fileName = StringUtils.Truncate(Path.GetFileName(file.FileName), ArchiveConst.FILE_NAME_MAX_LENGTH);
                var sortOrder = nextSortOrder + index;
                return (File: file, Package: new AccessionPackage
                {
                    AccessionId = accession.Id,
                    FileName = fileName,
                    // Thứ tự gói đứng đầu tên khoá nên hai ZIP cùng tên (cùng hay khác lượt) không ghi đè nhau
                    ObjectKey = String.Format(SubmissionConst.PACKAGE_ZIP_KEY_FORMAT, registrationId, sortOrder, fileName),
                    Size = file.Length,
                    SortOrder = sortOrder,
                    Status = AccessionConst.PACKAGE_CHECKING,
                    FromNo = ranges[index].FromNo,
                    ToNo = ranges[index].ToNo,
                    CreatedBy = currentUserId,
                    CreatedDate = now,
                });
            }).ToList();
            _khoDbContext.AccessionPackages.AddRange(uploads.Select(u => u.Package));
            accession.PackageCount += uploads.Count;
            accession.TotalSize += totalSize;
            accession.ModifiedBy = currentUserId;
            accession.ModifiedDate = now;
            _khoDbContext.SaveChanges();

            // Tải lỗi hoặc không đưa được vào tác vụ nền: bỏ gói vừa tạo và ZIP đã tải, đăng ký giữ nguyên trạng thái
            try
            {
                foreach (var upload in uploads)
                {
                    await using var content = upload.File.OpenReadStream();
                    await _fileStorageExternal.UploadPrivateAsync(content, upload.Package.ObjectKey, PackageBuildConst.ZIP_MIME_TYPE);
                }
                var backgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SUBMISSION_PACKAGE_CHECK, SubmissionConst.REF_TYPE_REGISTRATION,
                    registrationId.ToString(CultureInfo.InvariantCulture), dto.RequestId,
                    new SubmissionPackageCheckParametersDto { RegistrationId = registrationId, PackageIds = uploads.Select(u => u.Package.Id).ToList() },
                    ArchiveConst.IMPORT_EXCLUSIVE_KEY);
                foreach (var upload in uploads)
                {
                    upload.Package.BackgroundTaskId = backgroundTaskId;
                }
                if (registration.Status == SubmissionConst.REGISTRATION_STATUS_AGREED)
                {
                    AddHistory(registrationId, registration.Status, SubmissionConst.REGISTRATION_STATUS_SUBMITTING, SubmissionConst.HISTORY_FIRST_PACKAGE, currentUserId);
                    registration.Status = SubmissionConst.REGISTRATION_STATUS_SUBMITTING;
                    registration.ModifiedBy = currentUserId;
                    registration.ModifiedDate = now;
                }
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_PACKAGE, AuditLogConstants.ACTION_TYPE_CREATE,
                    String.Format(SubmissionConst.AUDIT_PACKAGE_UPLOAD_FORMAT, registration.Code, uploads.Count), null,
                    new { RegistrationId = registrationId, AccessionId = accession.Id, Files = uploads.Select(u => u.Package.FileName).ToList() });
                _khoDbContext.SaveChanges();
                return new UploadSubmissionPackageResultDto
                {
                    AccessionId = accession.Id,
                    BackgroundTaskId = backgroundTaskId,
                    PackageIds = uploads.Select(u => u.Package.Id).ToList(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(UploadPackages)} registrationId={registrationId}");
                var packageIds = uploads.Select(u => u.Package.Id).ToList();
                _khoDbContext.ChangeTracker.Clear();
                _khoDbContext.AccessionPackages.Where(p => packageIds.Contains(p.Id))
                    .ExecuteUpdate(s => s.SetProperty(p => p.Deleted, true).SetProperty(p => p.DeletedDate, now));
                foreach (var upload in uploads)
                {
                    await DeleteObjectQuietlyAsync(upload.Package.ObjectKey);
                }
                throw;
            }
        }

        // Gói đã nộp của một đăng ký kèm đối chiếu mục lục; cơ quan nộp xem đăng ký của mình, kho xem đăng ký đã gửi
        public FindSubmissionPackagesDto FindPackages(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindPackages)} registrationId={registrationId}");
            var currentAgencyId = FindCurrentAgencyId();
            var registration = GetVisibleRegistration(registrationId, currentAgencyId);
            var accessionId = _khoDbContext.Accessions.Where(a => a.RegistrationId == registrationId).Select(a => (int?)a.Id).FirstOrDefault();
            var rows = (from p in _khoDbContext.AccessionPackages
                        join u in _khoDbContext.Users on p.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where p.AccessionId == accessionId
                        orderby p.SortOrder
                        select new { Package = p, CreatedByName = u != null ? u.FullName : null }).ToList();
            var (catalogCount, submittedCount, missingCodes) = Reconcile(registrationId, accessionId);
            return new FindSubmissionPackagesDto
            {
                RegistrationId = registrationId,
                RegistrationStatus = registration.Status,
                CatalogCount = catalogCount,
                SubmittedCount = submittedCount,
                MissingCodes = missingCodes,
                CanUpload = CanActFor(registration, currentAgencyId) && SubmissionConst.PACKAGE_UPLOAD_STATUSES.Contains(registration.Status),
                Packages = rows.Select(r => new ViewSubmissionPackageDto
                {
                    Id = r.Package.Id,
                    SortOrder = r.Package.SortOrder,
                    FileName = r.Package.FileName,
                    Size = r.Package.Size,
                    FromNo = r.Package.FromNo,
                    ToNo = r.Package.ToNo,
                    Status = r.Package.Status,
                    StatusName = AccessionConst.PACKAGE_STATUS_NAMES.GetValueOrDefault(r.Package.Status, String.Empty),
                    DossierCount = r.Package.DossierCount,
                    DocumentCount = r.Package.DocumentCount,
                    Errors = ParseMessages(r.Package.ErrorsJson),
                    Warnings = ParseMessages(r.Package.WarningsJson),
                    BackgroundTaskId = r.Package.BackgroundTaskId,
                    CreatedByName = r.CreatedByName,
                    CreatedDate = r.Package.CreatedDate,
                }).ToList(),
            };
        }

        // Cơ quan nộp (hoặc viên chức khi nộp trực tiếp) xoá gói Lỗi: xoá mềm dòng gói và xoá ZIP trên kho tệp
        public async Task DeletePackage(int id)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(DeletePackage)} id={id}, userId={currentUserId}");
            var package = _khoDbContext.AccessionPackages.FirstOrDefault(p => p.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotFound);
            var registrationId = _khoDbContext.Accessions.Where(a => a.Id == package.AccessionId).Select(a => a.RegistrationId).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotFound);
            var registration = GetWritableRegistration(registrationId);
            if (!SubmissionConst.PACKAGE_UPLOAD_STATUSES.Contains(registration.Status))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotAllowed);
            }
            if (package.Status != AccessionConst.PACKAGE_FAILED)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotDeletable);
            }
            package.Deleted = true;
            package.DeletedBy = currentUserId;
            package.DeletedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_PACKAGE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(SubmissionConst.AUDIT_PACKAGE_DELETE_FORMAT, registration.Code, package.FileName),
                new { package.Id, package.AccessionId, package.FileName, package.SortOrder }, null);
            _khoDbContext.SaveChanges();
            await DeleteObjectQuietlyAsync(package.ObjectKey);
        }

        // Kiểm lần lượt các gói của một lượt tải, chốt từng gói (Hợp lệ ghi hồ sơ Chờ duyệt, Lỗi giữ lỗi), rồi đối chiếu mục lục.
        // Chạy lại được: gói đã chốt (không còn Đang kiểm) thì bỏ qua
        public async Task<SubmissionPackageCheckResultDto> CheckPackageFromJob(SubmissionPackageCheckParametersDto parameters, string? userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(CheckPackageFromJob)} registrationId={parameters.RegistrationId}, packageIds={String.Join(',', parameters.PackageIds)}, userId={userId}");
            var registration = _khoDbContext.SubmissionRegistrations.First(r => r.Id == parameters.RegistrationId);
            var accession = _khoDbContext.Accessions.First(a => a.RegistrationId == registration.Id);
            var fondsCode = _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => f.Id == accession.FondsId).Select(f => f.Code).First();
            var catalog = _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == registration.Id)
                .Select(i => new CatalogEntry(i.Code, i.OrderNo, i.AccessMode, i.PageCount)).ToList();
            var catalogByCode = catalog.GroupBy(i => i.Code, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var expectedType = registration.CatalogType == SubmissionConst.CATALOG_TYPE_DOCUMENT ? PackageConst.SIP_TAILIEU : PackageConst.SIP_HOSO;
            var context = _archiveImportService.BuildPackageReadContext(fondsCode, true, registration.Code);
            var packages = _khoDbContext.AccessionPackages
                .Where(p => parameters.PackageIds.Contains(p.Id) && p.Status == AccessionConst.PACKAGE_CHECKING)
                .OrderBy(p => p.SortOrder).ToList();

            for (var index = 0; index < packages.Count; index++)
            {
                var package = packages[index];
                var progressPercent = index * 100 / packages.Count;
                var progressText = String.Format(SubmissionConst.CHECK_PROGRESS_FORMAT, index, packages.Count);
                await progress.ReportAsync(progressPercent, progressText);
                await CheckOnePackageAsync(registration, accession, package, context, catalog, catalogByCode, expectedType, userId,
                    () => progress.ReportAsync(progressPercent, progressText));
            }

            var (_, submittedCount, missingCodes) = Reconcile(registration.Id, accession.Id);
            accession.DossierCount = submittedCount;
            accession.DocumentCount = _khoDbContext.ArchiveDossiers
                .Where(d => d.AccessionId == accession.Id && d.Status == ArchiveConst.STATUS_PENDING_APPROVAL)
                .Join(_khoDbContext.ArchiveDocuments, d => d.Id, doc => doc.DossierId, (d, doc) => doc.Id).Count();
            accession.FailedPackageCount = _khoDbContext.AccessionPackages.Count(p => p.AccessionId == accession.Id && p.Status == AccessionConst.PACKAGE_FAILED);
            accession.ModifiedBy = userId;
            accession.ModifiedDate = GetVietnamTime();
            var becameComplete = missingCodes.Count == 0 && registration.Status == SubmissionConst.REGISTRATION_STATUS_SUBMITTING;
            if (becameComplete)
            {
                // Đủ mục lục thì sang Chờ tiếp nhận kể cả còn gói lỗi chưa xoá
                AddHistory(registration.Id, registration.Status, SubmissionConst.REGISTRATION_STATUS_WAITING_RECEIVE, SubmissionConst.HISTORY_CATALOG_COMPLETE, userId);
                registration.Status = SubmissionConst.REGISTRATION_STATUS_WAITING_RECEIVE;
                registration.ModifiedBy = userId;
                registration.ModifiedDate = GetVietnamTime();
            }
            _khoDbContext.SaveChanges();

            var checkedPackages = _khoDbContext.AccessionPackages.Where(p => parameters.PackageIds.Contains(p.Id)).Select(p => p.Status).ToList();
            var result = new SubmissionPackageCheckResultDto
            {
                RegistrationId = registration.Id,
                PassedCount = checkedPackages.Count(s => s == AccessionConst.PACKAGE_PASSED),
                FailedCount = checkedPackages.Count(s => s == AccessionConst.PACKAGE_FAILED),
                MissingCount = missingCodes.Count,
                RegistrationStatus = registration.Status,
            };
            var reconcileText = missingCodes.Count > 0
                ? String.Format(SubmissionConst.RECONCILE_MISSING_FORMAT, missingCodes.Count)
                : SubmissionConst.RECONCILE_COMPLETE;
            await NotifyAgencyAsync(registration, NotificationConst.TYPE_SUBMISSION_PACKAGE_CHECKED,
                String.Format(SubmissionConst.CHECK_RESULT_FORMAT, result.PassedCount, result.FailedCount, reconcileText));
            if (becameComplete)
            {
                var agencyName = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => a.Name).First();
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_SUBMISSION_READY_TO_RECEIVE,
                    RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                    RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                    UserIds = FindUserIdsWithPermission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE),
                    IncludeAdmins = false,
                    SubjectName = registration.Code,
                    ErrorMessage = agencyName,
                });
            }
            return result;
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) mà còn gói Đang kiểm thì chốt các gói đó Lỗi, không để kẹt
        public void FailInterrupted(SubmissionPackageCheckParametersDto parameters, string message)
        {
            _logger.LogInformation($"{nameof(FailInterrupted)} registrationId={parameters.RegistrationId}, message={message}");
            var errorsJson = JsonSerializer.Serialize(new List<string> { message });
            var modifiedDate = GetVietnamTime();
            _khoDbContext.AccessionPackages
                .Where(p => parameters.PackageIds.Contains(p.Id) && p.Status == AccessionConst.PACKAGE_CHECKING)
                .ExecuteUpdate(s => s
                    .SetProperty(p => p.Status, AccessionConst.PACKAGE_FAILED)
                    .SetProperty(p => p.ErrorsJson, errorsJson)
                    .SetProperty(p => p.ModifiedDate, modifiedDate));
        }

        // Cơ quan nộp (hoặc viên chức khi nộp trực tiếp) tải tài liệu kèm theo một loại; sửa được tới khi Đã trình
        public async Task UploadAttachments(int registrationId, UploadSubmissionAttachmentDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(UploadAttachments)} registrationId={registrationId}, kind={dto.Kind}, fileCount={dto.Files.Count}, userId={currentUserId}");
            var registration = GetWritableRegistration(registrationId);
            CheckAttachmentEditable(registration);
            if (!SubmissionConst.ATTACHMENT_KIND_NAMES.ContainsKey(dto.Kind) || dto.Files.Count == 0
                || dto.Files.Any(f => f.Length == 0 || f.Length > ArchiveConst.MAX_UPLOAD_BYTES
                    || !SubmissionConst.ATTACHMENT_EXTENSIONS.Contains(Path.GetExtension(f.FileName).ToLowerInvariant())))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorAttachmentInvalid);
            }
            var now = GetVietnamTime();
            foreach (var file in dto.Files)
            {
                var fileName = StringUtils.Truncate(Path.GetFileName(file.FileName), SubmissionConst.FILE_NAME_MAX_LENGTH);
                var attachment = new SubmissionAttachment
                {
                    RegistrationId = registrationId,
                    Kind = dto.Kind,
                    FileName = fileName,
                    ObjectKey = String.Empty,
                    Size = file.Length,
                    CreatedBy = currentUserId,
                    CreatedDate = now,
                };
                _khoDbContext.SubmissionAttachments.Add(attachment);
                _khoDbContext.SaveChanges();
                attachment.ObjectKey = StringUtils.Truncate(String.Format(SubmissionConst.ATTACHMENT_KEY_FORMAT, registrationId, attachment.Id, fileName),
                    SubmissionConst.OBJECT_KEY_MAX_LENGTH);
                try
                {
                    await using var content = file.OpenReadStream();
                    await _fileStorageExternal.UploadPrivateAsync(content, attachment.ObjectKey, SubmissionConst.ATTACHMENT_MIME_TYPE);
                }
                catch
                {
                    // Tải lỗi: bỏ dòng vừa tạo để không còn dòng trỏ tới tệp không có
                    attachment.Deleted = true;
                    attachment.DeletedDate = now;
                    _khoDbContext.SaveChanges();
                    throw;
                }
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_ATTACHMENT, AuditLogConstants.ACTION_TYPE_CREATE,
                    String.Format(SubmissionConst.AUDIT_ATTACHMENT_UPLOAD_FORMAT, registration.Code, fileName), null,
                    new { attachment.Id, attachment.RegistrationId, attachment.Kind, attachment.FileName, attachment.Size });
                _khoDbContext.SaveChanges();
            }
        }

        // Tài liệu kèm theo của một đăng ký, theo loại rồi thời điểm tải
        public FindSubmissionAttachmentsDto FindAttachments(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindAttachments)} registrationId={registrationId}");
            var currentAgencyId = FindCurrentAgencyId();
            var registration = GetVisibleRegistration(registrationId, currentAgencyId);
            var items = (from a in _khoDbContext.SubmissionAttachments
                         join u in _khoDbContext.Users on a.CreatedBy equals u.Id into users
                         from u in users.DefaultIfEmpty()
                         where a.RegistrationId == registrationId
                         orderby a.Kind, a.Id
                         select new ViewSubmissionAttachmentDto
                         {
                             Id = a.Id,
                             Kind = a.Kind,
                             FileName = a.FileName,
                             Size = a.Size,
                             CreatedByName = u != null ? u.FullName : null,
                             CreatedDate = a.CreatedDate,
                         }).ToList();
            foreach (var item in items)
            {
                item.KindName = SubmissionConst.ATTACHMENT_KIND_NAMES.GetValueOrDefault(item.Kind, String.Empty);
            }
            return new FindSubmissionAttachmentsDto
            {
                CanEdit = CanActFor(registration, currentAgencyId) && SubmissionConst.ATTACHMENT_EDIT_STATUSES.Contains(registration.Status),
                Items = items,
            };
        }

        // Link tải tạm của một tài liệu kèm theo
        public string FindAttachmentUrl(int id)
        {
            _logger.LogInformation($"{nameof(FindAttachmentUrl)} id={id}");
            var attachment = _khoDbContext.SubmissionAttachments.FirstOrDefault(a => a.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotFound);
            GetVisibleRegistration(attachment.RegistrationId, FindCurrentAgencyId());
            return _fileStorageExternal.GetTemporaryUrl(attachment.ObjectKey, attachment.FileName, TimeSpan.FromMinutes(SubmissionConst.ATTACHMENT_URL_MINUTES));
        }

        // Cơ quan nộp (hoặc viên chức khi nộp trực tiếp) xoá một tài liệu kèm theo khi đăng ký chưa trình
        public async Task DeleteAttachment(int id)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(DeleteAttachment)} id={id}, userId={currentUserId}");
            var attachment = _khoDbContext.SubmissionAttachments.FirstOrDefault(a => a.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotFound);
            var registration = GetWritableRegistration(attachment.RegistrationId);
            CheckAttachmentEditable(registration);
            attachment.Deleted = true;
            attachment.DeletedBy = currentUserId;
            attachment.DeletedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_ATTACHMENT, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(SubmissionConst.AUDIT_ATTACHMENT_DELETE_FORMAT, registration.Code, attachment.FileName),
                new { attachment.Id, attachment.RegistrationId, attachment.Kind, attachment.FileName }, null);
            _khoDbContext.SaveChanges();
            await DeleteObjectQuietlyAsync(attachment.ObjectKey);
        }

        private sealed record CatalogEntry(string Code, int OrderNo, string? AccessMode, int? PageCount);

        // Kiểm một ZIP (một hoặc nhiều thư mục gói) rồi chốt: Hợp lệ thì tách PDF và ghi hồ sơ Chờ duyệt, Lỗi thì ghi lỗi
        private async Task CheckOnePackageAsync(SubmissionRegistration registration, Accession accession, AccessionPackage package, ArchivePackageReadContext context,
            List<CatalogEntry> catalog, Dictionary<string, CatalogEntry> catalogByCode, int expectedType, string? userId, Func<Task> heartbeat)
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var reads = new List<ArchivePackageReadResult>();
            var tempPath = Path.GetTempFileName();
            try
            {
                await using (var destination = File.Create(tempPath))
                {
                    await _fileStorageExternal.DownloadToAsync(package.ObjectKey, destination);
                }
                using var zip = ZipFile.OpenRead(tempPath);
                var entries = _archiveImportService.IndexZipEntries(zip);
                var roots = _archiveImportService.FindPackageRoots(entries);
                if (roots.Count == 0)
                {
                    errors.Add(AccessionConst.METS_MISSING);
                }
                // Mã hồ sơ đã ở gói Hợp lệ khác của đăng ký (kể cả gói vừa chốt trước trong cùng tác vụ)
                var submitted = (from d in _khoDbContext.ArchiveDossiers
                                 join p in _khoDbContext.AccessionPackages on d.AccessionPackageId equals p.Id
                                 where d.AccessionId == accession.Id && d.Status == ArchiveConst.STATUS_PENDING_APPROVAL
                                 select new { d.FileCode, p.SortOrder })
                    .AsEnumerable()
                    .GroupBy(x => x.FileCode, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().SortOrder, StringComparer.OrdinalIgnoreCase);
                var codesInZip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var hasManyRoots = roots.Count > 1;
                foreach (var root in roots)
                {
                    var read = _archiveImportService.ReadPackageAt(entries, root, context);
                    var folder = root.Contains('/') ? root[..root.IndexOf('/')] : package.FileName;
                    var label = read.FileCode ?? folder;
                    var readErrors = read.Errors;
                    var readWarnings = read.Warnings;
                    CheckAgainstCatalog(read, package, catalogByCode, expectedType, submitted, codesInZip, readErrors, readWarnings);
                    await CheckSignaturesAsync(read, entries, readErrors, readWarnings, heartbeat);
                    errors.AddRange(readErrors.Select(e => hasManyRoots ? String.Format(SubmissionConst.PACKAGE_FOLDER_FORMAT, label, e) : e));
                    warnings.AddRange(readWarnings.Select(w => hasManyRoots ? String.Format(SubmissionConst.PACKAGE_FOLDER_FORMAT, label, w) : w));
                    reads.Add(read);
                }
                if (package.FromNo != null && package.ToNo != null)
                {
                    var missingInRange = catalog.Where(i => i.OrderNo >= package.FromNo && i.OrderNo <= package.ToNo && !codesInZip.Contains(i.Code))
                        .OrderBy(i => i.OrderNo).Select(i => i.Code).ToList();
                    if (missingInRange.Count > 0)
                    {
                        errors.Add(String.Format(SubmissionConst.PACKAGE_RANGE_MISSING_FORMAT, missingInRange.Count, package.FromNo, package.ToNo,
                            String.Join(", ", missingInRange.Take(SubmissionConst.RANGE_MISSING_CODES_SHOWN))));
                    }
                }
                if (errors.Count == 0)
                {
                    foreach (var read in reads)
                    {
                        var fileCode = read.FileCode!;
                        await _archiveImportService.UploadPackagePdfsAsync(entries, read,
                            docId => String.Format(SubmissionConst.SUBMISSION_FILE_KEY_FORMAT, registration.Id, fileCode, docId), heartbeat);
                    }
                }
            }
            catch (InvalidDataException ex)
            {
                _logger.LogWarning(ex, $"{nameof(CheckOnePackageAsync)} packageId={package.Id}");
                errors.Add(AccessionConst.ZIP_INVALID);
            }
            finally
            {
                File.Delete(tempPath);
            }

            var now = GetVietnamTime();
            package.DossierCount = reads.Count;
            package.DocumentCount = reads.Sum(r => r.Documents.Count);
            package.WarningsJson = warnings.Count > 0 ? JsonSerializer.Serialize(warnings) : null;
            package.ModifiedBy = userId;
            package.ModifiedDate = now;
            if (errors.Count > 0)
            {
                if (errors.Count > AccessionConst.MAX_ERRORS_PER_PACKAGE)
                {
                    var more = errors.Count - AccessionConst.MAX_ERRORS_PER_PACKAGE;
                    errors = errors.Take(AccessionConst.MAX_ERRORS_PER_PACKAGE).ToList();
                    errors.Add(String.Format(AccessionConst.MORE_ERRORS_FORMAT, more));
                }
                package.Status = AccessionConst.PACKAGE_FAILED;
                package.ErrorsJson = JsonSerializer.Serialize(errors);
                _khoDbContext.SaveChanges();
                return;
            }

            var fileCodes = reads.Select(r => r.FileCode!).ToList();
            var activeByFileCode = _khoDbContext.ArchiveDossiers
                .Where(d => d.Status == ArchiveConst.STATUS_ACTIVE && fileCodes.Contains(d.FileCode))
                .Select(d => new { d.Id, d.FileCode })
                .AsEnumerable()
                .GroupBy(d => d.FileCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            var items = reads.Select(read =>
            {
                var fileCode = read.FileCode!;
                // Trùng mã hồ sơ đang lưu vẫn nhận, ghi DuplicateOfId để bước xử lý nghiệp vụ quyết
                return new ArchivePackageWriteItem(read, package, ArchiveConst.STATUS_PENDING_APPROVAL,
                    activeByFileCode.TryGetValue(fileCode, out var activeId) ? activeId : null,
                    docId => String.Format(SubmissionConst.SUBMISSION_FILE_KEY_FORMAT, registration.Id, fileCode, docId));
            }).ToList();
            // Lý do transaction: hồ sơ, văn bản, dữ liệu trường, sự kiện PREMIS và trạng thái gói phải cùng lưu hoặc cùng bỏ
            using var transaction = _khoDbContext.Database.BeginTransaction();
            try
            {
                _archiveImportService.WriteDossiersFromPackages(accession, context, items, userId, now);
                package.Status = AccessionConst.PACKAGE_PASSED;
                package.ErrorsJson = null;
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(CheckOnePackageAsync)} write packageId={package.Id}");
                transaction.Rollback();
                _khoDbContext.ChangeTracker.Clear();
                // Ghi DB lỗi: bỏ PDF đã tách (ngoài transaction); tác vụ thử lại kiểm lại gói này
                foreach (var fileCode in fileCodes)
                {
                    await _fileStorageExternal.DeleteByPrefixAsync(String.Format(SubmissionConst.SUBMISSION_FILE_PREFIX_FORMAT, registration.Id, fileCode));
                }
                throw;
            }
        }

        // Đối chiếu một gói con với mục lục đã đồng ý và khoảng số đã khai; cảnh báo chế độ sử dụng / số trang lệch mục lục
        private static void CheckAgainstCatalog(ArchivePackageReadResult read, AccessionPackage package, Dictionary<string, CatalogEntry> catalogByCode, int expectedType,
            Dictionary<string, int> submitted, HashSet<string> codesInZip, List<string> errors, List<string> warnings)
        {
            if (read.PackageType != expectedType && read.Errors.Count == 0)
            {
                var catalogType = expectedType == PackageConst.SIP_TAILIEU ? SubmissionConst.CATALOG_TYPE_DOCUMENT : SubmissionConst.CATALOG_TYPE_DOSSIER;
                errors.Add(String.Format(SubmissionConst.PACKAGE_TYPE_MISMATCH_FORMAT,
                    SubmissionConst.CATALOG_TYPE_NAMES.GetValueOrDefault(catalogType, String.Empty).ToLowerInvariant(), PackageConst.PACKAGE_TYPE_CODES[expectedType]));
            }
            if (String.IsNullOrEmpty(read.FileCode))
            {
                return;
            }
            if (!catalogByCode.TryGetValue(read.FileCode, out var item))
            {
                errors.Add(String.Format(SubmissionConst.PACKAGE_CODE_NOT_IN_CATALOG_FORMAT, read.FileCode));
                return;
            }
            if (!codesInZip.Add(read.FileCode))
            {
                errors.Add(String.Format(SubmissionConst.PACKAGE_CODE_DUPLICATE_IN_ZIP_FORMAT, read.FileCode));
            }
            if (submitted.TryGetValue(read.FileCode, out var sortOrder))
            {
                errors.Add(String.Format(SubmissionConst.PACKAGE_CODE_ALREADY_SUBMITTED_FORMAT, read.FileCode, sortOrder));
            }
            if (package.FromNo != null && package.ToNo != null && (item.OrderNo < package.FromNo || item.OrderNo > package.ToNo))
            {
                errors.Add(String.Format(SubmissionConst.PACKAGE_CODE_OUT_OF_RANGE_FORMAT, read.FileCode, item.OrderNo, package.FromNo, package.ToNo));
            }
            var mode = read.DossierValues.GetValueOrDefault(ArchiveConst.ELEMENT_MODE, String.Empty);
            if (mode.Length > 0 && !String.IsNullOrEmpty(item.AccessMode) && mode != item.AccessMode)
            {
                warnings.Add(String.Format(SubmissionConst.PACKAGE_ACCESS_MODE_DIFF_FORMAT, read.FileCode, mode, item.AccessMode));
            }
            if (item.PageCount != null && int.TryParse(read.DossierValues.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE), out var pages) && pages != item.PageCount)
            {
                warnings.Add(String.Format(SubmissionConst.PACKAGE_PAGE_COUNT_DIFF_FORMAT, read.FileCode, pages, item.PageCount));
            }
        }

        // Kiểm chữ ký số từng PDF trực tuyến, mọi chữ ký: không hợp lệ là lỗi; chưa ký / chưa xác định được là cảnh báo
        private async Task CheckSignaturesAsync(ArchivePackageReadResult read, Dictionary<string, ZipArchiveEntry> entries, List<string> errors, List<string> warnings,
            Func<Task> heartbeat)
        {
            foreach (var document in read.Documents)
            {
                if (!entries.TryGetValue(document.PdfEntryPath, out var entry))
                {
                    continue;
                }
                List<SignatureReportDto> reports;
                try
                {
                    using var stream = entry.Open();
                    using var memory = new MemoryStream();
                    await stream.CopyToAsync(memory);
                    reports = await _signatureValidatorExternal.ValidateAsync(memory.ToArray(), true, false, CancellationToken.None);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, $"{nameof(CheckSignaturesAsync)} docId={document.DocId}");
                    errors.Add(String.Format(SubmissionConst.SIGNATURE_UNREADABLE_FORMAT, document.DocId));
                    continue;
                }
                if (reports.Count == 0)
                {
                    warnings.Add(String.Format(SubmissionConst.SIGNATURE_MISSING_FORMAT, document.DocId));
                }
                else if (reports.Any(r => r.Conclusion == SignatureValidationConst.CONCLUSION_INVALID))
                {
                    errors.Add(String.Format(SubmissionConst.SIGNATURE_INVALID_FORMAT, document.DocId, ConditionMessages(reports, SignatureValidationConst.STATUS_FAIL)));
                }
                else if (reports.Any(r => r.Conclusion == SignatureValidationConst.CONCLUSION_UNKNOWN))
                {
                    warnings.Add(String.Format(SubmissionConst.SIGNATURE_UNKNOWN_FORMAT, document.DocId, ConditionMessages(reports, SignatureValidationConst.STATUS_UNKNOWN)));
                }
                await heartbeat();
            }
        }

        // Câu của các điều kiện có trạng thái cho trước, không lặp
        private static string ConditionMessages(List<SignatureReportDto> reports, int status)
        {
            return String.Join(SubmissionConst.MESSAGE_SEPARATOR, reports.SelectMany(r => r.Conditions).Where(c => c.Status == status).Select(c => c.Message).Distinct());
        }

        // Khoảng từ – đến: khai đủ cả hai hoặc bỏ trống cả hai, Từ ≤ Đến, trong số thứ tự mục lục, không chồng gói Đang kiểm / Hợp lệ
        // khác của đăng ký và không chồng nhau trong cùng lượt tải
        private void CheckRanges(int registrationId, int? accessionId, List<PackageRangeDto> ranges)
        {
            var orderNos = _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == registrationId).Select(i => i.OrderNo).ToList();
            var maxOrderNo = orderNos.Count > 0 ? orderNos.Max() : 0;
            var taken = _khoDbContext.AccessionPackages
                .Where(p => p.AccessionId == accessionId && p.FromNo != null && p.ToNo != null
                    && (p.Status == AccessionConst.PACKAGE_CHECKING || p.Status == AccessionConst.PACKAGE_PASSED))
                .Select(p => new { From = p.FromNo!.Value, To = p.ToNo!.Value }).ToList()
                .Select(p => (p.From, p.To)).ToList();
            foreach (var range in ranges)
            {
                if (range.FromNo == null && range.ToNo == null)
                {
                    continue;
                }
                if (range.FromNo == null || range.ToNo == null || range.FromNo < 1 || range.FromNo > range.ToNo || range.ToNo > maxOrderNo)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageRangeInvalid);
                }
                if (taken.Any(t => range.FromNo <= t.To && t.From <= range.ToNo))
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageRangeInvalid);
                }
                taken.Add((range.FromNo.Value, range.ToNo.Value));
            }
        }

        // Số dòng mục lục, số hồ sơ đã nộp hợp lệ (Chờ duyệt) và các mã mục lục chưa nộp, theo thứ tự mục lục
        private (int CatalogCount, int SubmittedCount, List<string> MissingCodes) Reconcile(int registrationId, int? accessionId)
        {
            var catalog = _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == registrationId).OrderBy(i => i.OrderNo).Select(i => i.Code).ToList();
            var submitted = _khoDbContext.ArchiveDossiers.Where(d => d.AccessionId == accessionId && d.Status == ArchiveConst.STATUS_PENDING_APPROVAL)
                .Select(d => d.FileCode).ToList().ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = catalog.Where(c => !submitted.Contains(c)).ToList();
            return (catalog.Count, catalog.Count - missing.Count, missing);
        }

        private void CheckAttachmentEditable(SubmissionRegistration registration)
        {
            if (registration.Status >= SubmissionConst.REGISTRATION_STATUS_PROPOSED)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorAttachmentLocked);
            }
            if (!SubmissionConst.ATTACHMENT_EDIT_STATUSES.Contains(registration.Status))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorPackageNotAllowed);
            }
        }

        private int? FindCurrentAgencyId()
        {
            var currentUserId = getCurrentUserId();
            return _khoDbContext.AgencyUsers.Where(au => au.UserId == currentUserId).Select(au => (int?)au.AgencyId).FirstOrDefault();
        }

        // Đăng ký của cơ quan nộp mà người gọi thuộc về (cơ quan Đang hoạt động), để ghi
        private SubmissionRegistration GetOwnRegistration(int registrationId)
        {
            var agencyId = FindCurrentAgencyId();
            var agency = agencyId == null ? null : _khoDbContext.Agencies.FirstOrDefault(a => a.Id == agencyId);
            if (agency == null || agency.Status != AgencyConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorAgencyNotActive);
            }
            return _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == registrationId && r.AgencyId == agency.Id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
        }

        // Đăng ký để ghi gói / tài liệu kèm theo: tài khoản cơ quan nộp ghi đăng ký của cơ quan mình; viên chức có Receive ghi hộ đăng ký
        // đã gửi khi cách thức nộp Trực tiếp, đăng ký Trực tuyến thì từ chối (TT05 Đ22.2c)
        private SubmissionRegistration GetWritableRegistration(int registrationId)
        {
            if (FindCurrentAgencyId() != null || !_permissionService.HasAnyPermission(getCurrentUserId(), ReceivePermissions))
            {
                return GetOwnRegistration(registrationId);
            }
            var registration = _khoDbContext.SubmissionRegistrations
                .FirstOrDefault(r => r.Id == registrationId && r.Status != SubmissionConst.REGISTRATION_STATUS_DRAFT)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (registration.SubmitMethod != SubmissionConst.SUBMIT_METHOD_DIRECT)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorDirectOnly);
            }
            return registration;
        }

        // Người gọi ghi được gói / tài liệu kèm theo của đăng ký: cơ quan của đăng ký, hoặc viên chức có Receive khi nộp trực tiếp
        private bool CanActFor(SubmissionRegistration registration, int? currentAgencyId)
        {
            return currentAgencyId != null
                ? currentAgencyId == registration.AgencyId
                : registration.SubmitMethod == SubmissionConst.SUBMIT_METHOD_DIRECT && _permissionService.HasAnyPermission(getCurrentUserId(), ReceivePermissions);
        }

        // Cơ quan nộp xem đăng ký của mình; viên chức (xem / xét / tiếp nhận) xem đăng ký đã gửi
        private SubmissionRegistration GetVisibleRegistration(int registrationId, int? currentAgencyId)
        {
            var registration = _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == registrationId);
            // SuperAdmin thấy mọi đăng ký, kể cả Nháp
            var visible = registration != null && (currentAgencyId != null
                ? registration.AgencyId == currentAgencyId
                : _permissionService.IsSuperAdmin(getCurrentUserId())
                    || (registration.Status != SubmissionConst.REGISTRATION_STATUS_DRAFT && _permissionService.HasAnyPermission(getCurrentUserId(), ViewPermissions)));
            return visible ? registration! : throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
        }

        private void AddHistory(int registrationId, int fromStatus, int toStatus, string note, string? userId)
        {
            _khoDbContext.SubmissionStatusHistories.Add(new SubmissionStatusHistory
            {
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registrationId,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                Note = note,
                CreatedBy = userId,
                CreatedDate = GetVietnamTime(),
            });
        }

        // Người được cấp một key (kể cả qua key cha), không gồm SuperAdmin
        private List<string> FindUserIdsWithPermission(string permissionKey)
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in _khoDbContext.Roles
                          join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(permissionKey))
                .Select(g => g.Key)
                .ToList();
            return (from ur in _khoDbContext.UserRoles
                    join u in _khoDbContext.Users on ur.UserId equals u.Id
                    where roleIds.Contains(ur.RoleId) && !u.Deleted
                    select ur.UserId).Distinct().ToList();
        }

        // Báo mọi tài khoản còn hoạt động của cơ quan nộp
        private async Task NotifyAgencyAsync(SubmissionRegistration registration, string type, string? message)
        {
            var userIds = (from au in _khoDbContext.AgencyUsers
                           join u in _khoDbContext.Users on au.UserId equals u.Id
                           where au.AgencyId == registration.AgencyId && !u.Deleted
                           select au.UserId).ToList();
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = userIds,
                IncludeAdmins = false,
                SubjectName = registration.Code,
                ErrorMessage = message,
            });
        }

        private static List<string> ParseMessages(string? json)
        {
            return String.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize<List<string>>(json) ?? new();
        }

        private async Task DeleteObjectQuietlyAsync(string objectKey)
        {
            try
            {
                await _fileStorageExternal.DeleteAsync(objectKey);
            }
            catch (Exception ex)
            {
                // Tệp mồ côi trên kho tệp không làm hỏng thao tác đã lưu
                _logger.LogWarning(ex, $"{nameof(DeleteObjectQuietlyAsync)} objectKey={objectKey}");
            }
        }
    }
}
