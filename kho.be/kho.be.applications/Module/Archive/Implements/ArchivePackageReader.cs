using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace kho.be.applications.Module.Archive.Implements
{
    // Đọc và kiểm một gói SIP_hoso (một hồ sơ): cấu trúc METS, mã băm SHA-256, thẻ và giá trị EAD theo cấu hình đóng gói
    public static class ArchivePackageReader
    {
        private static readonly XNamespace MetsNamespace = PackageBuildConst.METS_NAMESPACE;
        private static readonly XNamespace XlinkNamespace = PackageBuildConst.XLINK_NAMESPACE;
        private static readonly XNamespace CsipNamespace = ArchiveConst.CSIP_NAMESPACE;

        // Đọc cả gói; lỗi chặn gom vào Errors (không ném), cảnh báo vào Warnings
        public static ArchivePackageReadResult Read(ZipArchive zip, ArchivePackageReadContext context)
        {
            var entries = IndexEntries(zip);
            // Gói do kho tự đóng bọc một thư mục gốc: METS.xml nông nhất là gốc gói
            var rootMetsPath = entries.Keys
                .Where(IsMetsPath)
                .OrderBy(p => p.Count(c => c == '/'))
                .FirstOrDefault();
            if (rootMetsPath == null || rootMetsPath.Contains($"{PackageBuildConst.REPRESENTATION_FOLDER}/"))
            {
                var result = new ArchivePackageReadResult();
                result.Errors.Add(AccessionConst.METS_MISSING);
                return result;
            }
            return ReadAt(entries, rootMetsPath, context);
        }

        // METS.xml gốc của từng gói trong một ZIP chứa nhiều thư mục gói (ZIP thu nộp): bỏ METS của representations và METS nằm
        // trong thư mục của một gói khác
        public static List<string> FindPackageRoots(Dictionary<string, ZipArchiveEntry> entries)
        {
            var candidates = entries.Keys
                .Where(p => IsMetsPath(p) && !p.Contains($"{PackageBuildConst.REPRESENTATION_FOLDER}/"))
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

        // Đọc một gói có METS.xml gốc ở rootMetsPath
        public static ArchivePackageReadResult ReadAt(Dictionary<string, ZipArchiveEntry> entries, string rootMetsPath, ArchivePackageReadContext context)
        {
            var result = new ArchivePackageReadResult();
            var root = rootMetsPath[..^PackageBuildConst.METS_FILE_NAME.Length];

            var rootMets = LoadXml(entries, rootMetsPath, result);
            if (rootMets == null)
            {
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
                ? LoadXml(entries, representationMetsPath, result)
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
                CheckSubmissionAgreementCode(result, context.RegistrationCode);
                ValidateValues(result.PackageType, context, packageFields, result.DossierValues, AccessionConst.DOSSIER_LABEL, result.FileCode, result);
                // SIP cho trống mà AIP_hoso bắt buộc (vd. Mức độ tin cậy): vẫn nạp, chưa dựng được AIP tới khi viên chức điền.
                // Gói tài liệu chưa dựng AIP ở bước thu nộp nên không so
                if (result.PackageType == PackageConst.SIP_HOSO)
                {
                    AddAipMissingWarnings(context.AipPackageFields, result.DossierValues, AccessionConst.DOSSIER_LABEL, result);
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
            foreach (var docPath in docPaths)
            {
                var fileName = docPath[(docPath.LastIndexOf('/') + 1)..];
                var docId = fileName[ArchiveConst.EAD_DOC_PREFIX.Length..^ArchiveConst.XML_EXTENSION.Length];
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
                ValidateValues(result.PackageType, context, textFields, values, fileName, result.FileCode, result);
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
                    AddAipMissingWarnings(context.AipTextFields, values, fileName, result);
                }

                var pdfPath = $"{representationRoot}{PackageBuildConst.DATA_FOLDER}/{docId}{ArchiveConst.PDF_EXTENSION}";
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

            if (result.PackageType == PackageConst.SIP_TAILIEU)
            {
                FillPackageValues(result);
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

        // Gói tài liệu không có thời hạn / chế độ / số trang ở EAD.xml: lấy từ văn bản — thời hạn dài nhất (01 thắng mọi số năm),
        // chế độ hạn chế nhất (mã lớn nhất), tổng số trang
        private static void FillPackageValues(ArchivePackageReadResult result)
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

        // Đường dẫn là một tệp METS.xml
        private static bool IsMetsPath(string path)
        {
            return path == PackageBuildConst.METS_FILE_NAME || path.EndsWith($"/{PackageBuildConst.METS_FILE_NAME}", StringComparison.Ordinal);
        }

        // Tệp trong ZIP theo đường dẫn dùng '/', bỏ mục thư mục
        public static Dictionary<string, ZipArchiveEntry> IndexEntries(ZipArchive zip)
        {
            return zip.Entries.Where(e => !e.FullName.EndsWith('/'))
                .GroupBy(e => e.FullName.Replace('\\', '/'))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        // Tệp METS ghi ở dmdSec/mdRef và fileSec/fileGrp/file: phải có trong gói và khớp SHA-256; fileGrp Holeyfile / .fetch.txt là tài liệu liên kết
        private static void CheckReferencedFiles(XDocument mets, string baseFolder, Dictionary<string, ZipArchiveEntry> entries,
            Dictionary<string, (string Sha256, long Size)> checksums, HashSet<string> referencedPaths, ArchivePackageReadResult result)
        {
            var references = new List<(string Href, string? Checksum)>();
            references.AddRange(mets.Descendants(MetsNamespace + "dmdSec").Descendants(MetsNamespace + "mdRef")
                .Select(m => ((string?)m.Attribute(XlinkNamespace + "href") ?? String.Empty, (string?)m.Attribute("CHECKSUM"))));
            foreach (var fileGroup in mets.Descendants(MetsNamespace + "fileSec").Descendants(MetsNamespace + "fileGrp"))
            {
                if (((string?)fileGroup.Attribute("USE") ?? String.Empty).Contains(ArchiveConst.HOLEY_FILE_GROUP_USE, StringComparison.OrdinalIgnoreCase))
                {
                    AddOnce(result.Errors, AccessionConst.LINKED_DOCUMENT_UNSUPPORTED);
                }
                references.AddRange(fileGroup.Elements(MetsNamespace + "file")
                    .Select(f => ((string?)f.Element(MetsNamespace + "FLocat")?.Attribute(XlinkNamespace + "href") ?? String.Empty, (string?)f.Attribute("CHECKSUM"))));
            }

            foreach (var (href, checksum) in references.Where(r => r.Href.Length > 0))
            {
                if (href.EndsWith(ArchiveConst.FETCH_FILE_SUFFIX, StringComparison.OrdinalIgnoreCase))
                {
                    AddOnce(result.Errors, AccessionConst.LINKED_DOCUMENT_UNSUPPORTED);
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
        private static Dictionary<string, string>? ReadSimpleDc(Dictionary<string, ZipArchiveEntry> entries, string path, string label,
            List<PackageSchemaField> fields, ArchivePackageReadResult result)
        {
            var document = LoadXml(entries, path, result);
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

        // Luật giá trị của cấu hình đóng gói (helper chung) + thời hạn chỉ nhận 01 + chặn tài liệu Mật; dạng mã văn bản chỉ cảnh báo
        private static void ValidateValues(int packageType, ArchivePackageReadContext context, List<PackageSchemaField> fields, Dictionary<string, string> values,
            string label, string? fileCode, ArchivePackageReadResult result)
        {
            var validation = PackageFieldValidator.Validate(packageType, fields, e => values.GetValueOrDefault(e, String.Empty),
                context.CodesByGroup, fileCode);
            if (values.GetValueOrDefault(ArchiveConst.ELEMENT_MODE) == ArchiveConst.MODE_SECRET)
            {
                AddOnce(result.Errors, AccessionConst.SECRET_MODE_BLOCKED);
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
        // altRecordID chỉ cảnh báo, không chặn: gói theo TT05 ghi mã đăng ký yêu cầu nộp, gói mẫu FPT ghi mã hồ sơ; khớp một trong hai là đúng
        private static void CheckSubmissionAgreementCode(ArchivePackageReadResult result, string? registrationCode)
        {
            var code = result.SubmissionAgreementCode;
            if (String.IsNullOrEmpty(code))
            {
                result.Warnings.Add(AccessionConst.SUBMISSION_AGREEMENT_MISSING);
                return;
            }
            if (result.FileCode == null
                || String.Equals(code, result.FileCode, StringComparison.OrdinalIgnoreCase)
                || String.Equals(code, registrationCode, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            result.Warnings.Add(String.Format(AccessionConst.SUBMISSION_AGREEMENT_MISMATCH_FORMAT, code, result.FileCode,
                registrationCode == null ? String.Empty : String.Format(AccessionConst.SUBMISSION_AGREEMENT_REGISTRATION_FORMAT, registrationCode)));
        }

        private static void AddAipMissingWarnings(List<PackageSchemaField> aipFields, Dictionary<string, string> values, string label, ArchivePackageReadResult result)
        {
            foreach (var field in aipFields.Where(f => f.Requirement == PackageSchemaFieldConst.REQUIRED
                && !ArchiveConst.AIP_GENERATED_ELEMENTS.Contains(f.ElementName)))
            {
                if (values.GetValueOrDefault(field.ElementName, String.Empty).Length == 0)
                {
                    result.Warnings.Add(String.Format(AccessionConst.AIP_FIELD_MISSING_FORMAT, label, field.DisplayName, field.ElementName));
                    result.HasAipMissingFields = true;
                }
            }
        }

        // Đọc một tệp XML trong ZIP; hỏng định dạng thì ghi lỗi và trả null
        private static XDocument? LoadXml(Dictionary<string, ZipArchiveEntry> entries, string path, ArchivePackageReadResult result)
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

        // Thêm câu lỗi / cảnh báo nếu chưa có, để một lỗi lặp ở nhiều tệp chỉ hiện một lần
        private static void AddOnce(List<string> messages, string message)
        {
            if (!messages.Contains(message))
            {
                messages.Add(message);
            }
        }
    }
}
