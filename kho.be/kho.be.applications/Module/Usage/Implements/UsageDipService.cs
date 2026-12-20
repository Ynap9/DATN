using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Base.Interfaces.External.Usage;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Cryptography;

namespace kho.be.applications.Module.Usage.Implements
{
    // Gói DIP của một văn bản (TT05 Đ42, Phụ lục V): tệp gốc giữ nguyên chữ ký gốc + tệp văn bản xác thực PDF/A đã ký
    public class UsageDipService : BaseService, IUsageDipService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IPackageArchiveExternal _packageArchiveExternal;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IReadingCopyPdfExternal _readingCopyPdfExternal;
        private readonly ArchiveSettings _archiveSettings;

        public UsageDipService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageDipService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, IPackageArchiveExternal packageArchiveExternal, IPackageConfigService packageConfigService,
            IReadingCopyPdfExternal readingCopyPdfExternal, IOptions<ArchiveSettings> archiveSettings)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _packageArchiveExternal = packageArchiveExternal;
            _packageConfigService = packageConfigService;
            _readingCopyPdfExternal = readingCopyPdfExternal;
            _archiveSettings = archiveSettings.Value;
        }

        // 11 thông tin của Đ42.2 a–l; mã xác thực là AuthNo đã cấp, thời hạn sử dụng là hạn tải
        public byte[] BuildAuthenticationPdf(UsageCopy copy)
        {
            _logger.LogInformation($"{nameof(BuildAuthenticationPdf)} copyId={copy.Id}");
            var source = LoadSource(copy);
            var reader = _khoDbContext.Readers.Where(r => r.UserId == source.Request.ReaderUserId && r.Status == ReaderConst.STATUS_APPROVED)
                .OrderByDescending(r => r.Id).FirstOrDefault();
            var receiverName = reader?.FullName ?? _khoDbContext.Users.Where(u => u.Id == source.Request.ReaderUserId).Select(u => u.FullName).FirstOrDefault() ?? String.Empty;
            var codeNumber = source.Values.GetValueOrDefault(ArchiveConst.ELEMENT_CODE_NUMBER, String.Empty);
            var codeNotation = source.Values.GetValueOrDefault(ArchiveConst.ELEMENT_CODE_NOTATION, String.Empty);
            var code = codeNumber.Length > 0 && codeNotation.Length > 0
                ? String.Format(UsageCopyConst.CODE_FORMAT, codeNumber, codeNotation)
                : codeNumber + codeNotation;
            var rows = new List<(string Label, string Value)>
            {
                (UsageCopyConst.LABEL_AUTH_NO, copy.AuthNo ?? String.Empty),
                (UsageCopyConst.LABEL_ARCHIVE_NAME, _archiveSettings.Name.Trim()),
                (UsageCopyConst.LABEL_RECEIVER, String.Format(UsageCopyConst.RECEIVER_FORMAT, receiverName, reader?.IdentityNo ?? String.Empty)),
                (UsageCopyConst.LABEL_ARC_DOC_CODE, source.ArcDocCode),
                (UsageCopyConst.LABEL_CODE, code),
                (UsageCopyConst.LABEL_TYPE_NAME, FindTypeName(source.Values.GetValueOrDefault(ArchiveConst.ELEMENT_TYPE_NAME, String.Empty))),
                (UsageCopyConst.LABEL_SUBJECT, source.Values.GetValueOrDefault(ArchiveConst.ELEMENT_SUBJECT, String.Empty)),
                (UsageCopyConst.LABEL_PURPOSE, source.Request.Purpose),
                (UsageCopyConst.LABEL_ISSUED_DATE, GetVietnamTime().ToString(UsageCopyConst.AUTH_DATE_FORMAT, CultureInfo.InvariantCulture)),
                (UsageCopyConst.LABEL_VALID_UNTIL, copy.DownloadUntil == null ? String.Empty
                    : String.Format(UsageCopyConst.VALID_UNTIL_FORMAT, copy.DownloadUntil.Value.ToString(UsageCopyConst.AUTH_DATE_FORMAT, CultureInfo.InvariantCulture))),
                (UsageCopyConst.LABEL_COPIES, UsageCopyConst.AUTH_COPIES),
            };
            return _readingCopyPdfExternal.BuildAuthenticationPdf(UsageCopyConst.AUTH_TITLE, rows);
        }

        // Đóng ZIP theo Phụ lục V: EAD cấp gói mô tả yêu cầu khai thác, EAD_doc 20 trường của văn bản, tệp xác thực ở documentation/
        public async Task<string> Build(UsageCopy copy, string? builtByUserId, Func<Task>? onStepDone = null)
        {
            _logger.LogInformation($"{nameof(Build)} copyId={copy.Id}");
            if (copy.SignedObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotPackable);
            }
            var source = LoadSource(copy);
            var config = _packageConfigService.GetVerifyConfig(PackageConst.DIP, PackageSchemaConst.METADATA_TYPES.ToList());
            var packageSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE);
            var textSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT);
            var organizationScope = _khoDbContext.Readers.Where(r => r.UserId == source.Request.ReaderUserId && r.Status == ReaderConst.STATUS_APPROVED)
                .OrderByDescending(r => r.Id).Select(r => (int?)r.OrganizationScope).FirstOrDefault();
            var packageValues = new Dictionary<string, string>
            {
                [PackageSessionConst.REQUEST_ID] = source.Request.Code,
                [UsageCopyConst.DIP_REQUEST_DATE_ELEMENT] = source.Request.ReceivedDate.ToString(UsageCopyConst.DIP_DATE_FORMAT, CultureInfo.InvariantCulture),
                [UsageCopyConst.DIP_PURPOSE_ELEMENT] = organizationScope == ReaderConst.ORGANIZATION_INTERNAL ? UsageCopyConst.DIP_PURPOSE_OFFICIAL : UsageCopyConst.DIP_PURPOSE_PERSONAL,
                [UsageCopyConst.DIP_PURPOSE_CONTENT_ELEMENT] = Truncate(source.Request.Purpose, packageSchema, UsageCopyConst.DIP_PURPOSE_CONTENT_ELEMENT),
                [UsageCopyConst.DIP_FEE_OBJECT_ELEMENT] = UsageCopyConst.DIP_FEE_OBJECT_OTHER,
                [UsageCopyConst.DIP_RESEARCH_TOPIC_ELEMENT] = Truncate(source.Request.ResearchTopic ?? source.Request.Purpose, packageSchema, UsageCopyConst.DIP_RESEARCH_TOPIC_ELEMENT),
            };
            var documentValues = new Dictionary<string, string>(source.Values)
            {
                [PackageSessionConst.DOC_ID] = source.Document.DocId,
                [PackageSessionConst.ARC_DOC_CODE] = source.ArcDocCode,
            };
            var authPdf = await _fileStorageExternal.DownloadAsync(copy.SignedObjectKey);
            var builtBy = builtByUserId == null ? null : _khoDbContext.Users.Where(u => u.Id == builtByUserId).Select(u => u.FullName).FirstOrDefault();
            var archive = new PackageArchiveDto
            {
                PackageType = PackageConst.DIP,
                Objid = PackageUtils.BuildPackageObjid(PackageConst.DIP, source.FondsCode, Guid.NewGuid()),
                PackageCode = source.Request.Code,
                FondsCode = source.FondsCode,
                BuiltBy = builtBy ?? PreservationEventConst.AGENT_SYSTEM,
                ArchiveCode = _archiveSettings.Code,
                ArchiveName = _archiveSettings.Name,
                MetadataFilePrefix = packageSchema.MetadataFilePrefix,
                Metadata = packageSchema.Fields
                    .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = packageValues.GetValueOrDefault(f.ElementName, String.Empty) })
                    .ToList(),
                Schemas = config.Schemas
                    .Select(s => new PackageArchiveSchemaDto { XsdFileName = s.XsdFileName, ElementNames = s.Fields.Select(f => f.ElementName).ToList() })
                    .ToList(),
                // Tệp gốc hiện hành (H3), không qua bản đọc / cắt trang để còn chữ ký gốc (Đ42.1)
                Files =
                [
                    new PackageArchiveFileDto
                    {
                        MetadataType = PackageSchemaConst.METADATA_TEXT,
                        DocKey = source.Document.DocId,
                        Extension = ArchiveConst.PDF_EXTENSION,
                        MimeType = ArchiveConst.PDF_MIME_TYPE,
                        ObjectKey = source.Document.ObjectKey,
                        Sha256 = source.Document.Sha256,
                        MetadataFilePrefix = textSchema.MetadataFilePrefix,
                        Metadata = textSchema.Fields
                            .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = documentValues.GetValueOrDefault(f.ElementName, String.Empty) })
                            .ToList(),
                    },
                ],
                // Cùng vị trí với tệp xác thực mà module Đóng gói đọc ở gói DIP (FILE_ROLE_DIP_AUTH): documentation/<requestID>.pdf
                DocumentationFile = new PackageArchiveFileDto
                {
                    DocKey = source.Request.Code,
                    Extension = ArchiveConst.PDF_EXTENSION,
                    MimeType = ArchiveConst.PDF_MIME_TYPE,
                    ObjectKey = copy.SignedObjectKey,
                    Sha256 = Convert.ToHexString(SHA256.HashData(authPdf)),
                },
            };
            var objectKey = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.PACKAGE_OBJECT_KEY_FORMAT, copy.Id);
            await _packageArchiveExternal.BuildAsync(archive, objectKey, onStepDone);
            return objectKey;
        }

        private DipSource LoadSource(UsageCopy copy)
        {
            if (String.IsNullOrWhiteSpace(_archiveSettings.Name) || String.IsNullOrWhiteSpace(_archiveSettings.Code))
            {
                _logger.LogError($"{nameof(LoadSource)} {UsageCopyConst.ARCHIVE_INFO_MISSING_LOG}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyFailed);
            }
            var request = _khoDbContext.UsageRequests.AsNoTracking().First(r => r.Id == copy.RequestId);
            var document = _khoDbContext.ArchiveDocuments.AsNoTracking().FirstOrDefault(d => d.Id == copy.DocumentId)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotServed);
            var dossier = _khoDbContext.ArchiveDossiers.AsNoTracking().First(d => d.Id == document.DossierId);
            var fondsCode = _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => f.Id == dossier.FondsId).Select(f => f.Code).First();
            // Chỉ trường TT05 ra gói, như khi dựng AIP
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where v.DocumentId == document.Id && f.Source == DocumentTypeConst.SOURCE_TT05
                          select new { f.Code, v.Value })
                         .AsEnumerable()
                         .GroupBy(v => v.Code)
                         .ToDictionary(g => g.Key, g => g.First().Value ?? String.Empty);
            var arcFileCode = $"{_archiveSettings.Code}.{dossier.FileCode}";
            var arcDocCode = $"{arcFileCode}.{document.OrderNo.ToString(CultureInfo.InvariantCulture).PadLeft(PackageSessionConst.DOC_ORDINAL_LENGTH, '0')}";
            return new DipSource(request, document, fondsCode, arcDocCode, values);
        }

        // Văn bản lưu mã loại (bảng mã typeName); tệp xác thực ghi tên loại, không có trong bảng mã thì giữ nguyên giá trị
        private string FindTypeName(string code)
        {
            return _khoDbContext.PackageCodeValues.Where(c => c.CodeGroup == PackageCodeGroupConst.TYPE_NAME && c.Code == code).Select(c => c.Name).FirstOrDefault() ?? code;
        }

        private static string Truncate(string value, PackageVerifySchema schema, string elementName)
        {
            var max = schema.Fields.FirstOrDefault(f => f.ElementName == elementName)?.MaxLength;
            return max != null && value.Length > max ? value[..max.Value] : value;
        }

        private sealed record DipSource(UsageRequest Request, kho.be.domain.Module.Archive.Entities.ArchiveDocument Document, string FondsCode, string ArcDocCode,
            Dictionary<string, string> Values);
    }
}
