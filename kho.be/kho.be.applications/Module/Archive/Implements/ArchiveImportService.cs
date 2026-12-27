using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

namespace kho.be.applications.Module.Archive.Implements
{
    public class ArchiveImportService : BaseService, IArchiveImportService
    {
        private static readonly XNamespace MetsNamespace = PackageBuildConst.METS_NAMESPACE;
        private static readonly XNamespace XlinkNamespace = PackageBuildConst.XLINK_NAMESPACE;
        private static readonly XNamespace CsipNamespace = ArchiveConst.CSIP_NAMESPACE;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IArchiveAipService _archiveAipService;
        private readonly IArchiveDossierService _archiveDossierService;
        private readonly INotificationService _notificationService;
        private readonly ISearchIndexService _searchIndexService;

        public ArchiveImportService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveImportService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, IBackgroundTaskService backgroundTaskService, IPackageConfigService packageConfigService,
            IPreservationEventService preservationEventService, IArchiveAipService archiveAipService, IArchiveDossierService archiveDossierService,
            INotificationService notificationService, ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _backgroundTaskService = backgroundTaskService;
            _packageConfigService = packageConfigService;
            _preservationEventService = preservationEventService;
            _archiveAipService = archiveAipService;
            _archiveDossierService = archiveDossierService;
            _notificationService = notificationService;
            _searchIndexService = searchIndexService;
        }

