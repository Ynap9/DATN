using AutoMapper;
using AutoMapper.QueryableExtensions;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Packaging.Implements
{
    public class PackageSessionService : BaseService, IPackageSessionService
    {
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPackageFileInspectExternal _packageFileInspectExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IExcelReaderExternal _excelReaderExternal;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;

        public PackageSessionService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PackageSessionService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPackageConfigService packageConfigService, IPackageFileInspectExternal packageFileInspectExternal, IFileStorageExternal fileStorageExternal,
            IExcelReaderExternal excelReaderExternal, IBackgroundJobExternal backgroundJobExternal, IBackgroundTaskService backgroundTaskService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _packageConfigService = packageConfigService;
            _packageFileInspectExternal = packageFileInspectExternal;
            _fileStorageExternal = fileStorageExternal;
            _excelReaderExternal = excelReaderExternal;
            _backgroundJobExternal = backgroundJobExternal;
            _backgroundTaskService = backgroundTaskService;
        }

        #region Phiên

        // Tạo phiên chờ tải file; phiên giữ RETENTION_DAYS ngày rồi job dọn; trả kèm sheet mẫu để người dùng soạn Excel
        public ViewCreatePackageSessionDto Create(CreatePackageSessionDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            PackageConfigService.EnsureValidPackageType(dto.PackageType);
            EnsureValidSessionMetadataTypes(dto.MetadataTypes);

            var now = GetVietnamTime();
            var session = new PackageSession
            {
                PackageType = dto.PackageType,
                MetadataTypes = string.Join(",", dto.MetadataTypes.Order()),
                Status = PackageSessionConst.PENDING,
                ExpiredDate = now.AddDays(PackageSessionConst.RETENTION_DAYS),
                CreatedDate = now,
            };
            _khoDbContext.PackageSessions.Add(session);
            AddAuditLog(AuditLogConstants.ACTION_PACKAGE_SESSION_CREATE, AuditLogConstants.ACTION_TYPE_CREATE,
                $"Tạo phiên đóng gói {PackageConst.PACKAGE_TYPE_CODES[dto.PackageType]}", null, new { session.PackageType, session.MetadataTypes });
            _khoDbContext.SaveChanges();

            return new ViewCreatePackageSessionDto
            {
                Id = session.Id,
                Sheets = _packageConfigService.GetTemplateSheets(session.PackageType, ParseMetadataTypes(session.MetadataTypes)),
            };
        }

        // Nhận một đợt file của phiên đang chờ: bỏ qua file đã tải, soi từng file, đẩy kho file với khoá Guid (2 đợt song song không trùng khoá), lưu danh sách file
        public async Task<ViewAddFilesPackageSessionDto> AddFiles(int id, AddFilesPackageSessionDto dto)
        {
            _logger.LogInformation($"{nameof(AddFiles)} id={id}, fileCount={dto.Files.Count}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();

            var session = FindSession(id);
            var relativePaths = NormalizeUploadPaths(dto.Files.Count, dto.RelativePaths);
            if (session.Status != PackageSessionConst.PENDING)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotPending);
            }
            session.RootFolderName ??= relativePaths[0].Split('/')[0];
            session.ModifiedBy = currentUserId;
            session.ModifiedDate = now;

            var metadataTypes = ParseMetadataTypes(session.MetadataTypes);
            var uploadedPaths = _khoDbContext.PackageDocuments.Where(pd => pd.SessionId == id).Select(pd => pd.RelativePath).ToList();
            var uploadChecks = SkipUploadedPaths(
                dto.Files.Select((file, index) => CheckUploadFile(session.PackageType, metadataTypes, relativePaths[index], file.Length)).ToList(),
                uploadedPaths);
            var checks = dto.Files.Select((file, index) => (File: file, Check: uploadChecks[index])).ToList();
            var uploads = checks
                .Where(c => c.Check.IsAccepted)
                .Select(c => (c.File, c.Check, ObjectKey: $"{BuildSessionObjectKeyPrefix(id)}{PackageSessionConst.SOURCE_FOLDER}/{Guid.NewGuid():N}{c.Check.Extension}"))
                .ToList();

            var documents = new PackageDocument[uploads.Count];
            await Parallel.ForEachAsync(Enumerable.Range(0, uploads.Count), new ParallelOptions { MaxDegreeOfParallelism = PackageSessionConst.UPLOAD_PARALLELISM },
                async (index, _) =>
                {
                    var upload = uploads[index];
                    var mimeType = PackageSessionConst.MIME_TYPES[upload.Check.Extension];
                    PackageFileInspectDto inspect;
                    await using (var content = upload.File.OpenReadStream())
                    {
                        inspect = await _packageFileInspectExternal.InspectAsync(content, upload.Check.Extension == PackageSessionConst.PDF_EXTENSION);
                    }
                    await using (var content = upload.File.OpenReadStream())
                    {
                        await _fileStorageExternal.UploadPrivateAsync(content, upload.ObjectKey, mimeType);
                    }
                    documents[index] = new PackageDocument
                    {
                        SessionId = id,
                        FileRole = upload.Check.FileRole!,
                        RelativePath = upload.Check.RelativePath,
                        FileName = upload.Check.FileName,
                        Extension = upload.Check.Extension,
                        MimeType = mimeType,
                        ObjectKey = upload.ObjectKey,
                        SizeBytes = upload.File.Length,
                        Sha256 = inspect.Sha256,
                        IsSigned = inspect.IsSigned,
                        PdfAPart = inspect.PdfAPart,
                        PageCount = inspect.PageCount,
                        Status = PackageSessionConst.PENDING,
                        CreatedBy = currentUserId,
                        CreatedDate = now,
                    };
                });

            _khoDbContext.PackageDocuments.AddRange(documents);
            AddAuditLog(AuditLogConstants.ACTION_PACKAGE_SESSION_ADD_FILES, AuditLogConstants.ACTION_TYPE_CREATE, $"Tải {uploads.Count} file lên phiên đóng gói {id}",
                null, new { session.Id, AddedFiles = uploads.Count });
            _khoDbContext.SaveChanges();

            return new ViewAddFilesPackageSessionDto
            {
                AcceptedCount = uploads.Count,
                Skipped = checks
                    .Where(c => c.Check.IsSkipped)
                    .Select(c => new ViewPackageUploadIssueDto { RelativePath = c.Check.RelativePath, Reason = c.Check.Reason })
                    .ToList(),
                Rejected = checks
                    .Where(c => !c.Check.IsAccepted && !c.Check.IsSkipped)
                    .Select(c => new ViewPackageUploadIssueDto { RelativePath = c.Check.RelativePath, Reason = c.Check.Reason })
                    .ToList(),
            };
        }

        // Bắt đầu kiểm phiên (cần ít nhất 1 Excel và 1 file tài liệu): đặt running, lưu rồi mới tạo tác vụ nền PACKAGE_VERIFY để job không đọc phải phiên chưa lưu
        public PackageSessionProgressDto Start(int id)
        {
            _logger.LogInformation($"{nameof(Start)} id={id}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var session = FindSession(id);
            var excelCount = _khoDbContext.PackageDocuments.Count(pd => pd.SessionId == id && pd.FileRole == PackageSessionConst.FILE_ROLE_EXCEL);
            var documentCount = _khoDbContext.PackageDocuments.Count(pd => pd.SessionId == id && pd.FileRole == PackageSessionConst.FILE_ROLE_DATA);
            if (session.Status != PackageSessionConst.PENDING || excelCount == 0 || documentCount == 0)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionStartInvalid);
            }
            // Kiểm trước khi lưu để không có server thì phiên vẫn pending, bấm lại được
            if (!_backgroundJobExternal.HasServerForQueue(BackgroundJobConst.QUEUE_DEFAULT))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }

            session.Status = PackageSessionConst.RUNNING;
            session.TotalDocument = documentCount;
            session.DoneDocument = 0;
            session.ErrorDocument = 0;
            session.WarningDocument = 0;
            session.StartedDate = now;
            session.ModifiedBy = currentUserId;
            session.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_PACKAGE_SESSION_START, AuditLogConstants.ACTION_TYPE_UPDATE, $"Bắt đầu kiểm phiên đóng gói {id}",
                null, new { session.Id, session.TotalDocument });
            _khoDbContext.SaveChanges();

            try
            {
                _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_PACKAGE_VERIFY, BackgroundTaskConst.REF_TYPE_PACKAGE_SESSION, id.ToString(), Guid.NewGuid(),
                    new PackageSessionTaskParametersDto { SessionId = id }, String.Format(BackgroundTaskConst.PACKAGE_SESSION_EXCLUSIVE_KEY_FORMAT, id));
            }
            catch (Exception ex)
            {
                // Phiên đã lưu running mà không có tác vụ chạy thì chốt failed, không để màn treo "đang kiểm"
                _logger.LogError(ex, $"{nameof(Start)} id={id}");
                FailRunningSession(id, ex is UserFriendlyException ? ex.Message : PackageSessionConst.VERIFY_FAILED_MESSAGE, currentUserId);
                throw;
            }
            return GetProgress(id);
        }

        // Tiến độ kiểm phiên kèm id tác vụ nền đang giữ khoá của phiên
        public PackageSessionProgressDto GetProgress(int id)
        {
            var progress = _khoDbContext.PackageSessions.AsNoTracking()
                .Where(ps => ps.Id == id)
                .ProjectTo<PackageSessionProgressDto>(_mapper.ConfigurationProvider)
                .FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
            (progress.BackgroundTaskId, progress.BackgroundTaskStatus) = FindRunningTask(_khoDbContext, id);
            return progress;
        }

        // Kết quả kiểm: gói theo thứ tự Excel / dòng, kèm báo cáo ghép cột từng file Excel
        public ViewPackageSessionResultDto GetResult(int id)
        {
            _logger.LogInformation($"{nameof(GetResult)} id={id}");
            var result = _khoDbContext.PackageSessions.AsNoTracking()
                .Where(ps => ps.Id == id)
                .ProjectTo<ViewPackageSessionResultDto>(_mapper.ConfigurationProvider)
                .FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
            result.Dossiers = _khoDbContext.PackageDossiers.AsNoTracking()
                .Where(pd => pd.SessionId == id)
                .OrderBy(pd => pd.ExcelDocumentId)
                .ThenBy(pd => pd.RowIndex)
                .ProjectTo<GetListPackageDossierDto>(_mapper.ConfigurationProvider)
                .ToList();
            var matchReport = _khoDbContext.PackageSessions.AsNoTracking().Where(ps => ps.Id == id).Select(ps => ps.MatchReport).FirstOrDefault();
            result.Excels = matchReport == null ? new() : JsonSerializer.Deserialize<List<ViewPackageExcelReportDto>>(matchReport) ?? new();
            return result;
        }

        // File của phiên theo đường dẫn, lọc theo gói / trạng thái
        public PagingResult<GetListPackageDocumentDto> FindDocumentPaging(int id, FindPagingPackageDocumentDto dto)
        {
            _logger.LogInformation($"{nameof(FindDocumentPaging)} id={id}, dto={JsonSerializer.Serialize(dto)}");
            var query = _khoDbContext.PackageDocuments.AsNoTracking()
                .Where(pd => pd.SessionId == id
                    && (dto.DossierId == null || pd.DossierId == dto.DossierId)
                    && (string.IsNullOrEmpty(dto.Status) || pd.Status == dto.Status));
            var total = query.Count();
            var items = query
                .OrderBy(pd => pd.RelativePath)
                .ThenBy(pd => pd.Id)
                .Paging(dto)
                .ProjectTo<GetListPackageDocumentDto>(_mapper.ConfigurationProvider)
                .ToList();
            return new PagingResult<GetListPackageDocumentDto> { Items = items, TotalItems = total };
        }

        // Huỷ phiên đang chờ / đang kiểm rồi dọn toàn bộ file của phiên trên kho file
        public async Task<PackageSessionProgressDto> Cancel(int id)
        {
            _logger.LogInformation($"{nameof(Cancel)} id={id}");
            var session = FindSession(id);
            if (!PackageSessionConst.CANCELLABLE_STATUSES.Contains(session.Status))
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionFinished);
            }
            var oldData = new { session.Id, session.Status };
            var now = GetVietnamTime();
            session.Status = PackageSessionConst.CANCELLED;
            session.FinishedDate = now;
            session.ModifiedBy = getCurrentUserId();
            session.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_PACKAGE_SESSION_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE, $"Hủy phiên đóng gói {id}",
                oldData, new { session.Id, session.Status });
            _khoDbContext.SaveChanges();

            await _fileStorageExternal.DeleteByPrefixAsync(BuildSessionObjectKeyPrefix(id));
            return GetProgress(id);
        }

        // Tác vụ kiểm phiên: đọc Excel, ghép file với dòng metadata, ghi kết quả theo lô và báo tiến độ; dừng khi phiên bị huỷ giữa chừng
        public async Task VerifyFromJob(int id, string userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(VerifyFromJob)} id={id}, userId={userId}");
            var session = FindSession(id);
            if (session.Status != PackageSessionConst.RUNNING)
            {
                return;
            }

            try
            {
                var config = _packageConfigService.GetVerifyConfig(session.PackageType, ParseMetadataTypes(session.MetadataTypes));
                var documents = _khoDbContext.PackageDocuments.Where(pd => pd.SessionId == id).OrderBy(pd => pd.Id).ToList();
                var workbooks = new List<PackageExcelWorkbook>();
                foreach (var excel in documents.Where(d => d.FileRole == PackageSessionConst.FILE_ROLE_EXCEL))
                {
                    Dictionary<string, SheetTable>? sheets = new(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        var sheetNames = (await _excelReaderExternal.GetSheetHeadersAsync(excel.ObjectKey))
                            .ToDictionary(s => s.SheetName, s => s.SheetName, StringComparer.OrdinalIgnoreCase);
                        foreach (var schema in config.Schemas.Where(s => sheetNames.ContainsKey(s.Name)))
                        {
                            sheets[schema.Name] = await _excelReaderExternal.ReadTableAsync(excel.ObjectKey, sheetNames[schema.Name]);
                        }
                    }
                    catch (UserFriendlyException ex)
                    {
                        _logger.LogWarning(ex, $"{nameof(VerifyFromJob)} excelObjectKey={excel.ObjectKey}");
                        sheets = null;
                    }
                    workbooks.Add(new PackageExcelWorkbook(excel, sheets));
                }

                var plan = BuildVerifyPlan(session, config, documents, workbooks, userId, GetVietnamTime());
                _khoDbContext.PackageDossiers.AddRange(plan.Dossiers.Select(d => d.Dossier));
                session.MatchReport = JsonSerializer.Serialize(plan.ExcelReports);
                _khoDbContext.SaveChanges();

                foreach (var batch in plan.Documents.OrderBy(c => c.FileRole == PackageSessionConst.FILE_ROLE_EXCEL ? 0 : 1).Chunk(PackageSessionConst.VERIFY_BATCH_SIZE))
                {
                    if (GetStatus(id) != PackageSessionConst.RUNNING)
                    {
                        return;
                    }
                    var now = GetVietnamTime();
                    foreach (var check in batch)
                    {
                        CompleteDocument(check, userId, now);
                    }
                    var doneDocuments = batch.Where(c => c.FileRole != PackageSessionConst.FILE_ROLE_EXCEL).ToList();
                    session.DoneDocument += doneDocuments.Count;
                    session.ErrorDocument += doneDocuments.Count(c => c.Errors.Count > 0);
                    session.WarningDocument += doneDocuments.Count(c => c.Errors.Count == 0 && c.Warnings.Count > 0);
                    session.ModifiedBy = userId;
                    session.ModifiedDate = now;
                    _khoDbContext.SaveChanges();
                    await progress.ReportAsync(session.TotalDocument == 0 ? BackgroundTaskConst.PROGRESS_DONE : session.DoneDocument * 100 / session.TotalDocument,
                        String.Format(PackageSessionConst.VERIFY_PROGRESS_FORMAT, session.DoneDocument, session.TotalDocument, session.ErrorDocument, session.WarningDocument));
                }

                if (GetStatus(id) != PackageSessionConst.RUNNING)
                {
                    return;
                }
                var finishedDate = GetVietnamTime();
                foreach (var dossierCheck in plan.Dossiers)
                {
                    CompleteDossier(dossierCheck, plan.Documents.Where(c => c.Dossier == dossierCheck.Dossier).Select(c => c.Document).ToList(), userId, finishedDate);
                }
                var dossiers = plan.Dossiers.Select(d => d.Dossier).ToList();
                var status = dossiers.Count == 0 || plan.HasErrorOutsideDossier || dossiers.Any(d => d.Status == PackageSessionConst.FAILED)
                    ? PackageSessionConst.FAILED
                    : dossiers.Any(d => d.Status == PackageSessionConst.WARNING) ? PackageSessionConst.WARNING : PackageSessionConst.PASSED;

                // Kết quả gói và trạng thái phiên chung một lần chốt; phiên chỉ đổi khi còn running để phiên vừa bị huỷ không bị ghi đè
                using var transaction = _khoDbContext.Database.BeginTransaction();
                _khoDbContext.SaveChanges();
                _khoDbContext.PackageSessions
                    .Where(ps => ps.Id == id && ps.Status == PackageSessionConst.RUNNING)
                    .ExecuteUpdate(u => u
                        .SetProperty(ps => ps.Status, status)
                        .SetProperty(ps => ps.FinishedDate, finishedDate)
                        .SetProperty(ps => ps.ModifiedBy, userId)
                        .SetProperty(ps => ps.ModifiedDate, finishedDate));
                transaction.Commit();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(VerifyFromJob)} id={id}");
                FailRunningSession(id, ex is UserFriendlyException ? ex.Message : PackageSessionConst.VERIFY_FAILED_MESSAGE, userId);
            }
        }

        // Tác vụ kiểm đã chốt mà phiên còn running (watchdog chốt Lỗi, job chết giữa chừng) thì chốt phiên failed cùng lý do của tác vụ
        public void FailInterruptedVerify(int id, string failReason)
        {
            _logger.LogInformation($"{nameof(FailInterruptedVerify)} id={id}");
            FailRunningSession(id, failReason, AuditLogConstants.SYSTEM_USER);
        }

        // Chốt phiên failed chỉ khi còn running, đọc ghi thẳng DB: phiên bị huỷ giữa chừng thì giữ cancelled
        private void FailRunningSession(int id, string failReason, string? modifiedBy)
        {
            var now = GetVietnamTime();
            var reason = Truncate(failReason, PackageSessionConst.REASON_MAX_LENGTH);
            _khoDbContext.PackageSessions
                .Where(ps => ps.Id == id && ps.Status == PackageSessionConst.RUNNING)
                .ExecuteUpdate(u => u
                    .SetProperty(ps => ps.Status, PackageSessionConst.FAILED)
                    .SetProperty(ps => ps.FailReason, reason)
                    .SetProperty(ps => ps.FinishedDate, now)
                    .SetProperty(ps => ps.ModifiedBy, modifiedBy)
                    .SetProperty(ps => ps.ModifiedDate, now));
        }

        private PackageSession FindSession(int id)
        {
            return _khoDbContext.PackageSessions.FirstOrDefault(ps => ps.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
        }

        // Trạng thái đọc thẳng từ DB, không qua entity đang theo dõi, để job thấy phiên đã bị huỷ từ nơi khác
        private string? GetStatus(int id)
        {
            return _khoDbContext.PackageSessions.AsNoTracking().Where(ps => ps.Id == id).Select(ps => ps.Status).FirstOrDefault();
        }

        // Ghi kết quả kiểm một file: có lỗi là failed, chỉ cảnh báo là warning, còn lại passed; lỗi trước cảnh báo trong lý do
        private static void CompleteDocument(PackageDocumentCheck check, string? modifiedBy, DateTime modifiedDate)
        {
            var document = check.Document;
            document.DossierId = check.Dossier?.Id;
            document.FileRole = check.FileRole;
            document.MetadataType = check.MetadataType;
            document.DocKey = check.DocKey == null ? null : Truncate(check.DocKey, PackageSessionConst.CODE_MAX_LENGTH);
            document.Status = check.Errors.Count > 0
                ? PackageSessionConst.FAILED
                : check.Warnings.Count > 0 ? PackageSessionConst.WARNING : PackageSessionConst.PASSED;
            var reason = string.Join(PackageSessionConst.REASON_SEPARATOR, check.Errors.Concat(check.Warnings));
            document.Reason = reason.Length == 0 ? null : Truncate(reason, PackageSessionConst.REASON_MAX_LENGTH);
            document.ModifiedBy = modifiedBy;
            document.ModifiedDate = modifiedDate;
        }

        // Kết quả một gói: lỗi của gói hoặc có file lỗi là failed; cảnh báo hoặc có file cảnh báo là warning; còn lại passed
        private static void CompleteDossier(PackageDossierCheck dossierCheck, List<PackageDocument> documents, string? modifiedBy, DateTime modifiedDate)
        {
            var dossier = dossierCheck.Dossier;
            dossier.Status = dossierCheck.Errors.Count > 0 || documents.Any(d => d.Status == PackageSessionConst.FAILED)
                ? PackageSessionConst.FAILED
                : dossierCheck.Warnings.Count > 0 || documents.Any(d => d.Status == PackageSessionConst.WARNING) ? PackageSessionConst.WARNING : PackageSessionConst.PASSED;
            var summary = string.Join(PackageSessionConst.REASON_SEPARATOR, dossierCheck.Errors.Concat(dossierCheck.Warnings));
            dossier.ErrorSummary = summary.Length == 0 ? null : Truncate(summary, PackageSessionConst.ERROR_SUMMARY_MAX_LENGTH);
            dossier.DocumentCount = documents.Count(d => d.FileRole == PackageSessionConst.FILE_ROLE_DATA);
            dossier.ModifiedBy = modifiedBy;
            dossier.ModifiedDate = modifiedDate;
        }

        #endregion

        #region Tải lên

        // Phiên phải có metadata gói và ít nhất một loại tài liệu, không trùng loại
        private static void EnsureValidSessionMetadataTypes(List<int> metadataTypes)
        {
            PackageConfigService.EnsureValidMetadataTypes(metadataTypes);
            if (metadataTypes.Distinct().Count() != metadataTypes.Count
                || !metadataTypes.Contains(PackageSchemaConst.METADATA_PACKAGE)
                || metadataTypes.Count < 2)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorMetadataTypeInvalid);
            }
        }

        // Đường dẫn tương đối đủ cho từng file, luôn nằm trong một thư mục gốc, không có ".."; chuẩn hoá dấu "/" và Unicode dựng sẵn
        private static List<string> NormalizeUploadPaths(int fileCount, List<string> relativePaths)
        {
            if (fileCount == 0 || fileCount > PackageSessionConst.MAX_FILES_PER_UPLOAD)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorUploadFileCountInvalid);
            }

            var normalizedPaths = relativePaths
                .Select(path => string.Join('/', path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Normalize(NormalizationForm.FormC))
                .ToList();
            if (normalizedPaths.Count != fileCount || normalizedPaths.Any(path => !path.Contains('/') || path.Split('/').Contains("..")))
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorRelativePathsRequired);
            }
            return normalizedPaths;
        }

        // Phân vai file theo đuôi: Excel metadata, file tài liệu đúng loại metadata của phiên (DIP nhận thêm PDF xác thực), còn lại từ chối hoặc bỏ qua
        private static PackageUploadCheck CheckUploadFile(int packageType, List<int> metadataTypes, string relativePath, long sizeBytes)
        {
            var fileName = relativePath[(relativePath.LastIndexOf('/') + 1)..];
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            // Kiểm trước đuôi: file khoá "~$x.xlsx" không được coi là Excel metadata
            if (PackageSessionConst.SYSTEM_FILE_NAMES.Contains(fileName) || fileName.StartsWith(PackageSessionConst.OFFICE_LOCK_FILE_PREFIX, StringComparison.Ordinal))
            {
                return new PackageUploadCheck(relativePath, fileName, extension, null, PackageSessionConst.SYSTEM_FILE_REASON, true);
            }
            if (extension == PackageSessionConst.EXCEL_EXTENSION)
            {
                return new PackageUploadCheck(relativePath, fileName, extension, PackageSessionConst.FILE_ROLE_EXCEL, null, false);
            }
            if (extension == PackageSessionConst.LEGACY_EXCEL_EXTENSION)
            {
                return new PackageUploadCheck(relativePath, fileName, extension, null, PackageSessionConst.LEGACY_EXCEL_REASON, false);
            }

            var acceptedExtensions = metadataTypes
                .Where(PackageSessionConst.DATA_EXTENSIONS.ContainsKey)
                .SelectMany(metadataType => PackageSessionConst.DATA_EXTENSIONS[metadataType])
                .ToHashSet();
            if (packageType == PackageConst.DIP)
            {
                acceptedExtensions.Add(PackageSessionConst.PDF_EXTENSION);
            }
            if (!acceptedExtensions.Contains(extension))
            {
                return new PackageUploadCheck(relativePath, fileName, extension, null, String.Format(PackageSessionConst.EXTENSION_NOT_ACCEPTED_FORMAT, extension), true);
            }

            var isMedia = PackageSessionConst.DATA_EXTENSIONS[PackageSchemaConst.METADATA_MEDIA].Contains(extension);
            var maxBytes = isMedia ? PackageSessionConst.MAX_MEDIA_BYTES : PackageSessionConst.MAX_DOCUMENT_BYTES;
            return sizeBytes > maxBytes
                ? new PackageUploadCheck(relativePath, fileName, extension, null, String.Format(PackageSessionConst.FILE_TOO_LARGE_FORMAT, maxBytes / 1024 / 1024), false)
                : new PackageUploadCheck(relativePath, fileName, extension, PackageSessionConst.FILE_ROLE_DATA, null, false);
        }

        // File nhận được mà đường dẫn đã có trong phiên (đợt trước) hoặc lặp lại trong cùng đợt thì bỏ qua: thử lại lô mất phản hồi
        // hay chọn lại cả thư mục sau F5 không sinh bản trùng (bản trùng làm cả gói lỗi trùng mã). Muốn thay file thì huỷ phiên tạo phiên mới
        private static List<PackageUploadCheck> SkipUploadedPaths(List<PackageUploadCheck> checks, IEnumerable<string> uploadedPaths)
        {
            var seenPaths = new HashSet<string>(uploadedPaths, StringComparer.OrdinalIgnoreCase);
            return checks
                .Select(check => check.IsAccepted && !seenPaths.Add(check.RelativePath)
                    ? check with { FileRole = null, Reason = PackageSessionConst.ALREADY_UPLOADED_REASON, IsSkipped = true }
                    : check)
                .ToList();
        }

        #endregion

        #region Kiểm

        // Ghép Excel từng thư mục với file: mỗi thư mục tối đa 1 Excel, file dùng Excel gần nhất đi ngược lên thư mục cha;
        // mỗi dòng sheet gói là một gói, dòng sheet tài liệu khớp file theo tên file (bỏ đuôi) = mã tài liệu
        private static PackageVerifyPlan BuildVerifyPlan(PackageSession session, PackageVerifyConfig config, List<PackageDocument> documents,
            List<PackageExcelWorkbook> workbooks, string? userId, DateTime now)
        {
            var packageSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE);
            var documentSchemas = config.Schemas.Where(s => s.MetadataType != PackageSchemaConst.METADATA_PACKAGE).ToList();
            var packageCodeElement = PackageSessionConst.PACKAGE_CODE_ELEMENTS.FirstOrDefault(e => packageSchema.Fields.Any(f => f.ElementName == e)) ?? String.Empty;
            var checks = documents.ToDictionary(d => d.Id, d => new PackageDocumentCheck(d));

            var excelByFolder = new Dictionary<string, PackageDocument?>(StringComparer.OrdinalIgnoreCase);
            foreach (var folderExcels in workbooks.Select(w => w.Excel).GroupBy(e => GetFolder(e.RelativePath), StringComparer.OrdinalIgnoreCase))
            {
                var isUnique = folderExcels.Count() == 1;
                excelByFolder[folderExcels.Key] = isUnique ? folderExcels.First() : null;
                foreach (var excel in folderExcels.Where(_ => !isUnique))
                {
                    checks[excel.Id].Errors.Add(String.Format(PackageSessionConst.FOLDER_MULTIPLE_EXCEL_FORMAT, folderExcels.Key, folderExcels.Count()));
                }
            }

            var excelContexts = new Dictionary<int, PackageExcelContext>();
            var reports = new List<PackageExcelReport>();
            foreach (var workbook in workbooks.Where(w => excelByFolder[GetFolder(w.Excel.RelativePath)] != null))
            {
                var excelErrors = checks[workbook.Excel.Id].Errors;
                var context = new PackageExcelContext(workbook.Excel, GetFolder(workbook.Excel.RelativePath));
                var sheetReports = new List<PackageSheetReport>();
                if (workbook.Sheets == null)
                {
                    excelErrors.Add(PackageSessionConst.EXCEL_UNREADABLE_MESSAGE);
                }
                foreach (var schema in workbook.Sheets == null ? new List<PackageVerifySchema>() : config.Schemas)
                {
                    if (!workbook.Sheets!.TryGetValue(schema.Name, out var table))
                    {
                        excelErrors.Add(String.Format(PackageSessionConst.SHEET_MISSING_FORMAT, schema.Name));
                        continue;
                    }
                    var match = MatchSheetColumns(schema, table.Headers);
                    sheetReports.Add(match.Report);
                    if (match.Report.MissingRequired.Count > 0)
                    {
                        excelErrors.Add(String.Format(PackageSessionConst.SHEET_MISSING_REQUIRED_FORMAT, schema.Name, string.Join(", ", match.Report.MissingRequired)));
                    }
                    context.Sheets[schema.MetadataType] = (match, table.Rows.Where(r => r.Cells.Any(c => NormalizeImportValue(c).Length > 0)).ToList());
                }
                reports.Add(new PackageExcelReport(workbook.Excel.Id, workbook.Excel.RelativePath, excelErrors, sheetReports));
                if (excelErrors.Count > 0)
                {
                    continue;
                }

                var (packageMatch, packageRows) = context.Sheets[PackageSchemaConst.METADATA_PACKAGE];
                if (session.PackageType == PackageConst.DIP && packageRows.Count != 1)
                {
                    excelErrors.Add(String.Format(PackageSessionConst.DIP_PACKAGE_ROW_COUNT_FORMAT, packageSchema.Name, packageRows.Count));
                    continue;
                }
                foreach (var row in packageRows)
                {
                    var packageCode = GetCell(packageMatch, row, packageCodeElement);
                    var dossier = new PackageDossier
                    {
                        SessionId = session.Id,
                        ExcelDocumentId = workbook.Excel.Id,
                        PackageCode = packageCode.Length == 0 ? null : Truncate(packageCode, PackageSessionConst.CODE_MAX_LENGTH),
                        RowIndex = row.SheetRowNumber,
                        FolderName = context.Folder,
                        Status = PackageSessionConst.PENDING,
                        CreatedBy = userId,
                        CreatedDate = now,
                    };
                    var dossierCheck = new PackageDossierCheck(dossier);
                    dossierCheck.Errors.AddRange(ValidateRow(session.PackageType, packageMatch, row, config.CodesByGroup, null)
                        .Select(e => String.Format(PackageSessionConst.ROW_ERROR_FORMAT, row.SheetRowNumber, e)));
                    if (packageCode.Length == 0)
                    {
                        dossierCheck.Errors.Add(String.Format(PackageSessionConst.PACKAGE_CODE_EMPTY_FORMAT, row.SheetRowNumber));
                    }
                    context.Dossiers.Add(dossierCheck);
                }
                foreach (var duplicates in context.Dossiers.Where(d => d.Dossier.PackageCode != null).GroupBy(d => d.Dossier.PackageCode!, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                {
                    foreach (var dossierCheck in duplicates)
                    {
                        dossierCheck.Errors.Add(String.Format(PackageSessionConst.PACKAGE_CODE_DUPLICATE_FORMAT, duplicates.Key, string.Join(", ", duplicates.Select(d => d.Dossier.RowIndex))));
                    }
                }

                foreach (var schema in documentSchemas)
                {
                    var (match, rows) = context.Sheets[schema.MetadataType];
                    foreach (var row in rows)
                    {
                        var docKey = ResolveDocKey(match, row).Normalize(NormalizationForm.FormC);
                        var (dossierCheck, dossierError) = FindDossier(context, packageSchema, match, row, docKey);
                        context.Rows.Add(new PackageDocumentRow(match, row, docKey, dossierCheck, dossierError));
                    }
                }
                excelContexts[workbook.Excel.Id] = context;
            }

            foreach (var check in checks.Values.Where(c => c.FileRole != PackageSessionConst.FILE_ROLE_EXCEL))
            {
                var folder = GetFolder(check.Document.RelativePath);
                PackageDocument? excel = null;
                var hasExcel = false;
                while (!hasExcel)
                {
                    hasExcel = excelByFolder.TryGetValue(folder, out excel);
                    if (folder.Length == 0)
                    {
                        break;
                    }
                    folder = GetFolder(folder);
                }
                if (!hasExcel)
                {
                    check.Errors.Add(PackageSessionConst.EXCEL_NOT_FOUND_MESSAGE);
                    continue;
                }
                if (excel == null || !excelContexts.TryGetValue(excel.Id, out var context))
                {
                    check.Errors.Add(excel == null
                        ? PackageSessionConst.EXCEL_INVALID_MESSAGE
                        : String.Format(PackageSessionConst.EXCEL_INVALID_WITH_PATH_FORMAT, excel.RelativePath));
                    continue;
                }

                var fileStem = Path.GetFileNameWithoutExtension(check.Document.FileName).Trim().Normalize(NormalizationForm.FormC);
                var dipDossier = session.PackageType == PackageConst.DIP ? context.Dossiers[0] : null;
                if (dipDossier != null && check.Document.Extension == PackageSessionConst.PDF_EXTENSION
                    && string.Equals(GetFolder(check.Document.RelativePath), context.Folder, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(fileStem, dipDossier.Dossier.PackageCode, StringComparison.OrdinalIgnoreCase))
                {
                    check.FileRole = PackageSessionConst.FILE_ROLE_DIP_AUTH;
                    check.Dossier = dipDossier.Dossier;
                    dipDossier.HasAuthFile = true;
                    if (check.Document.PdfAPart == null)
                    {
                        check.Warnings.Add(PackageSessionConst.DIP_AUTH_NOT_PDFA_MESSAGE);
                    }
                    continue;
                }

                var matchedRows = context.Rows.Where(r => string.Equals(r.DocKey, fileStem, StringComparison.OrdinalIgnoreCase)).ToList();
                if (matchedRows.Count == 0)
                {
                    check.Errors.Add(String.Format(PackageSessionConst.ROW_NOT_FOUND_FORMAT, fileStem));
                    continue;
                }
                if (matchedRows.Count > 1)
                {
                    check.Errors.Add(String.Format(PackageSessionConst.DOC_KEY_MULTIPLE_ROWS_FORMAT, fileStem,
                        string.Join(", ", matchedRows.Select(r => String.Format(PackageSessionConst.SHEET_ROW_FORMAT, r.Match.Schema.Name, r.Row.SheetRowNumber)))));
                    continue;
                }

                var documentRow = matchedRows[0];
                documentRow.HasFile = true;
                check.MetadataType = documentRow.Match.Schema.MetadataType;
                check.DocKey = documentRow.DocKey;
                if (documentRow.DossierCheck == null)
                {
                    check.Errors.Add(documentRow.DossierError!);
                    continue;
                }
                check.Dossier = documentRow.DossierCheck.Dossier;
                check.Errors.AddRange(ValidateRow(session.PackageType, documentRow.Match, documentRow.Row, config.CodesByGroup, check.Dossier.PackageCode)
                    .Select(e => String.Format(PackageSessionConst.SHEET_ROW_ERROR_FORMAT, documentRow.Match.Schema.Name, documentRow.Row.SheetRowNumber, e)));
                if (check.Document.Extension == PackageSessionConst.PDF_EXTENSION && !check.Document.IsSigned)
                {
                    check.Warnings.Add(PackageSessionConst.PDF_NOT_SIGNED_MESSAGE);
                }
                if (check.Document.Extension == PackageSessionConst.PDF_EXTENSION && check.Document.PdfAPart == null)
                {
                    check.Warnings.Add(PackageSessionConst.PDF_NOT_PDFA_MESSAGE);
                }
            }

            var dataChecks = checks.Values.Where(c => c.FileRole == PackageSessionConst.FILE_ROLE_DATA && c.Dossier != null).ToList();
            foreach (var duplicates in dataChecks.GroupBy(c => (c.Dossier, c.DocKey!.ToUpperInvariant())).Where(g => g.Count() > 1))
            {
                foreach (var check in duplicates)
                {
                    check.Errors.Add(String.Format(PackageSessionConst.DOC_KEY_DUPLICATE_FORMAT, check.DocKey, check.Dossier!.PackageCode,
                        string.Join(", ", duplicates.Select(d => d.Document.RelativePath))));
                }
            }

            foreach (var context in excelContexts.Values)
            {
                foreach (var documentRow in context.Rows.Where(r => !r.HasFile && r.DossierCheck != null))
                {
                    documentRow.DossierCheck!.Warnings.Add(String.Format(PackageSessionConst.ROW_WITHOUT_FILE_FORMAT,
                        documentRow.Match.Schema.Name, documentRow.Row.SheetRowNumber, documentRow.DocKey));
                }
                foreach (var dossierCheck in context.Dossiers.Where(d => session.PackageType == PackageConst.DIP && !d.HasAuthFile))
                {
                    dossierCheck.Errors.Add(String.Format(PackageSessionConst.DIP_AUTH_MISSING_FORMAT, dossierCheck.Dossier.PackageCode, PackageSessionConst.PDF_EXTENSION));
                }
            }

            var documentChecks = checks.Values.ToList();
            return new PackageVerifyPlan(
                excelContexts.Values.SelectMany(c => c.Dossiers).ToList(),
                documentChecks,
                reports,
                documentChecks.Any(c => c.Dossier == null && c.Errors.Count > 0));
        }

        // Gói của một dòng tài liệu: Excel chỉ 1 gói thì lấy gói đó; sheet có arcFileCode thì khớp đúng mã; còn lại lấy gói có mã là tiền tố dài nhất của mã tài liệu
        private static (PackageDossierCheck? DossierCheck, string? Error) FindDossier(PackageExcelContext context, PackageVerifySchema packageSchema, PackageSheetMatch match,
            SheetRow row, string docKey)
        {
            if (context.Dossiers.Count == 1)
            {
                return (context.Dossiers[0], null);
            }

            if (match.Schema.Fields.Any(f => f.ElementName == PackageSessionConst.ARC_FILE_CODE))
            {
                var arcFileCode = GetCell(match, row, PackageSessionConst.ARC_FILE_CODE);
                var dossier = context.Dossiers.FirstOrDefault(d => string.Equals(d.Dossier.PackageCode, arcFileCode, StringComparison.OrdinalIgnoreCase));
                return (dossier, dossier == null ? String.Format(PackageSessionConst.DOC_KEY_NOT_IN_PACKAGE_FORMAT, arcFileCode, packageSchema.Name) : null);
            }

            var longestDossier = context.Dossiers
                .Where(d => d.Dossier.PackageCode != null
                    && (string.Equals(docKey, d.Dossier.PackageCode, StringComparison.OrdinalIgnoreCase)
                        || docKey.StartsWith($"{d.Dossier.PackageCode}.", StringComparison.OrdinalIgnoreCase)))
                .MaxBy(d => d.Dossier.PackageCode!.Length);
            return (longestDossier, longestDossier == null ? String.Format(PackageSessionConst.DOC_KEY_NOT_IN_PACKAGE_FORMAT, docKey, packageSchema.Name) : null);
        }

        // Ô trống: lỗi khi trường bắt buộc, hoặc bắt buộc theo điều kiện mà ô điều kiện mang một trong các giá trị điều kiện;
        // ô có giá trị: kiểm độ dài, kiểu số / 0-1 / ngày, mã danh mục, và dạng mã văn bản của SIP
        private static List<string> ValidateRow(int packageType, PackageSheetMatch match, SheetRow row, Dictionary<string, HashSet<string>> codesByGroup, string? packageCode)
        {
            var errors = new List<string>();
            foreach (var field in match.Schema.Fields)
            {
                var label = String.Format(PackageSessionConst.FIELD_LABEL_FORMAT, field.DisplayName, field.ElementName);
                var value = GetCell(match, row, field.ElementName);
                if (value.Length == 0)
                {
                    var isRequired = field.Requirement == PackageSchemaFieldConst.REQUIRED
                        || (field.Requirement == PackageSchemaFieldConst.CONDITIONAL
                            && field.ConditionElement != null
                            && (field.ConditionValues ?? String.Empty).Split(',', StringSplitOptions.TrimEntries)
                                .Contains(GetCell(match, row, field.ConditionElement)));
                    if (isRequired)
                    {
                        errors.Add(String.Format(PackageSessionConst.FIELD_REQUIRED_FORMAT, label));
                    }
                    continue;
                }

                if (field.MaxLength.HasValue && value.Length > field.MaxLength.Value)
                {
                    errors.Add(String.Format(PackageSessionConst.FIELD_TOO_LONG_FORMAT, label, field.MaxLength));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER && !value.All(char.IsAsciiDigit))
                {
                    errors.Add(String.Format(PackageSessionConst.FIELD_NOT_NUMBER_FORMAT, label, value));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_BOOLEAN && value != "1" && value != "0")
                {
                    errors.Add(String.Format(PackageSessionConst.FIELD_NOT_BOOLEAN_FORMAT, label, value));
                }
                if (field.DataType == PackageSchemaFieldConst.DATA_TYPE_DATE)
                {
                    var isShortDateAllowed = PackageSessionConst.SHORT_DATE_PACKAGE_TYPES.Contains(packageType)
                        && PackageSessionConst.SHORT_DATE_ELEMENTS.Contains(field.ElementName);
                    var formats = isShortDateAllowed ? PackageSessionConst.SHORT_DATE_FORMATS : PackageSessionConst.FULL_DATE_FORMATS;
                    if (!DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    {
                        errors.Add(String.Format(PackageSessionConst.FIELD_DATE_INVALID_FORMAT, label, string.Join(", ", formats), value));
                    }
                }
                if (field.CodeGroup != null)
                {
                    var codes = codesByGroup.GetValueOrDefault(field.CodeGroup) ?? new HashSet<string>();
                    var values = field.AllowMultipleValues ? value.Split(',', StringSplitOptions.TrimEntries) : new[] { value };
                    var invalidValues = values.Where(v => !codes.Contains(v)).ToList();
                    if (invalidValues.Count > 0)
                    {
                        errors.Add(String.Format(PackageSessionConst.FIELD_CODE_INVALID_FORMAT, label, string.Join(",", invalidValues)));
                    }
                }
                if (field.ElementName == PackageSessionConst.DOC_CODE && packageType == PackageConst.SIP_HOSO
                    && !Regex.IsMatch(value, $"^{Regex.Escape(packageCode ?? String.Empty)}\\.[0-9]{{{PackageSessionConst.DOC_ORDINAL_LENGTH}}}$"))
                {
                    errors.Add(String.Format(PackageSessionConst.SIP_HOSO_DOC_CODE_INVALID_FORMAT, label, packageCode, PackageSessionConst.DOC_ORDINAL_LENGTH, value));
                }
                if (field.ElementName == PackageSessionConst.DOC_CODE && packageType == PackageConst.SIP_TAILIEU
                    && !Regex.IsMatch(value, $"\\.[0-9]{{{PackageSessionConst.DOC_ORDINAL_LENGTH}}}$"))
                {
                    errors.Add(String.Format(PackageSessionConst.SIP_TAILIEU_DOC_CODE_INVALID_FORMAT, label, PackageSessionConst.DOC_ORDINAL_LENGTH, value));
                }
            }
            return errors;
        }

        // Tiêu đề so với tên hiển thị trường: bỏ phần trong ngoặc, bỏ dấu, chữ thường, chỉ giữ chữ số / chữ cái
        private static string NormalizeHeader(string header)
        {
            var withoutParentheses = Regex.Replace(header, @"\([^)]*\)", " ");
            var decomposed = withoutParentheses.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }
                builder.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ');
            }
            return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        // Độ giống của tiêu đề: lấy cao hơn giữa Levenshtein theo ký tự và Dice theo từ
        private static double ScoreHeader(string normalizedHeader, string normalizedDisplayName)
        {
            if (normalizedHeader.Length == 0 || normalizedDisplayName.Length == 0)
            {
                return 0;
            }

            var previous = Enumerable.Range(0, normalizedDisplayName.Length + 1).ToArray();
            for (var i = 1; i <= normalizedHeader.Length; i++)
            {
                var current = new int[normalizedDisplayName.Length + 1];
                current[0] = i;
                for (var j = 1; j <= normalizedDisplayName.Length; j++)
                {
                    var cost = normalizedHeader[i - 1] == normalizedDisplayName[j - 1] ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
                }
                previous = current;
            }
            var levenshtein = 1 - (double)previous[normalizedDisplayName.Length] / Math.Max(normalizedHeader.Length, normalizedDisplayName.Length);

            var headerWords = normalizedHeader.Split(' ').ToHashSet();
            var displayNameWords = normalizedDisplayName.Split(' ').ToHashSet();
            var dice = 2.0 * headerWords.Intersect(displayNameWords).Count() / (headerWords.Count + displayNameWords.Count);
            return Math.Max(levenshtein, dice);
        }

        // Ghép cột theo độ giống từ cao xuống, mỗi cột và mỗi trường chỉ ghép một lần; độ giống dưới ngưỡng thì không ghép
        public static PackageSheetMatch MatchSheetColumns(PackageVerifySchema schema, IReadOnlyList<string> headers)
        {
            var candidates = new List<(int ColumnIndex, PackageSchemaField Field, double Score)>();
            for (var columnIndex = 0; columnIndex < headers.Count; columnIndex++)
            {
                var normalizedHeader = NormalizeHeader(headers[columnIndex]);
                foreach (var field in schema.Fields)
                {
                    var score = ScoreHeader(normalizedHeader, NormalizeHeader(field.DisplayName));
                    if (score >= PackageSessionConst.HEADER_MATCH_THRESHOLD)
                    {
                        candidates.Add((columnIndex, field, score));
                    }
                }
            }

            var columns = new Dictionary<string, int>();
            var matched = new List<PackageMatchedColumn>();
            var usedColumnIndexes = new HashSet<int>();
            foreach (var candidate in candidates.OrderByDescending(c => c.Score).ThenBy(c => c.ColumnIndex))
            {
                if (columns.ContainsKey(candidate.Field.ElementName) || !usedColumnIndexes.Add(candidate.ColumnIndex))
                {
                    continue;
                }
                columns[candidate.Field.ElementName] = candidate.ColumnIndex;
                matched.Add(new PackageMatchedColumn(headers[candidate.ColumnIndex], candidate.Field.ElementName, candidate.Field.DisplayName, Math.Round(candidate.Score, 2)));
            }

            var unmatchedFields = schema.Fields.Where(f => !columns.ContainsKey(f.ElementName)).ToList();
            return new PackageSheetMatch(schema, columns, new PackageSheetReport(
                schema.Name,
                schema.MetadataType,
                matched,
                unmatchedFields.Select(f => f.DisplayName).ToList(),
                unmatchedFields.Where(f => f.Requirement == PackageSchemaFieldConst.REQUIRED).Select(f => f.DisplayName).ToList(),
                headers.Where((header, index) => header.Length > 0 && !usedColumnIndexes.Contains(index)).ToList()));
        }

        // Dòng tài liệu khớp mã tài liệu, dùng khi dựng gói đọc lại Excel
        public static SheetRow FindDocumentRow(PackageSheetMatch match, IReadOnlyList<SheetRow> rows, string docKey)
        {
            return rows.FirstOrDefault(r => string.Equals(ResolveDocKey(match, r).Normalize(NormalizationForm.FormC), docKey, StringComparison.OrdinalIgnoreCase))
                ?? throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(PackageSessionConst.DOCUMENT_ROW_MISSING_FORMAT, docKey));
        }

        // Mã tài liệu của dòng (khớp với tên file): docId, rồi docCode, rồi arcDocCode; không có thì arcFileCode + "." + số thứ tự đệm 0
        private static string ResolveDocKey(PackageSheetMatch match, SheetRow row)
        {
            var elementNames = match.Schema.Fields.Select(f => f.ElementName).ToHashSet();
            if (elementNames.Contains(PackageSessionConst.DOC_ID))
            {
                return GetCell(match, row, PackageSessionConst.DOC_ID);
            }
            if (elementNames.Contains(PackageSessionConst.DOC_CODE))
            {
                return GetCell(match, row, PackageSessionConst.DOC_CODE);
            }
            if (elementNames.Contains(PackageSessionConst.ARC_DOC_CODE))
            {
                return GetCell(match, row, PackageSessionConst.ARC_DOC_CODE);
            }

            var arcFileCode = GetCell(match, row, PackageSessionConst.ARC_FILE_CODE);
            var docOrdinal = GetCell(match, row, PackageSessionConst.DOC_ORDINAL);
            return arcFileCode.Length == 0 || docOrdinal.Length == 0
                ? String.Empty
                : $"{arcFileCode}.{docOrdinal.PadLeft(PackageSessionConst.DOC_ORDINAL_LENGTH, '0')}";
        }

        // Giá trị ô của một thẻ metadata trong dòng; thẻ không ghép được cột thì rỗng
        public static string GetCell(PackageSheetMatch match, SheetRow row, string elementName)
        {
            return match.Columns.TryGetValue(elementName, out var columnIndex)
                ? NormalizeImportValue(row.GetCell(columnIndex))
                : String.Empty;
        }

        // Bỏ ở 2 đầu khoảng trắng và ký tự vô hình U+200B / U+FEFF (string.Trim không bỏ 2 ký tự này); chữ "null" / "undefined" là dữ liệu thật
        private static string NormalizeImportValue(string value)
        {
            if (String.IsNullOrEmpty(value))
            {
                return String.Empty;
            }

            var start = 0;
            var end = value.Length;
            while (start < end && IsBlankImportChar(value[start]))
            {
                start++;
            }
            while (end > start && IsBlankImportChar(value[end - 1]))
            {
                end--;
            }
            return value[start..end];
        }

        private static bool IsBlankImportChar(char character)
        {
            return char.IsWhiteSpace(character) || character == '​' || character == '﻿';
        }

        private static string GetFolder(string relativePath)
        {
            var separatorIndex = relativePath.LastIndexOf('/');
            return separatorIndex < 0 ? String.Empty : relativePath[..separatorIndex];
        }

        #endregion

        public static List<int> ParseMetadataTypes(string metadataTypes)
        {
            return metadataTypes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
        }

        public static string BuildSessionObjectKeyPrefix(int sessionId)
        {
            return $"{PackageSessionConst.OBJECT_KEY_PREFIX}/{sessionId}/";
        }

        public static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }

        // Id + trạng thái tác vụ nền đang giữ khoá độc quyền của phiên; khoá bị xoá khi tác vụ chốt nên chỉ ra tác vụ chưa xong
        public static (int? Id, int? Status) FindRunningTask(KhoDbContext khoDbContext, int sessionId)
        {
            var exclusiveKey = String.Format(BackgroundTaskConst.PACKAGE_SESSION_EXCLUSIVE_KEY_FORMAT, sessionId);
            var task = khoDbContext.BackgroundTasks.AsNoTracking()
                .Where(t => t.ExclusiveKey == exclusiveKey)
                .Select(t => new { t.Id, t.Status })
                .FirstOrDefault();
            return (task?.Id, task?.Status);
        }
    }
}
