using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Packaging;
using System.Globalization;
using System.IO.Compression;

namespace kho.be.applications.Module.Archive.Implements
{
    // Một gói đã đọc đạt, chờ ghi thành hồ sơ: trạng thái, mã hồ sơ và khoá PDF do nơi gọi quyết
    internal sealed record ArchivePackageWriteItem(
        ArchivePackageReadResult Read,
        AccessionPackage Package,
        int Status,
        int? DuplicateOfId,
        Func<string, string> DocumentObjectKey);

    // Phần đọc ZIP và ghi hồ sơ dùng chung giữa nạp gói của kho và kiểm gói thu nộp. Để static (không thành service) vì không giữ
    // trạng thái, chỉ hai nơi gọi và mỗi nơi đã có sẵn KhoDbContext / dịch vụ cần truyền vào; transaction do nơi gọi mở
    internal static class ArchivePackageWriter
    {
        // Luật đọc gói theo cấu hình đóng gói hiện hành; includeTailieu = true ở đường thu nộp (nhận thêm SIP_tailieu)
        public static ArchivePackageReadContext BuildReadContext(KhoDbContext khoDbContext, IPackageConfigService packageConfigService, string fondsCode, bool includeTailieu,
            string? registrationCode = null)
        {
            List<int> metadataTypes = [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT];
            var sipConfig = packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, metadataTypes);
            var aipConfig = packageConfigService.GetVerifyConfig(PackageConst.AIP_HOSO, metadataTypes);
            var tailieuConfig = includeTailieu ? packageConfigService.GetVerifyConfig(PackageConst.SIP_TAILIEU, metadataTypes) : null;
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
                khoDbContext.DocumentTypes.Select(t => t.Code).ToHashSet(),
                tailieuConfig?.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE).Fields,
                tailieuConfig?.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT).Fields,
                registrationCode);
        }

        // Tách PDF từng văn bản của gói lên kho tệp; báo nhịp sống sau từng tệp cho watchdog
        public static async Task UploadPdfsAsync(IFileStorageExternal fileStorageExternal, Dictionary<string, ZipArchiveEntry> entries,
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
                    await fileStorageExternal.UploadPrivateAsync(content, documentObjectKey(document.DocId), ArchiveConst.PDF_MIME_TYPE);
                }
                finally
                {
                    File.Delete(pdfPath);
                }
                await heartbeat();
            }
        }

        // Ghi hồ sơ, văn bản, dữ liệu trường và hai sự kiện PREMIS (tạo gói thông tin, kiểm toàn vẹn) cho các gói đạt; trả hồ sơ cùng thứ tự.
        // Hồ sơ vào nhóm Chưa phân loại của phông, luôn chờ dựng AIP; nơi gọi mở transaction và SaveChanges phần còn lại
        public static List<ArchiveDossier> WriteDossiers(KhoDbContext khoDbContext, IPreservationEventService preservationEventService,
            Accession accession, ArchivePackageReadContext context, List<ArchivePackageWriteItem> items, string? userId, DateTime now)
        {
            var unclassifiedGroupId = khoDbContext.FondsGroups.Where(g => g.FondsId == accession.FondsId && g.IsSystem).Select(g => g.Id).First();
            var documentTypeIds = khoDbContext.DocumentTypes.Select(t => new { t.Id, t.Code }).ToDictionary(t => t.Code, t => t.Id);
            var fieldIds = khoDbContext.DocumentFields.Where(f => f.Source == DocumentTypeConst.SOURCE_TT05)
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
                    AipOutdated = true,
                    CreatedBy = userId,
                    CreatedDate = now,
                };
                khoDbContext.ArchiveDossiers.Add(dossier);
                dossiers.Add(dossier);
            }
            khoDbContext.SaveChanges();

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
                        FileName = Truncate($"{source.DocId}{ArchiveConst.PDF_EXTENSION}", ArchiveConst.FILE_NAME_MAX_LENGTH),
                        ObjectKey = items[index].DocumentObjectKey(source.DocId),
                        FileSize = source.Size,
                        Sha256 = source.Sha256,
                        Warning = source.Warning,
                        CreatedBy = userId,
                        CreatedDate = now,
                    };
                    khoDbContext.ArchiveDocuments.Add(document);
                    newDocuments.Add((document, source));
                }
            }
            khoDbContext.SaveChanges();

            foreach (var (document, source) in newDocuments)
            {
                foreach (var (code, value) in source.Values.Where(v => v.Value.Length > 0))
                {
                    if (!fieldIds.TryGetValue((document.DocumentTypeId, code), out var fieldId))
                    {
                        continue;
                    }
                    var dataType = fieldDataTypes.GetValueOrDefault(code);
                    khoDbContext.ArchiveDocumentDatas.Add(new ArchiveDocumentData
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

            for (var index = 0; index < items.Count; index++)
            {
                var dossier = dossiers[index];
                var item = items[index];
                preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_INFORMATION_PACKAGE_CREATION,
                    String.Format(ArchiveConst.EVENT_RECEIVED_FORMAT, item.Package.FileName), PreservationEventConst.OUTCOME_SUCCESS, userId);
                preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_FIXITY_CHECK,
                    String.Format(ArchiveConst.EVENT_FIXITY_FORMAT, item.Read.VerifiedFileCount, item.Read.CheckedFileCount), PreservationEventConst.OUTCOME_SUCCESS, userId);
            }
            return dossiers;
        }

        // Cắt chuỗi cho vừa độ dài cột
        public static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }
    }
}