        // Nhận ZIP của một lần nộp, tải lên MinIO rồi đưa vào tác vụ nền đọc / kiểm; gửi lại cùng RequestId trả lần nộp cũ
        public async Task<CreateArchiveImportResultDto> Create(CreateArchiveImportDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Create)} fondsId={dto.FondsId}, agencyId={dto.AgencyId}, fileCount={dto.Files.Count}, requestId={dto.RequestId}, userId={currentUserId}");
            var existing = _khoDbContext.Accessions.IgnoreQueryFilters().Where(a => a.RequestId == dto.RequestId)
                .Select(a => new CreateArchiveImportResultDto { AccessionId = a.Id, BackgroundTaskId = a.BackgroundTaskId })
                .FirstOrDefault();
            if (existing != null)
            {
                return existing;
            }
            if (dto.Files.Count == 0 || dto.Files.Any(f => !string.Equals(Path.GetExtension(f.FileName), ArchiveConst.ZIP_EXTENSION, StringComparison.OrdinalIgnoreCase)))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorZipOnly);
            }
            var totalSize = dto.Files.Sum(f => f.Length);
            if (totalSize > ArchiveConst.MAX_UPLOAD_BYTES)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorUploadTooLarge);
            }
            var fonds = _khoDbContext.Fonds.FirstOrDefault(f => f.Id == dto.FondsId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsNotFound);
            if (fonds.Status != FondsConst.STATUS_OPEN)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsClosedForImport);
            }
            var agency = _khoDbContext.Agencies.FirstOrDefault(a => a.Id == dto.AgencyId)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyNotFound);
            if (agency.Status != AgencyConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyInactive);
            }
            // Sưu tập không có cơ quan hình thành thì nhận cơ quan nào cũng được
            if (fonds.AgencyId != null && fonds.AgencyId != dto.AgencyId)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFondsAgencyMismatch);
            }
            // Báo bận trước khi tạo gì: một lần nạp chạy một lúc để hai lần song song không cùng thấy "chưa trùng"
            var runningTaskId = _khoDbContext.BackgroundTasks.Where(t => t.ExclusiveKey == ArchiveConst.IMPORT_EXCLUSIVE_KEY).Select(t => (int?)t.Id).FirstOrDefault();
            if (runningTaskId != null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning, String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningTaskId));
            }

            var accession = new Accession
            {
                FondsId = fonds.Id,
                AgencyId = agency.Id,
                RequestId = dto.RequestId,
                Status = AccessionConst.STATUS_PROCESSING,
                PackageCount = dto.Files.Count,
                TotalSize = totalSize,
            };
            _khoDbContext.Accessions.Add(accession);
            _khoDbContext.SaveChanges();
            var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var uploads = dto.Files.Select((file, index) =>
            {
                var fileName = Path.GetFileName(file.FileName);
                var objectKey = String.Format(ArchiveConst.ACCESSION_ZIP_KEY_FORMAT, accession.Id, fileName);
                // Hai tệp cùng tên trong một lần tải: thêm số thứ tự để không ghi đè nhau trên MinIO
                if (!usedKeys.Add(objectKey))
                {
                    objectKey = String.Format(ArchiveConst.ACCESSION_ZIP_KEY_FORMAT, accession.Id, $"{index + 1}_{fileName}");
                    usedKeys.Add(objectKey);
                }
                return (File: file, Package: new AccessionPackage
                {
                    AccessionId = accession.Id,
                    FileName = StringUtils.Truncate(fileName, ArchiveConst.FILE_NAME_MAX_LENGTH),
                    ObjectKey = objectKey,
                    Size = file.Length,
                    SortOrder = index + 1,
                    Status = AccessionConst.PACKAGE_PENDING,
                });
            }).ToList();
            _khoDbContext.AccessionPackages.AddRange(uploads.Select(u => u.Package));
            AddAuditLog(AuditLogConstants.ACTION_ARCHIVE_IMPORT, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(ArchiveConst.AUDIT_IMPORT_FORMAT, fonds.Code, dto.Files.Count), null,
                new { accession.Id, accession.FondsId, accession.AgencyId, Files = uploads.Select(u => u.Package.FileName).ToList() });
            _khoDbContext.SaveChanges();

            // Tải lỗi hoặc không đưa được vào tác vụ nền: chốt Lỗi và xoá ZIP đã tải, không để lần nộp kẹt Đang xử lý hay ZIP mồ côi
            try
            {
                foreach (var upload in uploads)
                {
                    await using var content = upload.File.OpenReadStream();
                    await _fileStorageExternal.UploadPrivateAsync(content, upload.Package.ObjectKey, PackageBuildConst.ZIP_MIME_TYPE);
                }
                accession.BackgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_ARCHIVE_IMPORT, ArchiveConst.REF_TYPE_ACCESSION,
                    accession.Id.ToString(CultureInfo.InvariantCulture), dto.RequestId, new ArchiveImportTaskParametersDto { AccessionId = accession.Id },
                    ArchiveConst.IMPORT_EXCLUSIVE_KEY);
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Create)} accessionId={accession.Id}");
                _khoDbContext.Accessions.Where(a => a.Id == accession.Id)
                    .ExecuteUpdate(s => s.SetProperty(a => a.Status, AccessionConst.STATUS_FAILED));
                try
                {
                    await _fileStorageExternal.DeleteByPrefixAsync(String.Format(ArchiveConst.ACCESSION_PREFIX_FORMAT, accession.Id));
                }
                catch (Exception deleteEx)
                {
                    _logger.LogError(deleteEx, $"{nameof(Create)} delete accessionId={accession.Id}");
                }
                throw;
            }
            return new CreateArchiveImportResultDto { AccessionId = accession.Id, BackgroundTaskId = accession.BackgroundTaskId };
        }

        // Trạng thái lần nộp và kết quả theo từng ZIP (lỗi, cảnh báo); chưa chạy xong thì trả danh sách ZIP đang chờ
        public FindArchiveImportByIdDto FindById(int accessionId)
        {
            _logger.LogInformation($"{nameof(FindById)} accessionId={accessionId}");
            var item = (from a in _khoDbContext.Accessions
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on a.FondsId equals f.Id
                        join g in _khoDbContext.Agencies.IgnoreQueryFilters() on a.AgencyId equals g.Id
                        join u in _khoDbContext.Users on a.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where a.Id == accessionId && !a.Deleted
                        select new { Accession = a, FondsCode = f.Code, FondsName = f.Name, AgencyName = g.Name, CreatedByName = u != null ? u.FullName : null })
                       .FirstOrDefault()
                       ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorAccessionNotFound);
            var accession = item.Accession;
            var packages = accession.ResultJson != null
                ? JsonSerializer.Deserialize<ArchiveImportResultDto>(accession.ResultJson)!.Packages
                : _khoDbContext.AccessionPackages.Where(p => p.AccessionId == accessionId).OrderBy(p => p.SortOrder)
                    .Select(p => new ArchiveImportPackageResultDto { AccessionPackageId = p.Id, FileName = p.FileName, Status = p.Status, DossierId = p.DossierId })
                    .ToList();
            return new FindArchiveImportByIdDto
            {
                Id = accession.Id,
                FondsId = accession.FondsId,
                FondsCode = item.FondsCode,
                FondsName = item.FondsName,
                AgencyId = accession.AgencyId,
                AgencyName = item.AgencyName,
                AccessionNo = accession.AccessionNo,
                Status = accession.Status,
                StatusName = AccessionConst.STATUS_NAMES.GetValueOrDefault(accession.Status, String.Empty),
                BackgroundTaskId = accession.BackgroundTaskId,
                PackageCount = accession.PackageCount,
                DossierCount = accession.DossierCount,
                DocumentCount = accession.DocumentCount,
                PendingDuplicateCount = accession.PendingDuplicateCount,
                SkippedCount = accession.SkippedCount,
                FailedPackageCount = accession.FailedPackageCount,
                TotalSize = accession.TotalSize,
                CreatedByName = item.CreatedByName,
                CreatedDate = accession.CreatedDate,
                Packages = packages,
            };
        }

        // Các lần nộp của phông (tab Các lần nộp), chỉ lần đã được cấp số; mới nhất trước
        public List<GetListAccessionByFondsDto> FindByFonds(int fondsId)
        {
            _logger.LogInformation($"{nameof(FindByFonds)} fondsId={fondsId}");
            var items = (from a in _khoDbContext.Accessions
                         join g in _khoDbContext.Agencies.IgnoreQueryFilters() on a.AgencyId equals g.Id
                         join u in _khoDbContext.Users on a.CreatedBy equals u.Id into users
                         from u in users.DefaultIfEmpty()
                         where a.FondsId == fondsId && a.AccessionNo != null && !a.Deleted
                         orderby a.CreatedDate descending, a.Id descending
                         select new GetListAccessionByFondsDto
                         {
                             Id = a.Id,
                             AccessionNo = a.AccessionNo,
                             CreatedDate = a.CreatedDate,
                             AgencyId = a.AgencyId,
                             AgencyName = g.Name,
                             DossierCount = a.DossierCount,
                             DocumentCount = a.DocumentCount,
                             Status = a.Status,
                             CreatedByName = u != null ? u.FullName : null,
                         }).ToList();
            foreach (var item in items)
            {
                item.StatusName = AccessionConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
            }
            return items;
        }

        // Xoá mềm lần nộp lỗi và mọi tệp của nó trên MinIO; lần nộp có hồ sơ vào kho không xoá được
        public async Task Delete(int accessionId)
        {
            _logger.LogInformation($"{nameof(Delete)} accessionId={accessionId}");
            var accession = _khoDbContext.Accessions.FirstOrDefault(a => a.Id == accessionId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorAccessionNotFound);
            if (accession.Status != AccessionConst.STATUS_FAILED)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorAccessionNotDeletable);
            }
            accession.Deleted = true;
            foreach (var package in _khoDbContext.AccessionPackages.Where(p => p.AccessionId == accessionId).ToList())
            {
                package.Deleted = true;
            }
            AddAuditLog(AuditLogConstants.ACTION_ARCHIVE_ACCESSION_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, accessionId.ToString(CultureInfo.InvariantCulture),
                new { accession.Id, accession.FondsId, accession.AgencyId, accession.PackageCount }, null);
            _khoDbContext.SaveChanges();
            await _fileStorageExternal.DeleteByPrefixAsync(String.Format(ArchiveConst.ACCESSION_PREFIX_FORMAT, accessionId));
        }

        // Đọc / kiểm từng ZIP, ghi hồ sơ đạt vào kho trong một transaction cùng lần chốt tác vụ Thành công, rồi dựng AIP từng hồ sơ.
        // Chạy lại được: lần trước chưa ghi DB thì dọn PDF đã tách và làm lại từ đầu; đã ghi DB thì chỉ dựng AIP còn thiếu
        public async Task<ArchiveImportResultDto> ImportFromJob(int accessionId, int backgroundTaskId, string? userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportFromJob)} accessionId={accessionId}, backgroundTaskId={backgroundTaskId}, userId={userId}");
            var accession = _khoDbContext.Accessions.FirstOrDefault(a => a.Id == accessionId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorAccessionNotFound);
            if (accession.Status == AccessionConst.STATUS_FAILED)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, AccessionConst.ALL_FAILED_MESSAGE);
            }
            if (accession.Status == AccessionConst.STATUS_SUCCEEDED)
            {
                var doneResult = JsonSerializer.Deserialize<ArchiveImportResultDto>(accession.ResultJson!)!;
                _backgroundTaskService.SucceedInTransaction(backgroundTaskId, doneResult);
                var outdatedIds = _khoDbContext.ArchiveDossiers
                    .Where(d => d.AccessionId == accessionId && d.Status == ArchiveConst.STATUS_ACTIVE && d.AipOutdated)
                    .Select(d => d.Id).ToList();
                await BuildAipsAfterImportAsync(accession, doneResult, outdatedIds, [], userId);
                return doneResult;
            }
            await _fileStorageExternal.DeleteByPrefixAsync(String.Format(ArchiveConst.ACCESSION_FILES_PREFIX_FORMAT, accessionId));

            var fondsCode = _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => f.Id == accession.FondsId).Select(f => f.Code).First();
            var context = BuildPackageReadContext(fondsCode, false);

            var packages = _khoDbContext.AccessionPackages.Where(p => p.AccessionId == accessionId).OrderBy(p => p.SortOrder).ToList();
            var reads = new List<(AccessionPackage Package, ArchivePackageReadResult? Read, ArchiveImportPackageResultDto Result)>();
            var acceptedFileCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < packages.Count; index++)
            {
                var package = packages[index];
                var progressPercent = index * 100 / packages.Count;
                var progressText = String.Format(AccessionConst.PROGRESS_FORMAT, index, packages.Count);
                await progress.ReportAsync(progressPercent, progressText);
                var packageResult = new ArchiveImportPackageResultDto { AccessionPackageId = package.Id, FileName = package.FileName };
                ArchivePackageReadResult? read = null;
                var tempPath = Path.GetTempFileName();
                try
                {
                    await using (var destination = File.Create(tempPath))
                    {
                        await _fileStorageExternal.DownloadToAsync(package.ObjectKey, destination);
                    }
                    using var zip = ZipFile.OpenRead(tempPath);
                    // Gói do kho tự đóng bọc một thư mục gốc: METS.xml nông nhất là gốc gói
                    var entries = IndexZipEntries(zip);
                    var rootMetsPath = entries.Keys
                        .Where(p => p == PackageBuildConst.METS_FILE_NAME || p.EndsWith($"/{PackageBuildConst.METS_FILE_NAME}", StringComparison.Ordinal))
                        .OrderBy(p => p.Count(c => c == '/'))
                        .FirstOrDefault();
                    if (rootMetsPath == null || rootMetsPath.Contains($"{PackageBuildConst.REPRESENTATIONS_FOLDER}/"))
                    {
                        read = new ArchivePackageReadResult();
                        read.Errors.Add(AccessionConst.METS_MISSING);
                    }
                    else
                    {
                        read = ReadPackageAt(entries, rootMetsPath, context);
                    }
                    packageResult.FileCode = read.FileCode;
                    packageResult.Errors = read.Errors;
                    packageResult.Warnings = read.Warnings;
                    packageResult.DocumentCount = read.Documents.Count;
                    if (!read.IsValid)
                    {
                        packageResult.Status = AccessionConst.PACKAGE_FAILED;
                    }
                    // Hai ZIP cùng mã hồ sơ trong một lần nộp: giữ ZIP đầu theo thứ tự tải, bỏ ZIP sau (TT05 Đ24.1a)
                    else if (acceptedFileCodes.TryGetValue(read.FileCode!, out var firstFileName))
                    {
                        packageResult.Status = AccessionConst.PACKAGE_SKIPPED_DUPLICATE;
                        packageResult.Warnings.Add(String.Format(AccessionConst.DUPLICATE_IN_ACCESSION_FORMAT, read.FileCode, firstFileName));
                    }
                    else
                    {
                        // Tách PDF ngay trong lượt đọc này để khỏi tải ZIP lần hai
                        var fileCode = read.FileCode;
                        await UploadPackagePdfsAsync(entries, read,
                            docId => String.Format(ArchiveConst.DOCUMENT_FILE_KEY_FORMAT, accessionId, fileCode, docId),
                            () => progress.ReportAsync(progressPercent, progressText));
                        acceptedFileCodes[read.FileCode!] = package.FileName;
                        packageResult.Status = AccessionConst.PACKAGE_PASSED;
                    }
                }
                catch (InvalidDataException ex)
                {
                    _logger.LogWarning(ex, $"{nameof(ImportFromJob)} accessionId={accessionId}, package={package.FileName}");
                    packageResult.Status = AccessionConst.PACKAGE_FAILED;
                    packageResult.Errors = [AccessionConst.ZIP_INVALID];
                }
                finally
                {
                    File.Delete(tempPath);
                }
                reads.Add((package, read, packageResult));
            }

            var result = new ArchiveImportResultDto { AccessionId = accessionId, Packages = reads.Select(r => r.Result).ToList() };
            var passed = reads.Where(r => r.Result.Status == AccessionConst.PACKAGE_PASSED).ToList();
            result.SkippedCount = reads.Count(r => r.Result.Status == AccessionConst.PACKAGE_SKIPPED_DUPLICATE);
            result.FailedPackageCount = reads.Count(r => r.Result.Status == AccessionConst.PACKAGE_FAILED);
            if (passed.Count == 0)
            {
                // Mọi ZIP lỗi: không cấp số lần nộp, không tính là lần nộp
                foreach (var read in reads)
                {
                    read.Package.Status = read.Result.Status;
                }
                accession.Status = AccessionConst.STATUS_FAILED;
                accession.SkippedCount = result.SkippedCount;
                accession.FailedPackageCount = result.FailedPackageCount;
                accession.ResultJson = JsonSerializer.Serialize(result);
                accession.ModifiedBy = userId;
                accession.ModifiedDate = GetVietnamTime();
                _khoDbContext.SaveChanges();
                throw new UserFriendlyException(ErrorCodes.BadRequest, AccessionConst.ALL_FAILED_MESSAGE);
            }

            var passedFileCodes = passed.Select(p => p.Read!.FileCode!).ToList();
            var activeByFileCode = _khoDbContext.ArchiveDossiers
                .Where(d => d.Status == ArchiveConst.STATUS_ACTIVE && passedFileCodes.Contains(d.FileCode))
                .Select(d => new { d.Id, d.FileCode })
                .AsEnumerable()
                .GroupBy(d => d.FileCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            var now = GetVietnamTime();

            var newDossiers = new List<(ArchiveDossier Dossier, ArchivePackageReadResult Read, AccessionPackage Package, ArchiveImportPackageResultDto Result)>();
            // Lý do transaction: nhiều bảng, nhiều nghìn dòng và lần chốt tác vụ Thành công phải cùng lưu hoặc cùng bỏ
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                try
                {
                    // Số lần nộp theo cơ quan nộp; khoá độc quyền ARCHIVE_IMPORT bảo đảm chỉ một lần nạp cấp số tại một lúc
                    accession.AccessionNo = (_khoDbContext.Accessions.IgnoreQueryFilters().Where(a => a.AgencyId == accession.AgencyId).Max(a => a.AccessionNo) ?? 0) + 1;
                    var items = passed.Select(p =>
                    {
                        var duplicateOfId = activeByFileCode.TryGetValue(p.Read!.FileCode!, out var activeId) ? activeId : (int?)null;
                        var fileCode = p.Read.FileCode;
                        // Trùng mã hồ sơ đang lưu thì Chờ xử lý trùng
                        return new ArchivePackageWriteItem(p.Read, p.Package,
                            duplicateOfId != null ? ArchiveConst.STATUS_PENDING_DUPLICATE : ArchiveConst.STATUS_ACTIVE, duplicateOfId,
                            docId => String.Format(ArchiveConst.DOCUMENT_FILE_KEY_FORMAT, accessionId, fileCode, docId));
                    }).ToList();
                    var dossiers = WriteDossiersFromPackages(accession, context, items, userId, now);
                    for (var index = 0; index < passed.Count; index++)
                    {
                        newDossiers.Add((dossiers[index], passed[index].Read!, passed[index].Package, passed[index].Result));
                    }

                    foreach (var (dossier, _, package, packageResult) in newDossiers)
                    {
                        package.DossierId = dossier.Id;
                        packageResult.DossierId = dossier.Id;
                        if (dossier.Status == ArchiveConst.STATUS_PENDING_DUPLICATE)
                        {
                            packageResult.Status = AccessionConst.PACKAGE_PENDING_DUPLICATE;
                            packageResult.Warnings.Add(String.Format(AccessionConst.DUPLICATE_EXISTING_FORMAT, dossier.FileCode));
                        }
                    }
                    foreach (var read in reads)
                    {
                        read.Package.Status = read.Result.Status;
                        read.Package.ModifiedBy = userId;
                        read.Package.ModifiedDate = now;
                    }
                    result.AccessionNo = accession.AccessionNo;
                    result.DossierCount = newDossiers.Count(d => d.Dossier.Status == ArchiveConst.STATUS_ACTIVE);
                    result.PendingDuplicateCount = newDossiers.Count(d => d.Dossier.Status == ArchiveConst.STATUS_PENDING_DUPLICATE);
                    result.DocumentCount = newDossiers.Where(d => d.Dossier.Status == ArchiveConst.STATUS_ACTIVE).Sum(d => d.Read.Documents.Count);
                    accession.Status = AccessionConst.STATUS_SUCCEEDED;
                    accession.DossierCount = result.DossierCount;
                    accession.DocumentCount = result.DocumentCount;
                    accession.PendingDuplicateCount = result.PendingDuplicateCount;
                    accession.SkippedCount = result.SkippedCount;
                    accession.FailedPackageCount = result.FailedPackageCount;
                    accession.ResultJson = JsonSerializer.Serialize(result);
                    accession.ModifiedBy = userId;
                    accession.ModifiedDate = now;
                    _khoDbContext.SaveChanges();
                    _backgroundTaskService.SucceedInTransaction(backgroundTaskId, result);
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(ImportFromJob)} write accessionId={accessionId}");
                    transaction.Rollback();
                    // Ghi DB lỗi: bỏ PDF đã tách (ngoài transaction), lần chạy lại tách lại
                    await _fileStorageExternal.DeleteByPrefixAsync(String.Format(ArchiveConst.ACCESSION_FILES_PREFIX_FORMAT, accessionId));
                    throw;
                }
            }

            var activeIds = newDossiers.Where(d => d.Dossier.Status == ArchiveConst.STATUS_ACTIVE && !d.Read.HasAipMissingFields).Select(d => d.Dossier.Id).ToList();
            var pendingDossiers = newDossiers.Where(d => d.Dossier.Status == ArchiveConst.STATUS_PENDING_DUPLICATE).Select(d => d.Dossier).ToList();
            await BuildAipsAfterImportAsync(accession, result, activeIds, pendingDossiers, userId);
            return result;
        }

        // Tác vụ đã chốt (kể cả watchdog chốt Lỗi) mà lần nộp còn Đang xử lý thì chốt Lỗi, không để kẹt
        public void FailInterrupted(int accessionId, string message)
        {
            _logger.LogInformation($"{nameof(FailInterrupted)} accessionId={accessionId}, message={message}");
            var resultJson = JsonSerializer.Serialize(new ArchiveImportResultDto
            {
                AccessionId = accessionId,
                Packages = [new ArchiveImportPackageResultDto { Status = AccessionConst.PACKAGE_FAILED, Errors = [message] }],
            });
            var modifiedDate = GetVietnamTime();
            _khoDbContext.Accessions
                .Where(a => a.Id == accessionId && a.Status == AccessionConst.STATUS_PROCESSING)
                .ExecuteUpdate(s => s
                    .SetProperty(a => a.Status, AccessionConst.STATUS_FAILED)
                    .SetProperty(a => a.ResultJson, a => a.ResultJson ?? resultJson)
                    .SetProperty(a => a.ModifiedDate, modifiedDate));
        }

        // Sau commit: dựng AIP từng hồ sơ mới (lỗi bắt theo từng hồ sơ, không ném ra vì tác vụ đã chốt Thành công) và gửi thông báo
        private async Task BuildAipsAfterImportAsync(Accession accession, ArchiveImportResultDto result, List<int> dossierIds,
            List<ArchiveDossier> pendingDossiers, string? userId)
        {
            var hasNewWarning = false;
            foreach (var dossierId in dossierIds)
            {
                // Đang có tác vụ Cập nhật AIP giữ khoá của hồ sơ thì để tác vụ đó dựng
                if (_archiveAipService.IsBuildTaskRunning(dossierId))
                {
                    continue;
                }
                try
                {
                    await _archiveAipService.BuildAsync(dossierId, userId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(BuildAipsAfterImportAsync)} dossierId={dossierId}");
                    _khoDbContext.ChangeTracker.Clear();
                    var message = ex is UserFriendlyException ? ex.Message : ArchiveConst.AIP_FAILED_MESSAGE;
                    result.Packages.FirstOrDefault(p => p.DossierId == dossierId)?.Warnings.Add(message);
                    hasNewWarning = true;
                    var fileCode = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => d.FileCode).FirstOrDefault();
                    await _notificationService.NotifyAsync(new NotifyRequestDto
                    {
                        Type = NotificationConst.TYPE_ARCHIVE_AIP_FAILED,
                        RefType = ArchiveConst.REF_TYPE_DOSSIER,
                        RefId = dossierId.ToString(CultureInfo.InvariantCulture),
                        UserIds = userId != null ? [userId] : [],
                        SubjectName = fileCode,
                        ErrorMessage = message,
                    });
                }
            }
            if (hasNewWarning)
            {
                var resultJson = JsonSerializer.Serialize(result);
                _khoDbContext.Accessions.Where(a => a.Id == accession.Id).ExecuteUpdate(s => s.SetProperty(a => a.ResultJson, resultJson));
            }
            if (pendingDossiers.Count > 0)
            {
                var recipientUserIds = _archiveDossierService.FindDuplicateHandlerUserIds();
                foreach (var dossier in pendingDossiers)
                {
                    await _notificationService.NotifyAsync(new NotifyRequestDto
                    {
                        Type = NotificationConst.TYPE_ARCHIVE_DUPLICATE_PENDING,
                        RefType = ArchiveConst.REF_TYPE_DOSSIER,
                        RefId = dossier.Id.ToString(CultureInfo.InvariantCulture),
                        UserIds = recipientUserIds,
                        IncludeAdmins = true,
                        SubjectName = dossier.FileCode,
                    });
                }
            }
        }

        public ArchivePackageReadContext BuildPackageReadContext(string fondsCode, bool includeTailieu, string? registrationCode = null)
        {
            List<int> metadataTypes = [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT];
            var sipConfig = _packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, metadataTypes);
            var aipConfig = _packageConfigService.GetVerifyConfig(PackageConst.AIP_HOSO, metadataTypes);
            var tailieuConfig = includeTailieu ? _packageConfigService.GetVerifyConfig(PackageConst.SIP_TAILIEU, metadataTypes) : null;
            // Bảng mã của gói tài liệu có nhóm riêng (vd. nguồn gốc source) nên gộp vào bảng mã dùng chung
            var codesByGroup = new Dictionary<string, HashSet<string>>(sipConfig.CodesByGroup);
            foreach (var (group, codes) in tailieuConfig?.CodesByGroup ?? [])
            {
                codesByGroup.TryAdd(group, codes);
            }
            return new ArchivePackageReadContext(
                fondsCode,
                sipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields,
                sipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields,
                aipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields,
                aipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields,
                codesByGroup,
                _khoDbContext.DocumentTypes.Select(t => t.Code).ToHashSet(),
                tailieuConfig?.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields,
                tailieuConfig?.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields,
                registrationCode);
        }

        public Dictionary<string, ZipArchiveEntry> IndexZipEntries(ZipArchive zip)
        {
            return zip.Entries.Where(e => !e.FullName.EndsWith('/'))
                .GroupBy(e => e.FullName.Replace('\\', '/'))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        // ZIP thu nộp chứa nhiều gói: bỏ METS của representations và METS nằm trong thư mục của một gói khác
        public List<string> FindPackageRoots(Dictionary<string, ZipArchiveEntry> entries)
        {
            var candidates = entries.Keys
                .Where(p => (p == PackageBuildConst.METS_FILE_NAME || p.EndsWith($"/{PackageBuildConst.METS_FILE_NAME}", StringComparison.Ordinal)) && !p.Contains($"{PackageBuildConst.REPRESENTATIONS_FOLDER}/"))
                .OrderBy(p => p.Count(c => c == '/')).ThenBy(p => p, StringComparer.Ordinal)
                .ToList();
            var roots = new List<string>();
            foreach (var candidate in candidates)
            {
                if (!roots.Any(r => candidate.StartsWith(r[..^PackageBuildConst.METS_FILE_NAME.Length], StringComparison.Ordinal)))
                {
                    roots.Add(candidate);
                }
            }
            return roots.OrderBy(p => p, StringComparer.Ordinal).ToList();
        }

        // Lỗi chặn gom vào Errors (không ném), cảnh báo vào Warnings
        public ArchivePackageReadResult ReadPackageAt(Dictionary<string, ZipArchiveEntry> entries, string rootMetsPath, ArchivePackageReadContext context)
        {
            var result = new ArchivePackageReadResult();
            var root = rootMetsPath[..^PackageBuildConst.METS_FILE_NAME.Length];

            var rootMets = LoadPackageXml(entries, rootMetsPath, result);
            if (rootMets == null)
            {
                return result;
            }
            // Kho chỉ nhận gói nộp; gói không khai loại OAIS thì đọc như gói nộp
            var oaisPackageType = ((string?)rootMets.Root?.Element(MetsNamespace + "metsHdr")?.Attribute(CsipNamespace + "OAISPACKAGETYPE"))?.Trim();
            if (!String.IsNullOrEmpty(oaisPackageType)
                && !String.Equals(oaisPackageType, PackageBuildConst.OAIS_PACKAGE_TYPES[PackageConst.SIP_HOSO], StringComparison.OrdinalIgnoreCase))
            {
                result.Errors.Add(String.Format(AccessionConst.OAIS_PACKAGE_TYPE_NOT_ALLOWED_FORMAT, oaisPackageType));
                return result;
            }
            // Gói tài liệu ghi TYPE="Collection" ở METS gốc; mọi giá trị khác đọc như gói hồ sơ
            var packageFields = context.PackageFields;
            var textFields = context.TextFields;
            if ((string?)rootMets.Root?.Attribute("TYPE") == PackageBuildConst.METS_TYPES[PackageConst.SIP_TAILIEU])
            {
                if (context.TailieuPackageFields == null || context.TailieuTextFields == null)
                {
                    result.Errors.Add(AccessionConst.PACKAGE_TYPE_NOT_ALLOWED);
                    return result;
                }
                result.PackageType = PackageConst.SIP_TAILIEU;
                packageFields = context.TailieuPackageFields;
                textFields = context.TailieuTextFields;
            }
            var objid = ((string?)rootMets.Root?.Attribute("OBJID"))?.Trim();
            result.Objid = String.IsNullOrEmpty(objid) ? null : StringUtils.Truncate(objid, ArchiveConst.AIP_OBJID_MAX_LENGTH);
            var header = rootMets.Root?.Element(MetsNamespace + "metsHdr");
            result.FondsCode = header?.Elements(MetsNamespace + "agent").Elements(MetsNamespace + "note")
                .FirstOrDefault(n => (string?)n.Attribute(CsipNamespace + "NOTETYPE") == PackageBuildConst.IDENTIFICATION_CODE)?.Value.Trim();
            result.SubmissionAgreementCode = header?.Element(MetsNamespace + "altRecordID")?.Value.Trim();
            var recordStatus = ((string?)header?.Attribute("RECORDSTATUS"))?.Trim();
            if (!String.IsNullOrEmpty(recordStatus))
            {
                if (ArchiveConst.RECORD_STATUS_NAMES.ContainsKey(recordStatus))
                {
                    result.RecordStatus = recordStatus;
                }
                else
                {
                    result.Warnings.Add(String.Format(AccessionConst.RECORD_STATUS_INVALID_FORMAT, recordStatus));
                }
            }
            if (String.IsNullOrEmpty(result.FondsCode))
            {
                result.Errors.Add(AccessionConst.FONDS_CODE_MISSING);
            }
            else if (!string.Equals(result.FondsCode, context.FondsCode, StringComparison.Ordinal))
            {
                result.Errors.Add(String.Format(AccessionConst.FONDS_CODE_MISMATCH_FORMAT, result.FondsCode, context.FondsCode));
            }
            var checksums = new Dictionary<string, (string Sha256, long Size)>(StringComparer.Ordinal);
            var referencedPaths = new HashSet<string>(StringComparer.Ordinal);
            CheckReferencedFiles(rootMets, root, entries, checksums, referencedPaths, result);
            var representationMetsHref = rootMets.Descendants(MetsNamespace + "mptr")
                .Select(m => (string?)m.Attribute(XlinkNamespace + "href"))
                .FirstOrDefault(h => h != null);
            var representationMetsPath = representationMetsHref != null ? root + representationMetsHref : null;
            var representationMets = representationMetsPath != null && entries.ContainsKey(representationMetsPath)
                ? LoadPackageXml(entries, representationMetsPath, result)
                : null;
            if (representationMets == null)
            {
                result.Errors.Add(AccessionConst.REPRESENTATION_METS_MISSING);
                return result;
            }
            var representationRoot = representationMetsPath![..^PackageBuildConst.METS_FILE_NAME.Length];
            CheckReferencedFiles(representationMets, representationRoot, entries, checksums, referencedPaths, result);

            // EAD.xml của hồ sơ
            var eadPath = $"{root}{PackageBuildConst.DESCRIPTIVE_FOLDER}/{ArchiveConst.EAD_FILE_NAME}";
            if (!entries.ContainsKey(eadPath))
            {
                result.Errors.Add(AccessionConst.EAD_MISSING);
            }
            else
            {
                result.DossierValues = ReadSimpleDc(entries, eadPath, AccessionConst.DOSSIER_LABEL, packageFields, result) ?? new();
                // Mã hồ sơ lấy từ EAD.xml: altRecordID theo TT05 là mã đăng ký yêu cầu nộp, không phải mã hồ sơ
                var eadFileCode = result.DossierValues.GetValueOrDefault(ArchiveConst.ELEMENT_FILE_CODE)?.Trim();
                result.FileCode = String.IsNullOrEmpty(eadFileCode) ? null : eadFileCode;
                if (result.FileCode == null)
                {
                    result.Errors.Add(AccessionConst.FILE_CODE_MISSING);
                }
                // altRecordID chỉ cảnh báo: gói theo TT05 ghi mã đăng ký yêu cầu nộp, gói mẫu FPT ghi mã hồ sơ; khớp một trong hai là đúng
                var agreementCode = result.SubmissionAgreementCode;
                if (String.IsNullOrEmpty(agreementCode))
                {
                    result.Warnings.Add(AccessionConst.SUBMISSION_AGREEMENT_MISSING);
                }
                else if (result.FileCode != null && !String.Equals(agreementCode, result.FileCode, StringComparison.OrdinalIgnoreCase)
                    && !String.Equals(agreementCode, context.RegistrationCode, StringComparison.OrdinalIgnoreCase))
                {
                    result.Warnings.Add(String.Format(AccessionConst.SUBMISSION_AGREEMENT_MISMATCH_FORMAT, agreementCode, result.FileCode,
                        context.RegistrationCode == null ? String.Empty : String.Format(AccessionConst.SUBMISSION_AGREEMENT_REGISTRATION_FORMAT, context.RegistrationCode)));
                }
                ValidatePackageValues(result.PackageType, context, packageFields, result.DossierValues, AccessionConst.DOSSIER_LABEL, result.FileCode, result);
                // SIP cho trống mà AIP_hoso bắt buộc (vd. Mức độ tin cậy). SIP_tailieu đã bắt buộc đủ trường của AIP_tailieu nên không so
                if (result.PackageType == PackageConst.SIP_HOSO)
                {
                    CheckAipMissingFields(context, context.AipPackageFields, result.DossierValues, AccessionConst.DOSSIER_LABEL, result);
                }
            }

            // EAD_DOC_<docId>.xml của từng văn bản, PDF cùng tên ở data/
            var docPrefix = $"{representationRoot}{PackageBuildConst.DESCRIPTIVE_FOLDER}/{ArchiveConst.EAD_DOC_PREFIX}";
            var docPaths = entries.Keys.Where(p => p.StartsWith(docPrefix, StringComparison.Ordinal) && p.EndsWith(ArchiveConst.XML_EXTENSION, StringComparison.OrdinalIgnoreCase)
                    && !p[docPrefix.Length..].Contains('/'))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();
            if (docPaths.Count == 0)
            {
                result.Errors.Add(AccessionConst.EAD_DOC_MISSING);
            }
            // Đặc tả ảnh / ghi âm, ghi hình (EAD_PIC_, EAD_MEDIA_) chưa nhận ở mọi đường nạp
            var descriptivePrefix = $"{representationRoot}{PackageBuildConst.DESCRIPTIVE_FOLDER}/";
            if (entries.Keys.Any(p => p.StartsWith(descriptivePrefix, StringComparison.Ordinal)
                && ArchiveConst.UNSUPPORTED_DOC_PREFIXES.Any(prefix => p[descriptivePrefix.Length..].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))))
            {
                result.Errors.Add(AccessionConst.PICTURE_MEDIA_UNSUPPORTED);
            }
            var docIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pdfPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var docPath in docPaths)
            {
                var fileName = docPath[(docPath.LastIndexOf('/') + 1)..];
                var docId = fileName[ArchiveConst.EAD_DOC_PREFIX.Length..^ArchiveConst.XML_EXTENSION.Length];
                var pdfPath = $"{representationRoot}{PackageBuildConst.DATA_FOLDER}/{docId}{ArchiveConst.PDF_EXTENSION}";
                pdfPaths.Add(pdfPath);
                var values = ReadSimpleDc(entries, docPath, fileName, textFields, result);
                if (values == null)
                {
                    continue;
                }
                var elementDocId = values.GetValueOrDefault(PackageSessionConst.DOC_ID, String.Empty);
                if (elementDocId.Length > 0 && elementDocId != docId)
                {
                    result.Errors.Add(String.Format(AccessionConst.DOC_ID_FILE_MISMATCH_FORMAT, fileName, elementDocId));
                }
                if (!docIds.Add(docId))
                {
                    result.Errors.Add(String.Format(AccessionConst.DOC_ID_DUPLICATE_FORMAT, docId));
                }
                var lastDot = docId.LastIndexOf('.');
                if (lastDot < 0 || !int.TryParse(docId[(lastDot + 1)..], out var orderNo))
                {
                    result.Errors.Add(String.Format(AccessionConst.DOC_ID_INVALID_FORMAT, docId));
                    orderNo = 0;
                }
                var warningCountBefore = result.Warnings.Count;
                ValidatePackageValues(result.PackageType, context, textFields, values, fileName, result.FileCode, result);
                var typeName = values.GetValueOrDefault(ArchiveConst.ELEMENT_TYPE_NAME, String.Empty);
                // Mã ngoài bảng mã thì luật giá trị đã báo; ở đây chỉ bắt mã hợp lệ mà kho chưa có Loại tài liệu tương ứng
                var isTypeNameCode = context.CodesByGroup.TryGetValue(ArchiveConst.ELEMENT_TYPE_NAME, out var typeNameCodes) && typeNameCodes.Contains(typeName);
                if (typeName.Length > 0 && isTypeNameCode && !context.DocumentTypeCodes.Contains(typeName))
                {
                    result.Errors.Add(String.Format(AccessionConst.TYPE_NAME_UNKNOWN_FORMAT, fileName, typeName));
                }
                var documentWarnings = result.Warnings.Skip(warningCountBefore).ToList();
                // Cảnh báo dài quá cột thì cắt bớt
                var warning = documentWarnings.Count > 0 ? string.Join("; ", documentWarnings) : null;
                if (warning?.Length > ArchiveConst.WARNING_MAX_LENGTH)
                {
                    warning = warning[..ArchiveConst.WARNING_MAX_LENGTH];
                }
                if (result.PackageType == PackageConst.SIP_HOSO)
                {
                    CheckAipMissingFields(context, context.AipTextFields, values, fileName, result);
                }

                if (!entries.ContainsKey(pdfPath))
                {
                    result.Errors.Add(String.Format(AccessionConst.PDF_MISSING_FORMAT, docId));
                }
                else if (!referencedPaths.Contains(pdfPath))
                {
                    // PDF không khai trong fileSec thì không có mã băm để kiểm toàn vẹn
                    result.Errors.Add(String.Format(AccessionConst.PDF_NOT_IN_METS_FORMAT, docId));
                }
                var checksum = checksums.GetValueOrDefault(pdfPath);
                result.Documents.Add(new ArchivePackageDocument
                {
                    DocId = docId,
                    OrderNo = orderNo,
                    TypeName = typeName,
                    Values = values,
                    PdfEntryPath = pdfPath,
                    Sha256 = checksum.Sha256 ?? String.Empty,
                    Size = checksum.Size,
                    Warning = warning,
                });
            }

            // Tệp trong data/ không có đặc tả riêng (tệp đính kèm) kho không lưu: báo tên từng tệp thay vì bỏ im lặng
            var dataFolder = $"{representationRoot}{PackageBuildConst.DATA_FOLDER}/";
            foreach (var path in entries.Keys.Where(p => p.StartsWith(dataFolder, StringComparison.Ordinal)).OrderBy(p => p, StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var isPictureOrMedia = ArchiveConst.UNSUPPORTED_DOC_PREFIXES.Any(prefix => entries.ContainsKey($"{descriptivePrefix}{prefix}{name}{ArchiveConst.XML_EXTENSION}"));
                if (pdfPaths.Contains(path) || isPictureOrMedia || path.EndsWith(ArchiveConst.FETCH_FILE_SUFFIX, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                result.Errors.Add(String.Format(AccessionConst.ATTACHMENT_UNSUPPORTED_FORMAT, path[dataFolder.Length..]));
            }

            // Gói tài liệu không có thời hạn / chế độ / số trang ở EAD.xml: thời hạn dài nhất (01 thắng mọi số năm), chế độ hạn chế nhất, tổng số trang
            if (result.PackageType == PackageConst.SIP_TAILIEU)
            {
                var maintenances = result.Documents.Select(d => d.Values.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE, String.Empty)).Where(v => v.Length > 0).ToList();
                var maintenance = maintenances.Contains(ArchiveConst.IMPORT_MAINTENANCE)
                    ? ArchiveConst.IMPORT_MAINTENANCE
                    : maintenances.OrderByDescending(v => int.TryParse(v, out var years) ? years : 0).FirstOrDefault();
                var mode = result.Documents.Select(d => d.Values.GetValueOrDefault(ArchiveConst.ELEMENT_MODE, String.Empty)).Where(v => v.Length > 0)
                    .OrderByDescending(v => v, StringComparer.Ordinal).FirstOrDefault();
                var numberOfPage = result.Documents.Sum(d => int.TryParse(d.Values.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE), out var pages) ? pages : 0);
                if (maintenance != null)
                {
                    result.DossierValues[ArchiveConst.ELEMENT_MAINTENANCE] = maintenance;
                }
                if (mode != null)
                {
                    result.DossierValues[ArchiveConst.ELEMENT_MODE] = mode;
                }
                result.DossierValues[ArchiveConst.ELEMENT_NUMBER_OF_PAGE] = numberOfPage.ToString(System.Globalization.CultureInfo.InvariantCulture);
        
            }
            var totalDocText = result.DossierValues.GetValueOrDefault(ArchiveConst.ELEMENT_TOTAL_DOC);
            if (int.TryParse(totalDocText, out var totalDoc) && totalDoc != docPaths.Count)
            {
                result.Errors.Add(String.Format(AccessionConst.TOTAL_DOC_MISMATCH_FORMAT, docPaths.Count, totalDoc));
            }
            // Gom tối đa MAX_ERRORS_PER_PACKAGE dòng, còn lại "và n lỗi nữa"
            if (result.Errors.Count > AccessionConst.MAX_ERRORS_PER_PACKAGE)
            {
                var more = result.Errors.Count - AccessionConst.MAX_ERRORS_PER_PACKAGE;
                result.Errors = result.Errors.Take(AccessionConst.MAX_ERRORS_PER_PACKAGE).ToList();
                result.Errors.Add(String.Format(AccessionConst.MORE_ERRORS_FORMAT, more));
            }
            return result;
        }

        public async Task UploadPackagePdfsAsync(Dictionary<string, ZipArchiveEntry> entries,
            ArchivePackageReadResult read, Func<string, string> documentObjectKey, Func<Task> heartbeat)
        {
            foreach (var document in read.Documents)
            {
                // Luồng giải nén không biết độ dài nên S3 từ chối: giải ra tệp tạm rồi mới tải lên
                var pdfPath = Path.GetTempFileName();
                try
                {
                    entries[document.PdfEntryPath].ExtractToFile(pdfPath, true);
                    await using var content = File.OpenRead(pdfPath);
                    await _fileStorageExternal.UploadPrivateAsync(content, documentObjectKey(document.DocId), ArchiveConst.PDF_MIME_TYPE);
                }
                finally
                {
                    File.Delete(pdfPath);
                }
                await heartbeat();
            }
        }

        // Hồ sơ vào nhóm Chưa phân loại của phông, chờ dựng AIP; nơi gọi mở transaction và SaveChanges phần còn lại
        public List<ArchiveDossier> WriteDossiersFromPackages(Accession accession, ArchivePackageReadContext context, List<ArchivePackageWriteItem> items, string? userId, DateTime now)
        {
            var unclassifiedGroupId = _khoDbContext.FondsGroups.Where(g => g.FondsId == accession.FondsId && g.IsSystem).Select(g => g.Id).First();
            var documentTypeIds = _khoDbContext.DocumentTypes.Select(t => new { t.Id, t.Code }).ToDictionary(t => t.Code, t => t.Id);
            var fieldIds = _khoDbContext.DocumentFields.Where(f => f.Source == DocumentTypeConst.SOURCE_TT05)
                .Select(f => new { f.DocumentTypeId, f.Code, f.Id })
                .AsEnumerable()
                .ToDictionary(f => (f.DocumentTypeId, f.Code), f => f.Id);
            var fieldDataTypes = context.TextFields.Concat(context.TailieuTextFields ?? [])
                .GroupBy(f => f.ElementName)
                .ToDictionary(g => g.Key, g => g.First().DataType);

            var dossiers = new List<ArchiveDossier>();
            foreach (var item in items)
            {
                var read = item.Read;
                var values = read.DossierValues;
                string? Optional(string element) => values.GetValueOrDefault(element) is { Length: > 0 } value ? value : null;
                DateTime? ParseDate(string element) => DateTime.TryParseExact(values.GetValueOrDefault(element), ArchiveConst.DATE_VALUE_FORMAT,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
                int? ParseInt(string element) => int.TryParse(values.GetValueOrDefault(element), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
                var isPackage = read.PackageType == PackageConst.SIP_TAILIEU;
                var dossier = new ArchiveDossier
                {
                    FondsId = accession.FondsId,
                    GroupId = unclassifiedGroupId,
                    AccessionId = accession.Id,
                    AccessionPackageId = item.Package.Id,
                    AgencyId = accession.AgencyId,
                    Status = item.Status,
                    Kind = isPackage ? ArchiveConst.KIND_PACKAGE : ArchiveConst.KIND_DOSSIER,
                    Source = isPackage ? Optional(ArchiveConst.ELEMENT_SOURCE) : null,
                    FileCode = read.FileCode!,
                    Title = values.GetValueOrDefault(ArchiveConst.ELEMENT_TITLE, String.Empty),
                    Maintenance = values.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE, String.Empty),
                    Mode = values.GetValueOrDefault(ArchiveConst.ELEMENT_MODE, String.Empty),
                    Language = values.GetValueOrDefault(ArchiveConst.ELEMENT_LANGUAGE, String.Empty),
                    StartDate = ParseDate(ArchiveConst.ELEMENT_START_DATE),
                    EndDate = ParseDate(ArchiveConst.ELEMENT_END_DATE),
                    Keyword = Optional(ArchiveConst.ELEMENT_KEYWORD),
                    TotalDoc = ParseInt(ArchiveConst.ELEMENT_TOTAL_DOC) ?? read.Documents.Count,
                    NumberOfPaper = ParseInt(ArchiveConst.ELEMENT_NUMBER_OF_PAPER),
                    NumberOfPage = ParseInt(ArchiveConst.ELEMENT_NUMBER_OF_PAGE) ?? 0,
                    Format = Optional(ArchiveConst.ELEMENT_FORMAT),
                    InforSign = Optional(ArchiveConst.ELEMENT_INFOR_SIGN),
                    ConfidenceLevel = Optional(ArchiveConst.ELEMENT_CONFIDENCE_LEVEL),
                    PaperFileCode = Optional(ArchiveConst.ELEMENT_PAPER_FILE_CODE),
                    RiskRecovery = values.GetValueOrDefault(ArchiveConst.ELEMENT_RISK_RECOVERY) == ArchiveConst.BOOLEAN_TRUE,
                    RiskRecoveryStatus = Optional(ArchiveConst.ELEMENT_RISK_RECOVERY_STATUS),
                    Description = Optional(ArchiveConst.ELEMENT_DESCRIPTION),
                    // Mọi đường nạp chỉ nhận thời hạn 01 Vĩnh viễn nên chưa có năm hết hạn
                    ExpiryYear = null,
                    DuplicateOfId = item.DuplicateOfId,
                    RecordStatus = read.RecordStatus,
                    SipObjid = read.Objid,
                    AipOutdated = true,
                    CreatedBy = userId,
                    CreatedDate = now,
                };
                _khoDbContext.ArchiveDossiers.Add(dossier);
                dossiers.Add(dossier);
            }
            _khoDbContext.SaveChanges();

            var newDocuments = new List<(ArchiveDocument Document, ArchivePackageDocument Source)>();
            for (var index = 0; index < items.Count; index++)
            {
                var dossier = dossiers[index];
                foreach (var source in items[index].Read.Documents)
                {
                    var document = new ArchiveDocument
                    {
                        DossierId = dossier.Id,
                        FondsId = dossier.FondsId,
                        DocumentTypeId = documentTypeIds[source.TypeName],
                        DocId = source.DocId,
                        OrderNo = source.OrderNo,
                        FileName = StringUtils.Truncate($"{source.DocId}{ArchiveConst.PDF_EXTENSION}", ArchiveConst.FILE_NAME_MAX_LENGTH),
                        ObjectKey = items[index].DocumentObjectKey(source.DocId),
                        FileSize = source.Size,
                        Sha256 = source.Sha256,
                        Warning = source.Warning,
                        CreatedBy = userId,
                        CreatedDate = now,
                    };
                    _khoDbContext.ArchiveDocuments.Add(document);
                    newDocuments.Add((document, source));
                }
            }
            _khoDbContext.SaveChanges();

            foreach (var (document, source) in newDocuments)
            {
                foreach (var (code, value) in source.Values.Where(v => v.Value.Length > 0))
                {
                    if (!fieldIds.TryGetValue((document.DocumentTypeId, code), out var fieldId))
                    {
                        continue;
                    }
                    var dataType = fieldDataTypes.GetValueOrDefault(code);
                    _khoDbContext.ArchiveDocumentDatas.Add(new ArchiveDocumentData
                    {
                        DocumentId = document.Id,
                        FieldId = fieldId,
                        Value = value,
                        ShortValue = StringUtils.Truncate(value, ArchiveConst.SHORT_VALUE_MAX_LENGTH),
                        DateValue = dataType == PackageSchemaFieldConst.DATA_TYPE_DATE
                            && DateTime.TryParseExact(value, ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null,
                        NumberValue = dataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER
                            && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null,
                    });
                }
            }

            for (var index = 0; index < items.Count; index++)
            {
                var dossier = dossiers[index];
                var item = items[index];
                _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_INFORMATION_PACKAGE_CREATION,
                    String.Format(ArchiveConst.EVENT_RECEIVED_FORMAT, item.Package.FileName), PreservationEventConst.OUTCOME_SUCCESS, userId);
                _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_FIXITY_CHECK,
                    String.Format(ArchiveConst.EVENT_FIXITY_FORMAT, item.Read.VerifiedFileCount, item.Read.CheckedFileCount), PreservationEventConst.OUTCOME_SUCCESS, userId);
                if (dossier.Status == ArchiveConst.STATUS_ACTIVE)
                {
                    _searchIndexService.Enqueue(dossier.Id);
                }
            }
            return dossiers;
        }

        // Tệp METS ghi ở dmdSec/mdRef và fileSec/fileGrp/file: phải có trong gói và khớp SHA-256; fileGrp Holeyfile / .fetch.txt là tài liệu liên kết
        private void CheckReferencedFiles(XDocument mets, string baseFolder, Dictionary<string, ZipArchiveEntry> entries,
            Dictionary<string, (string Sha256, long Size)> checksums, HashSet<string> referencedPaths, ArchivePackageReadResult result)
        {
            var references = new List<(string Href, string? Checksum)>();
            references.AddRange(mets.Descendants(MetsNamespace + "dmdSec").Descendants(MetsNamespace + "mdRef")
                .Select(m => ((string?)m.Attribute(XlinkNamespace + "href") ?? String.Empty, (string?)m.Attribute("CHECKSUM"))));
            foreach (var fileGroup in mets.Descendants(MetsNamespace + "fileSec").Descendants(MetsNamespace + "fileGrp"))
            {
                if (((string?)fileGroup.Attribute("USE") ?? String.Empty).Contains(ArchiveConst.HOLEY_FILE_GROUP_USE, StringComparison.OrdinalIgnoreCase))
                {
                    if (!result.Errors.Contains(AccessionConst.LINKED_DOCUMENT_UNSUPPORTED))
                    {
                        result.Errors.Add(AccessionConst.LINKED_DOCUMENT_UNSUPPORTED);
                    }
                }
                references.AddRange(fileGroup.Elements(MetsNamespace + "file")
                    .Select(f => ((string?)f.Element(MetsNamespace + "FLocat")?.Attribute(XlinkNamespace + "href") ?? String.Empty, (string?)f.Attribute("CHECKSUM"))));
            }

            foreach (var (href, checksum) in references.Where(r => r.Href.Length > 0))
            {
                if (href.EndsWith(ArchiveConst.FETCH_FILE_SUFFIX, StringComparison.OrdinalIgnoreCase))
                {
                    if (!result.Errors.Contains(AccessionConst.LINKED_DOCUMENT_UNSUPPORTED))
                    {
                        result.Errors.Add(AccessionConst.LINKED_DOCUMENT_UNSUPPORTED);
                    }
                    continue;
                }
                var path = baseFolder + href;
                referencedPaths.Add(path);
                if (!entries.TryGetValue(path, out var entry))
                {
                    result.Errors.Add(String.Format(AccessionConst.FILE_MISSING_FORMAT, href));
                    continue;
                }
                result.CheckedFileCount++;
                if (String.IsNullOrEmpty(checksum))
                {
                    result.Errors.Add(String.Format(AccessionConst.CHECKSUM_MISSING_FORMAT, href));
                    continue;
                }
                if (!checksums.TryGetValue(path, out var actual))
                {
                    using var stream = entry.Open();
                    actual = (Convert.ToHexString(SHA256.HashData(stream)), entry.Length);
                    checksums[path] = actual;
                }
                if (!string.Equals(actual.Sha256, checksum, StringComparison.OrdinalIgnoreCase))
                {
                    result.Errors.Add(String.Format(AccessionConst.CHECKSUM_MISMATCH_FORMAT, href));
                    continue;
                }
                result.VerifiedFileCount++;
            }
        }

        // simpledc không namespace: thẻ → giá trị (bỏ khoảng trắng hai đầu); thẻ không thuộc lược đồ là lỗi
        private Dictionary<string, string>? ReadSimpleDc(Dictionary<string, ZipArchiveEntry> entries, string path, string label,
            List<PackageSchemaField> fields, ArchivePackageReadResult result)
        {
            var document = LoadPackageXml(entries, path, result);
            if (document?.Root == null)
            {
                return null;
            }
            var elementNames = fields.Select(f => f.ElementName).ToHashSet(StringComparer.Ordinal);
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var element in document.Root.Elements())
            {
                var name = element.Name.LocalName;
                if (!elementNames.Contains(name))
                {
                    result.Errors.Add(String.Format(AccessionConst.UNKNOWN_ELEMENT_FORMAT, label, name));
                    continue;
                }
                values.TryAdd(name, element.Value.Trim());
            }
            return values;
        }

        // Thêm luật riêng của kho: thời hạn chỉ nhận 01, chặn tài liệu Mật
        private void ValidatePackageValues(int packageType, ArchivePackageReadContext context, List<PackageSchemaField> fields, Dictionary<string, string> values,
            string label, string? fileCode, ArchivePackageReadResult result)
        {
            var validation = _packageConfigService.ValidateFields(packageType, fields, e => values.GetValueOrDefault(e, String.Empty),
                context.CodesByGroup, fileCode);
            if (values.GetValueOrDefault(ArchiveConst.ELEMENT_MODE) == ArchiveConst.MODE_SECRET)
            {
                if (!result.Errors.Contains(AccessionConst.SECRET_MODE_BLOCKED))
                {
                    result.Errors.Add(AccessionConst.SECRET_MODE_BLOCKED);
                }
            }
            result.Errors.AddRange(validation.Errors.Select(e => String.Format(AccessionConst.ELEMENT_ERROR_FORMAT, label, e)));
            result.Warnings.AddRange(validation.Warnings.Select(w => String.Format(AccessionConst.ELEMENT_ERROR_FORMAT, label, w)));
            var maintenance = values.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE, String.Empty);
            if (maintenance.Length > 0 && maintenance != ArchiveConst.IMPORT_MAINTENANCE)
            {
                result.Errors.Add(String.Format(AccessionConst.MAINTENANCE_NOT_PERMANENT_FORMAT, label, maintenance));
            }
        }

        // Trường bắt buộc của AIP_hoso mà SIP để trống (trừ thẻ kho tự sinh khi dựng AIP)
        private void CheckAipMissingFields(ArchivePackageReadContext context, List<PackageSchemaField> aipFields, Dictionary<string, string> values, string label,
            ArchivePackageReadResult result)
        {
            foreach (var field in aipFields.Where(f => f.Requirement == PackageSchemaFieldConst.REQUIRED
                && !ArchiveConst.AIP_GENERATED_ELEMENTS.Contains(f.ElementName)))
            {
                if (values.GetValueOrDefault(field.ElementName, String.Empty).Length > 0)
                {
                    continue;
                }
                if (context.RejectAipMissing)
                {
                    result.Errors.Add(String.Format(AccessionConst.AIP_FIELD_MISSING_REJECT_FORMAT, label, field.DisplayName, field.ElementName));
                }
                else
                {
                    result.Warnings.Add(String.Format(AccessionConst.AIP_FIELD_MISSING_FORMAT, label, field.DisplayName, field.ElementName));
                    result.HasAipMissingFields = true;
                }
            }
        }

        private XDocument? LoadPackageXml(Dictionary<string, ZipArchiveEntry> entries, string path, ArchivePackageReadResult result)
        {
            try
            {
                using var stream = entries[path].Open();
                return XDocument.Load(stream);
            }
            catch (Exception ex) when (ex is System.Xml.XmlException or InvalidDataException)
            {
                result.Errors.Add(String.Format(AccessionConst.METS_INVALID_FORMAT, path, ex.Message));
                return null;
            }
        }
    }
}
