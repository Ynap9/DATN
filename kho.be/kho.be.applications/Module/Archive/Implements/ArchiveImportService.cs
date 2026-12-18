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
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class ArchiveImportService : BaseService, IArchiveImportService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IArchiveAipService _archiveAipService;
        private readonly IArchiveDossierService _archiveDossierService;
        private readonly INotificationService _notificationService;

        public ArchiveImportService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveImportService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, IBackgroundTaskService backgroundTaskService, IPackageConfigService packageConfigService,
            IPreservationEventService preservationEventService, IArchiveAipService archiveAipService, IArchiveDossierService archiveDossierService,
            INotificationService notificationService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _backgroundTaskService = backgroundTaskService;
            _packageConfigService = packageConfigService;
            _preservationEventService = preservationEventService;
            _archiveAipService = archiveAipService;
            _archiveDossierService = archiveDossierService;
            _notificationService = notificationService;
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
                    FileName = Truncate(fileName, ArchiveConst.FILE_NAME_MAX_LENGTH),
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
                        where a.Id == accessionId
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
                         where a.FondsId == fondsId && a.AccessionNo != null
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
            var sipConfig = _packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT]);
            var aipConfig = _packageConfigService.GetVerifyConfig(PackageConst.AIP_HOSO, [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT]);
            var documentTypes = _khoDbContext.DocumentTypes.Select(t => new { t.Id, t.Code }).ToList();
            var context = new ArchivePackageReadContext(
                fondsCode,
                sipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields,
                sipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields,
                aipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields,
                aipConfig.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields,
                sipConfig.CodesByGroup,
                documentTypes.Select(t => t.Code).ToHashSet());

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
                    read = ArchivePackageReader.Read(zip, context);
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
                        // Tách PDF ngay trong lượt đọc này để khỏi tải ZIP lần hai; báo nhịp sống sau từng tệp cho watchdog
                        var entries = ArchivePackageReader.IndexEntries(zip);
                        foreach (var document in read.Documents)
                        {
                            // Luồng giải nén không biết độ dài nên S3 từ chối: giải ra tệp tạm rồi mới tải lên
                            var pdfPath = Path.GetTempFileName();
                            try
                            {
                                entries[document.PdfEntryPath].ExtractToFile(pdfPath, true);
                                await using var content = File.OpenRead(pdfPath);
                                await _fileStorageExternal.UploadPrivateAsync(content,
                                    String.Format(ArchiveConst.DOCUMENT_FILE_KEY_FORMAT, accessionId, read.FileCode, document.DocId), ArchiveConst.PDF_MIME_TYPE);
                            }
                            finally
                            {
                                File.Delete(pdfPath);
                            }
                            await progress.ReportAsync(progressPercent, progressText);
                        }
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
            var unclassifiedGroupId = _khoDbContext.FondsGroups.Where(g => g.FondsId == accession.FondsId && g.IsSystem).Select(g => g.Id).First();
            var documentTypeIds = documentTypes.ToDictionary(t => t.Code, t => t.Id);
            var fieldIds = _khoDbContext.DocumentFields.Where(f => f.Source == DocumentTypeConst.SOURCE_TT05)
                .Select(f => new { f.DocumentTypeId, f.Code, f.Id })
                .AsEnumerable()
                .ToDictionary(f => (f.DocumentTypeId, f.Code), f => f.Id);
            var fieldDataTypes = context.TextFields.ToDictionary(f => f.ElementName, f => f.DataType);
            var now = GetVietnamTime();

            var newDossiers = new List<(ArchiveDossier Dossier, ArchivePackageReadResult Read, AccessionPackage Package, ArchiveImportPackageResultDto Result)>();
            // Lý do transaction: nhiều bảng, nhiều nghìn dòng và lần chốt tác vụ Thành công phải cùng lưu hoặc cùng bỏ
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                try
                {
                    // Số lần nộp theo cơ quan nộp; khoá độc quyền ARCHIVE_IMPORT bảo đảm chỉ một lần nạp cấp số tại một lúc
                    accession.AccessionNo = (_khoDbContext.Accessions.IgnoreQueryFilters().Where(a => a.AgencyId == accession.AgencyId).Max(a => a.AccessionNo) ?? 0) + 1;
                    foreach (var (package, read, packageResult) in passed)
                    {
                        var duplicateOfId = activeByFileCode.TryGetValue(read!.FileCode!, out var activeId) ? activeId : (int?)null;
                        var values = read.DossierValues;
                        string? Optional(string element) => values.GetValueOrDefault(element) is { Length: > 0 } value ? value : null;
                        DateTime? ParseDate(string element) => DateTime.TryParseExact(values.GetValueOrDefault(element), ArchiveConst.DATE_VALUE_FORMAT,
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
                        int? ParseInt(string element) => int.TryParse(values.GetValueOrDefault(element), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
                        // Hồ sơ từ EAD.xml: vào nhóm Chưa phân loại của phông; trùng mã hồ sơ đang lưu thì Chờ xử lý trùng; luôn chờ dựng AIP
                        var dossier = new ArchiveDossier
                        {
                            FondsId = accession.FondsId,
                            GroupId = unclassifiedGroupId,
                            AccessionId = accession.Id,
                            AgencyId = accession.AgencyId,
                            Status = duplicateOfId != null ? ArchiveConst.STATUS_PENDING_DUPLICATE : ArchiveConst.STATUS_ACTIVE,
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
                            // Nạp vào luôn là thời hạn 01 Vĩnh viễn nên chưa có năm hết hạn
                            ExpiryYear = null,
                            DuplicateOfId = duplicateOfId,
                            RecordStatus = read.RecordStatus,
                            AipOutdated = true,
                            CreatedBy = userId,
                            CreatedDate = now,
                        };
                        _khoDbContext.ArchiveDossiers.Add(dossier);
                        newDossiers.Add((dossier, read, package, packageResult));
                    }
                    _khoDbContext.SaveChanges();

                    var newDocuments = new List<(ArchiveDocument Document, ArchivePackageDocument Source)>();
                    foreach (var (dossier, read, _, _) in newDossiers)
                    {
                        foreach (var source in read.Documents)
                        {
                            var document = new ArchiveDocument
                            {
                                DossierId = dossier.Id,
                                FondsId = dossier.FondsId,
                                DocumentTypeId = documentTypeIds[source.TypeName],
                                DocId = source.DocId,
                                OrderNo = source.OrderNo,
                                FileName = Truncate($"{source.DocId}{ArchiveConst.PDF_EXTENSION}", ArchiveConst.FILE_NAME_MAX_LENGTH),
                                ObjectKey = String.Format(ArchiveConst.DOCUMENT_FILE_KEY_FORMAT, accessionId, dossier.FileCode, source.DocId),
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
                                ShortValue = Truncate(value, ArchiveConst.SHORT_VALUE_MAX_LENGTH),
                                DateValue = dataType == PackageSchemaFieldConst.DATA_TYPE_DATE
                                    && DateTime.TryParseExact(value, ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null,
                                NumberValue = dataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER
                                    && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null,
                            });
                        }
                    }

                    foreach (var (dossier, read, package, packageResult) in newDossiers)
                    {
                        _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_INFORMATION_PACKAGE_CREATION,
                            String.Format(ArchiveConst.EVENT_RECEIVED_FORMAT, package.FileName), PreservationEventConst.OUTCOME_SUCCESS, userId);
                        _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_FIXITY_CHECK,
                            String.Format(ArchiveConst.EVENT_FIXITY_FORMAT, read.VerifiedFileCount, read.CheckedFileCount), PreservationEventConst.OUTCOME_SUCCESS, userId);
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

        // Cắt chuỗi cho vừa độ dài cột
        private static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }
    }
}
