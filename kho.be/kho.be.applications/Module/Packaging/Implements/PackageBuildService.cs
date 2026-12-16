using AutoMapper;
using AutoMapper.QueryableExtensions;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Dtos.PackageBuild;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Packaging.Implements
{
    public class PackageBuildService : BaseService, IPackageBuildService
    {
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPackageArchiveExternal _packageArchiveExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IExcelReaderExternal _excelReaderExternal;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;

        public PackageBuildService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PackageBuildService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPackageConfigService packageConfigService, IPackageArchiveExternal packageArchiveExternal, IFileStorageExternal fileStorageExternal,
            IExcelReaderExternal excelReaderExternal, IBackgroundJobExternal backgroundJobExternal, IBackgroundTaskService backgroundTaskService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _packageConfigService = packageConfigService;
            _packageArchiveExternal = packageArchiveExternal;
            _fileStorageExternal = fileStorageExternal;
            _excelReaderExternal = excelReaderExternal;
            _backgroundJobExternal = backgroundJobExternal;
            _backgroundTaskService = backgroundTaskService;
        }

        // Bắt đầu dựng gói cho mọi gói không lỗi của phiên đã kiểm: lưu mã phông + cơ quan lưu trữ, xoá ZIP lần trước rồi tạo tác vụ nền PACKAGE_BUILD.
        // Mã phông bắt buộc (nằm trong OBJID urn nên cấm ":"); mã + tên cơ quan lưu trữ trim, chuỗi trắng = không nhập, phải đủ cặp hoặc bỏ cả hai
        public async Task<PackageBuildProgressDto> Build(int id, BuildPackageSessionDto dto)
        {
            _logger.LogInformation($"{nameof(Build)} id={id}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var session = _khoDbContext.PackageSessions.FirstOrDefault(ps => ps.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
            var userName = _khoDbContext.Users.AsNoTracking().Where(u => u.Id == currentUserId).Select(u => u.UserName).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
            var dossiers = _khoDbContext.PackageDossiers.Where(pd => pd.SessionId == id).ToList();
            var buildTotal = dossiers.Count(d => d.Status != PackageSessionConst.FAILED);
            if (!PackageBuildConst.BUILDABLE_STATUSES.Contains(session.Status) || buildTotal == 0)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorBuildInvalid);
            }
            if (session.BuildStatus == PackageSessionConst.RUNNING)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorBuildRunning);
            }
            var fondsCode = dto.FondsCode?.Trim() ?? String.Empty;
            if (fondsCode.Length == 0 || fondsCode.Length > PackageBuildConst.FONDS_CODE_MAX_LENGTH || !Regex.IsMatch(fondsCode, PackageBuildConst.FONDS_CODE_PATTERN))
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorFondsCodeInvalid);
            }
            var archiveCode = String.IsNullOrWhiteSpace(dto.ArchiveCode) ? null : dto.ArchiveCode.Trim();
            var archiveName = String.IsNullOrWhiteSpace(dto.ArchiveName) ? null : dto.ArchiveName.Trim();
            if ((archiveCode == null) != (archiveName == null)
                || archiveCode?.Length > PackageBuildConst.ARCHIVE_MAX_LENGTH
                || archiveName?.Length > PackageBuildConst.ARCHIVE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorArchiveInvalid);
            }
            // Kiểm trước khi lưu để không có server thì phiên không bị treo "đang dựng"
            if (!_backgroundJobExternal.HasServerForQueue(BackgroundJobConst.QUEUE_DEFAULT))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }

            session.FondsCode = fondsCode;
            session.ArchiveCode = archiveCode;
            session.ArchiveName = archiveName;
            session.BuiltBy = userName;
            session.BuildStatus = PackageSessionConst.RUNNING;
            session.BuildTotal = buildTotal;
            session.BuildDone = 0;
            session.BuildFailReason = null;
            session.ModifiedBy = currentUserId;
            session.ModifiedDate = now;
            foreach (var dossier in dossiers)
            {
                ResetBuild(dossier, currentUserId, now);
            }
            AddAuditLog(AuditLogConstants.ACTION_PACKAGE_SESSION_BUILD, AuditLogConstants.ACTION_TYPE_UPDATE, $"Dựng gói TT05 phiên đóng gói {id}",
                null, new { session.Id, session.FondsCode, session.ArchiveCode, session.ArchiveName, session.BuildTotal });
            _khoDbContext.SaveChanges();

            // Xoá ZIP cũ trước khi đẩy tác vụ, không thì có thể xoá nhầm ZIP tác vụ mới vừa tải lên
            await _fileStorageExternal.DeleteByPrefixAsync(BuildPackagesObjectKeyPrefix(id));
            try
            {
                _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_PACKAGE_BUILD, BackgroundTaskConst.REF_TYPE_PACKAGE_SESSION, id.ToString(), Guid.NewGuid(),
                    new PackageSessionTaskParametersDto { SessionId = id }, String.Format(BackgroundTaskConst.PACKAGE_SESSION_EXCLUSIVE_KEY_FORMAT, id));
            }
            catch (Exception ex)
            {
                // Phiên đã lưu đang dựng mà không có tác vụ chạy thì chốt dựng lỗi, không để màn treo "đang dựng"; dựng lại được
                _logger.LogError(ex, $"{nameof(Build)} id={id}");
                FailRunningBuild(id, ex is UserFriendlyException ? ex.Message : PackageBuildConst.BUILD_FAILED_MESSAGE, currentUserId);
                throw;
            }
            return GetBuildProgress(id);
        }

        // Tiến độ dựng gói của phiên kèm id tác vụ nền đang giữ khoá của phiên
        public PackageBuildProgressDto GetBuildProgress(int id)
        {
            var progress = _khoDbContext.PackageSessions.AsNoTracking()
                .Where(ps => ps.Id == id)
                .ProjectTo<PackageBuildProgressDto>(_mapper.ConfigurationProvider)
                .FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
            (progress.BackgroundTaskId, progress.BackgroundTaskStatus) = PackageSessionService.FindRunningTask(_khoDbContext, id);
            return progress;
        }

        // Danh sách gói đã dựng kèm link tải tạm 1 giờ
        public List<GetListPackageBuildDto> GetPackages(int id)
        {
            _logger.LogInformation($"{nameof(GetPackages)} id={id}");
            if (!_khoDbContext.PackageSessions.Any(ps => ps.Id == id))
            {
                throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
            }
            var packages = _khoDbContext.PackageDossiers.AsNoTracking()
                .Where(pd => pd.SessionId == id && pd.PackageObjectKey != null)
                .OrderBy(pd => pd.ExcelDocumentId)
                .ThenBy(pd => pd.RowIndex)
                .ProjectTo<GetListPackageBuildDto>(_mapper.ConfigurationProvider)
                .ToList();
            foreach (var package in packages)
            {
                package.DownloadUrl = _fileStorageExternal.GetTemporaryUrl(package.PackageObjectKey, package.PackageFileName!, TimeSpan.FromHours(PackageBuildConst.PACKAGE_LINK_HOURS));
            }
            return packages;
        }

        // Tác vụ dựng: mỗi gói không lỗi ra 1 ZIP, báo tiến độ sau mỗi gói; gói dựng lỗi chỉ ghi vào ErrorSummary của gói, không dừng các gói khác
        public async Task BuildFromJob(int id, string userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(BuildFromJob)} id={id}, userId={userId}");
            var session = _khoDbContext.PackageSessions.FirstOrDefault(ps => ps.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.PackagingErrorSessionNotFound);
            if (session.BuildStatus != PackageSessionConst.RUNNING)
            {
                return;
            }

            try
            {
                // Lấy đủ 4 loại metadata vì schemas/ luôn có đủ 8 file kể cả khi phiên chỉ chọn văn bản
                var config = _packageConfigService.GetVerifyConfig(session.PackageType, PackageSchemaConst.METADATA_TYPES.ToList());
                var sessionMetadataTypes = PackageSessionService.ParseMetadataTypes(session.MetadataTypes);
                var sessionSchemas = config.Schemas.Where(s => sessionMetadataTypes.Contains(s.MetadataType)).ToList();
                var packageSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE);
                var archiveSchemas = config.Schemas
                    .Select(s => new PackageArchiveSchemaDto
                    {
                        XsdFileName = s.XsdFileName,
                        ElementNames = s.Fields.Select(f => f.ElementName).ToList(),
                    })
                    .ToList();
                var documents = _khoDbContext.PackageDocuments.Where(pd => pd.SessionId == id).OrderBy(pd => pd.Id).ToList();
                var dossiers = _khoDbContext.PackageDossiers
                    .Where(pd => pd.SessionId == id && pd.Status != PackageSessionConst.FAILED)
                    .OrderBy(d => d.ExcelDocumentId)
                    .ThenBy(d => d.RowIndex)
                    .ToList();
                var sheetsByExcel = new Dictionary<int, Dictionary<int, (PackageSheetMatch Match, IReadOnlyList<SheetRow> Rows)>>();

                foreach (var dossier in dossiers)
                {
                    // Phiên đã bị chốt dựng lỗi từ nơi khác (watchdog) thì dừng, không ghi đè kết quả
                    if (GetBuildStatus(id) != PackageSessionConst.RUNNING)
                    {
                        return;
                    }
                    var progressPercent = session.BuildDone * 100 / session.BuildTotal;
                    var progressText = String.Format(PackageBuildConst.BUILD_PROGRESS_FORMAT, session.BuildDone, session.BuildTotal);
                    try
                    {
                        // Đọc lại Excel một lần cho mọi gói khai trong cùng file; ghép cột lại cho ra đúng MatchReport lúc kiểm
                        if (!sheetsByExcel.TryGetValue(dossier.ExcelDocumentId, out var sheets))
                        {
                            var excel = documents.First(d => d.Id == dossier.ExcelDocumentId);
                            var sheetNames = (await _excelReaderExternal.GetSheetHeadersAsync(excel.ObjectKey))
                                .ToDictionary(s => s.SheetName, s => s.SheetName, StringComparer.OrdinalIgnoreCase);
                            sheets = new Dictionary<int, (PackageSheetMatch Match, IReadOnlyList<SheetRow> Rows)>();
                            foreach (var schema in sessionSchemas)
                            {
                                var table = await _excelReaderExternal.ReadTableAsync(excel.ObjectKey, sheetNames[schema.Name]);
                                sheets[schema.MetadataType] = (PackageSessionService.MatchSheetColumns(schema, table.Headers), table.Rows);
                            }
                            sheetsByExcel[dossier.ExcelDocumentId] = sheets;
                        }

                        var (packageMatch, packageRows) = sheets[PackageSchemaConst.METADATA_PACKAGE];
                        var packageRow = packageRows.FirstOrDefault(r => r.SheetRowNumber == dossier.RowIndex)
                            ?? throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(PackageBuildConst.PACKAGE_ROW_MISSING_FORMAT, dossier.RowIndex));
                        var dossierDocuments = documents.Where(d => d.DossierId == dossier.Id).ToList();
                        var archive = new PackageArchiveDto
                        {
                            PackageType = session.PackageType,
                            Objid = BuildPackageObjid(session.PackageType, session.FondsCode!, Guid.NewGuid()),
                            PackageCode = dossier.PackageCode!,
                            FondsCode = session.FondsCode!,
                            BuiltBy = session.BuiltBy!,
                            ArchiveCode = session.ArchiveCode,
                            ArchiveName = session.ArchiveName,
                            MetadataFilePrefix = packageSchema.MetadataFilePrefix,
                            Metadata = ResolveArchiveFields(session.PackageType, packageSchema)
                                .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = PackageSessionService.GetCell(packageMatch, packageRow, f.ElementName) })
                                .ToList(),
                            Schemas = archiveSchemas,
                            Files = dossierDocuments
                                .Where(d => d.FileRole == PackageSessionConst.FILE_ROLE_DATA)
                                .Select(d =>
                                {
                                    var schema = config.Schemas.First(s => s.MetadataType == d.MetadataType);
                                    var (match, rows) = sheets[schema.MetadataType];
                                    var row = PackageSessionService.FindDocumentRow(match, rows, d.DocKey!);
                                    return (row.SheetRowNumber, File: new PackageArchiveFileDto
                                    {
                                        MetadataType = schema.MetadataType,
                                        DocKey = d.DocKey!,
                                        Extension = d.Extension,
                                        MimeType = d.MimeType,
                                        ObjectKey = d.ObjectKey,
                                        Sha256 = d.Sha256,
                                        MetadataFilePrefix = schema.MetadataFilePrefix,
                                        Metadata = ResolveArchiveFields(session.PackageType, schema)
                                            .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = PackageSessionService.GetCell(match, row, f.ElementName) })
                                            .ToList(),
                                    });
                                })
                                .OrderBy(f => f.File.MetadataType)
                                .ThenBy(f => f.SheetRowNumber)
                                .Select(f => f.File)
                                .ToList(),
                            DocumentationFile = dossierDocuments
                                .Where(d => d.FileRole == PackageSessionConst.FILE_ROLE_DIP_AUTH)
                                .Select(d => new PackageArchiveFileDto
                                {
                                    DocKey = dossier.PackageCode!,
                                    Extension = d.Extension,
                                    MimeType = d.MimeType,
                                    ObjectKey = d.ObjectKey,
                                    Sha256 = d.Sha256,
                                })
                                .FirstOrDefault(),
                        };

                        var packageFileName = $"{Guid.NewGuid():D}{PackageBuildConst.ZIP_EXTENSION}";
                        var packageObjectKey = $"{BuildPackagesObjectKeyPrefix(id)}{packageFileName}";
                        // Gói có tệp ghi âm / ghi hình lớn chạy lâu: báo nhịp sống sau từng file với % cũ để watchdog không chốt nhầm
                        var packageSize = await _packageArchiveExternal.BuildAsync(archive, packageObjectKey, () => progress.ReportAsync(progressPercent, progressText));
                        dossier.PackageObjid = archive.Objid;
                        dossier.PackageObjectKey = packageObjectKey;
                        dossier.PackageFileName = packageFileName;
                        dossier.PackageSize = packageSize;
                        dossier.ModifiedBy = userId;
                        dossier.ModifiedDate = GetVietnamTime();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"{nameof(BuildFromJob)} id={id}, dossierId={dossier.Id}");
                        FailDossierBuild(dossier, ex is UserFriendlyException ? ex.Message : PackageBuildConst.BUILD_FAILED_MESSAGE, userId, GetVietnamTime());
                    }
                    session.BuildDone++;
                    session.ModifiedBy = userId;
                    session.ModifiedDate = GetVietnamTime();
                    _khoDbContext.SaveChanges();
                    await progress.ReportAsync(session.BuildDone * 100 / session.BuildTotal,
                        String.Format(PackageBuildConst.BUILD_PROGRESS_FORMAT, session.BuildDone, session.BuildTotal));
                }

                // Chốt khi phiên còn đang dựng, đọc ghi thẳng DB để không ghi đè trạng thái đã bị chốt lỗi từ nơi khác
                var hasPackage = dossiers.Any(d => d.PackageObjectKey != null);
                var finishedDate = GetVietnamTime();
                _khoDbContext.PackageSessions
                    .Where(ps => ps.Id == id && ps.BuildStatus == PackageSessionConst.RUNNING)
                    .ExecuteUpdate(u => u
                        .SetProperty(ps => ps.BuildStatus, hasPackage ? PackageBuildConst.DONE : PackageSessionConst.FAILED)
                        .SetProperty(ps => ps.BuildFailReason, hasPackage ? null : PackageBuildConst.ALL_PACKAGES_FAILED_MESSAGE)
                        .SetProperty(ps => ps.ModifiedBy, userId)
                        .SetProperty(ps => ps.ModifiedDate, finishedDate));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(BuildFromJob)} id={id}");
                FailRunningBuild(id, ex is UserFriendlyException ? ex.Message : PackageBuildConst.BUILD_FAILED_MESSAGE, userId);
            }
        }

        // Tác vụ dựng đã chốt mà phiên còn đang dựng (watchdog chốt Lỗi, job chết giữa chừng) thì chốt dựng lỗi cùng lý do của tác vụ
        public void FailInterruptedBuild(int id, string failReason)
        {
            _logger.LogInformation($"{nameof(FailInterruptedBuild)} id={id}");
            FailRunningBuild(id, failReason, AuditLogConstants.SYSTEM_USER);
        }

        // Chốt dựng lỗi chỉ khi phiên còn đang dựng, đọc ghi thẳng DB: entity đang theo dõi trong scope của job có thể cũ
        private void FailRunningBuild(int id, string failReason, string? modifiedBy)
        {
            var now = GetVietnamTime();
            var reason = PackageSessionService.Truncate(failReason, PackageSessionConst.REASON_MAX_LENGTH);
            _khoDbContext.PackageSessions
                .Where(ps => ps.Id == id && ps.BuildStatus == PackageSessionConst.RUNNING)
                .ExecuteUpdate(u => u
                    .SetProperty(ps => ps.BuildStatus, PackageSessionConst.FAILED)
                    .SetProperty(ps => ps.BuildFailReason, reason)
                    .SetProperty(ps => ps.ModifiedBy, modifiedBy)
                    .SetProperty(ps => ps.ModifiedDate, now));
        }

        // Trạng thái dựng gói đọc thẳng từ DB (không qua entity đang theo dõi), để job dựng thấy phiên đã bị chốt lỗi từ nơi khác
        private string? GetBuildStatus(int id)
        {
            return _khoDbContext.PackageSessions.AsNoTracking().Where(ps => ps.Id == id).Select(ps => ps.BuildStatus).FirstOrDefault();
        }

        // Dựng lại: bỏ ZIP cũ và lỗi dựng lần trước (đứng sau BUILD_ERROR_PREFIX), giữ nguyên lỗi / cảnh báo của bước kiểm
        private static void ResetBuild(PackageDossier dossier, string? modifiedBy, DateTime modifiedDate)
        {
            dossier.PackageObjid = null;
            dossier.PackageObjectKey = null;
            dossier.PackageFileName = null;
            dossier.PackageSize = null;
            var buildErrorIndex = dossier.ErrorSummary?.IndexOf(PackageBuildConst.BUILD_ERROR_PREFIX, StringComparison.Ordinal) ?? -1;
            if (buildErrorIndex >= 0)
            {
                var verifySummary = dossier.ErrorSummary![..buildErrorIndex].TrimEnd(' ', ';');
                dossier.ErrorSummary = verifySummary.Length == 0 ? null : verifySummary;
            }
            dossier.ModifiedBy = modifiedBy;
            dossier.ModifiedDate = modifiedDate;
        }

        // Lỗi dựng nối sau lỗi / cảnh báo bước kiểm; cắt bớt phần cũ để lỗi dựng không bị mất khi chạm trần độ dài
        private static void FailDossierBuild(PackageDossier dossier, string reason, string? modifiedBy, DateTime modifiedDate)
        {
            var buildError = $"{PackageBuildConst.BUILD_ERROR_PREFIX}{PackageSessionService.Truncate(reason, PackageBuildConst.BUILD_ERROR_MAX_LENGTH)}";
            var maxVerifyLength = PackageSessionConst.ERROR_SUMMARY_MAX_LENGTH - buildError.Length - PackageSessionConst.REASON_SEPARATOR.Length;
            dossier.ErrorSummary = dossier.ErrorSummary == null
                ? buildError
                : $"{PackageSessionService.Truncate(dossier.ErrorSummary, maxVerifyLength)}{PackageSessionConst.REASON_SEPARATOR}{buildError}";
            dossier.ModifiedBy = modifiedBy;
            dossier.ModifiedDate = modifiedDate;
        }

        // AIP: urn:{mã phông}:uuid:{UUID HOA} (tr.38, 115); SIP, DIP: uuid-{UUID HOA} (GM, tr.187, 244, 297)
        private static string BuildPackageObjid(int packageType, string fondsCode, Guid uuid)
        {
            var upperUuid = uuid.ToString().ToUpperInvariant();
            return PackageBuildConst.AIP_PACKAGE_TYPES.Contains(packageType) ? $"urn:{fondsCode}:uuid:{upperUuid}" : $"uuid-{upperUuid}";
        }

        // SIP_hoso cấp gói + văn bản phát đúng thứ tự thẻ gói mẫu, thẻ gói mẫu không có xếp sau theo SortOrder; loại khác giữ SortOrder (= thứ tự .xsd)
        private static List<PackageSchemaField> ResolveArchiveFields(int packageType, PackageVerifySchema schema)
        {
            if (packageType != PackageConst.SIP_HOSO || !PackageBuildConst.SIP_HOSO_ELEMENT_ORDERS.TryGetValue(schema.MetadataType, out var elementOrder))
            {
                return schema.Fields;
            }

            var positions = elementOrder.Select((elementName, index) => (elementName, index)).ToDictionary(e => e.elementName, e => e.index);
            return schema.Fields.OrderBy(f => positions.GetValueOrDefault(f.ElementName, int.MaxValue)).ToList();
        }

        public static string BuildPackagesObjectKeyPrefix(int sessionId)
        {
            return $"{PackageSessionService.BuildSessionObjectKeyPrefix(sessionId)}{PackageBuildConst.PACKAGES_FOLDER}/";
        }
    }
}
