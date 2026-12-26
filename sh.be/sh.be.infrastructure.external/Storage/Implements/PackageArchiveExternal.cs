using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Dtos.Storage;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.infrastructure.external.Storage.Base;
using sh.be.shared.Constants.Http;
using sh.be.shared.Constants.Packaging;
using sh.be.shared.Constants.Storage;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace sh.be.infrastructure.external.Storage.Implements
{
    public class PackageArchiveExternal : IPackageArchiveExternal
    {
        private static readonly UTF8Encoding Utf8WithoutBom = new(false);
        private static readonly Lazy<Dictionary<string, byte[]>> CopiedSchemas = new(() => PackageBuildConst.AIP_COPIED_SCHEMA_FILE_NAMES.ToDictionary(fileName => fileName, ReadResource));

        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly PackagingSettings _packagingSettings;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<PackageArchiveExternal> _logger;

        public PackageArchiveExternal(IFileStorageExternal fileStorageExternal, IOptions<PackagingSettings> packagingSettings, TimeProvider timeProvider,
            ILogger<PackageArchiveExternal> logger)
        {
            _fileStorageExternal = fileStorageExternal;
            _packagingSettings = packagingSettings.Value;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        // Dựng cây thư mục gói theo TT05 ở thư mục tạm, tự kiểm mã băm từng tệp rồi nén ZIP và tải lên kho tệp; trả dung lượng ZIP
        public async Task<long> BuildAsync(PackageArchiveDto dto, string objectKey, Func<Task>? onStepDone = null)
        {
            _logger.LogInformation($"{nameof(BuildAsync)}, objid={dto.Objid}, objectKey={objectKey}");
            var workFolder = Path.Combine(Path.GetTempPath(), $"sh-package-{Guid.NewGuid():N}");
            var packageFolder = Path.Combine(workFolder, dto.Objid.Replace(':', '_'));
            var zipPath = $"{workFolder}{PackageBuildConst.ZIP_EXTENSION}";
            try
            {
                var isAip = PackageBuildConst.AIP_PACKAGE_TYPES.Contains(dto.PackageType);
                var isPreservation = PackageBuildConst.PRESERVATION_PACKAGE_TYPES.Contains(dto.PackageType);
                // Thư mục đại diện của AIP đặt theo mã riêng của gói đại diện; SIP, DIP dùng tên cố định
                var representationUuid = Guid.NewGuid().ToString().ToUpperInvariant();
                var representationName = isAip ? $"uuid-{representationUuid}" : PackageBuildConst.REPRESENTATION_NAME;
                var representationFolder = $"{PackageBuildConst.REPRESENTATIONS_FOLDER}/{representationName}";
                var representationPremisHref = $"{PackageBuildConst.PRESERVATION_FOLDER}/{String.Format(PackageBuildConst.REPRESENTATION_PREMIS_FILE_NAME_FORMAT, representationName)}";
                var copiedSchemaFileNames = isAip ? PackageBuildConst.AIP_COPIED_SCHEMA_FILE_NAMES : PackageBuildConst.COPIED_SCHEMA_FILE_NAMES;
                var createdDate = FormatNow();
                var checksums = new Dictionary<string, PackageFileChecksum>();

                // Ghi theo thứ tự data → EAD_* → EAD.xml → schemas → hai PREMIS → METS đại diện → METS gốc: METS chứa checksum của file ghi trước nó
                foreach (var file in dto.Files)
                {
                    await DownloadFileAsync(packageFolder, $"{representationFolder}/{PackageBuildConst.DATA_FOLDER}/{file.DocKey}{file.Extension}", file, checksums);
                    if (onStepDone != null)
                    {
                        await onStepDone();
                    }
                }
                if (dto.DocumentationFile != null)
                {
                    await DownloadFileAsync(packageFolder, $"{PackageBuildConst.DOCUMENTATION_FOLDER}/{dto.DocumentationFile.DocKey}{dto.DocumentationFile.Extension}", dto.DocumentationFile, checksums);
                    if (onStepDone != null)
                    {
                        await onStepDone();
                    }
                }
                foreach (var file in dto.Files)
                {
                    WriteFile(packageFolder, $"{representationFolder}/{PackageBuildConst.DESCRIPTIVE_FOLDER}/{file.MetadataFilePrefix}{file.DocKey}.xml", BuildEad(file.Metadata), checksums);
                }
                WriteFile(packageFolder, $"{PackageBuildConst.DESCRIPTIVE_FOLDER}/{dto.MetadataFilePrefix}.xml", BuildEad(dto.Metadata), checksums);
                foreach (var fileName in copiedSchemaFileNames)
                {
                    WriteFile(packageFolder, $"{PackageBuildConst.SCHEMAS_FOLDER}/{fileName}", CopiedSchemas.Value[fileName], checksums);
                }
                foreach (var schema in dto.Schemas)
                {
                    WriteFile(packageFolder, $"{PackageBuildConst.SCHEMAS_FOLDER}/{schema.XsdFileName}", BuildXsd(schema.ElementNames), checksums);
                }

                var fileIds = dto.Files.ToDictionary(file => file, _ => NewId("ID-"));
                if (isPreservation)
                {
                    // PREMIS gốc và PREMIS đại diện cùng nội dung; khai thêm namespace mặc định để thẻ không tiền tố vẫn thuộc namespace PREMIS
                    var premis = new PackageXmlBuilder(PackageBuildConst.PREMIS_DECLARATION);
                    premis.Open("premis",
                        ("xmlns", PackageBuildConst.PREMIS_NAMESPACE),
                        ("xmlns:premis", PackageBuildConst.PREMIS_NAMESPACE),
                        ("xmlns:xlink", PackageBuildConst.XLINK_NAMESPACE),
                        ("xmlns:xsi", PackageBuildConst.XSI_NAMESPACE),
                        ("xsi:schemaLocation", PackageBuildConst.PREMIS_SCHEMA_LOCATION),
                        ("version", "3.0"));

                    var representationId = Guid.NewGuid().ToString();
                    premis.Open("object", ("xsi:type", PackageBuildConst.PREMIS_CATEGORY_REPRESENTATION), ("xmlID", NewId()));
                    premis.Open("objectIdentifier");
                    premis.Element("objectIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("objectIdentifierValue", representationId);
                    premis.Close("objectIdentifier");
                    premis.Element("objectCategory", PackageBuildConst.PREMIS_CATEGORY_REPRESENTATION);
                    premis.Close("object");
                    foreach (var file in dto.Files)
                    {
                        var checksum = checksums[$"{representationFolder}/{PackageBuildConst.DATA_FOLDER}/{file.DocKey}{file.Extension}"];
                        premis.Open("object", ("xsi:type", PackageBuildConst.PREMIS_CATEGORY_FILE), ("xmlID", NewId()));
                        premis.Open("objectIdentifier");
                        premis.Element("objectIdentifierType", PackageBuildConst.PREMIS_OBJECT_IDENTIFIER_TYPES[file.MetadataType]);
                        premis.Element("objectIdentifierValue", fileIds[file]);
                        premis.Close("objectIdentifier");
                        premis.Element("objectCategory", PackageBuildConst.PREMIS_CATEGORY_FILE);
                        premis.Open("objectCharacteristics");
                        premis.Element("compositionLevel", "0");
                        premis.Open("fixity");
                        premis.Element("messageDigestAlgorithm", PackageBuildConst.CHECKSUM_TYPE);
                        premis.Element("messageDigest", checksum.Sha256.ToLowerInvariant());
                        premis.Close("fixity");
                        premis.Element("size", checksum.Size.ToString(CultureInfo.InvariantCulture));
                        premis.Open("format");
                        premis.Open("formatDesignation");
                        premis.Element("formatName", file.MimeType);
                        premis.Close("formatDesignation");
                        premis.Close("format");
                        premis.Close("objectCharacteristics");
                        premis.Close("object");
                    }

                    var softwareId = $"{_packagingSettings.SoftwareName} {_packagingSettings.SoftwareVersion}";
                    var eventId = Guid.NewGuid().ToString();
                    premis.Open("event");
                    premis.Open("eventIdentifier");
                    premis.Element("eventIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("eventIdentifierValue", eventId);
                    premis.Close("eventIdentifier");
                    premis.Element("eventType", PackageBuildConst.PREMIS_EVENT_TYPES[dto.PackageType]);
                    premis.Element("eventDateTime", FormatNow());
                    premis.Open("eventOutcomeInformation");
                    premis.Element("eventOutcome", PackageBuildConst.PREMIS_OUTCOME_SUCCESS);
                    premis.Close("eventOutcomeInformation");
                    premis.Open("linkingAgentIdentifier");
                    premis.Element("linkingAgentIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_LOCAL);
                    premis.Element("linkingAgentIdentifierValue", softwareId);
                    premis.Element("linkingAgentRole", PackageBuildConst.PREMIS_ROLE_EXECUTING_PROGRAM);
                    premis.Close("linkingAgentIdentifier");
                    premis.Open("linkingAgentIdentifier");
                    premis.Element("linkingAgentIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("linkingAgentIdentifierValue", dto.BuiltByUserId);
                    premis.Element("linkingAgentRole", PackageBuildConst.PREMIS_ROLE_IMPLEMENTER);
                    premis.Close("linkingAgentIdentifier");
                    premis.Open("linkingObjectIdentifier");
                    premis.Element("linkingObjectIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("linkingObjectIdentifierValue", representationId);
                    premis.Close("linkingObjectIdentifier");
                    premis.Close("event");

                    premis.Open("agent");
                    premis.Open("agentIdentifier");
                    premis.Element("agentIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_LOCAL);
                    premis.Element("agentIdentifierValue", softwareId);
                    premis.Close("agentIdentifier");
                    premis.Element("agentName", _packagingSettings.SoftwareName);
                    premis.Element("agentType", PackageBuildConst.PREMIS_AGENT_SOFTWARE);
                    premis.Open("linkingEventIdentifier");
                    premis.Element("linkingEventIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("linkingEventIdentifierValue", eventId);
                    premis.Close("linkingEventIdentifier");
                    premis.Close("agent");
                    premis.Open("agent");
                    premis.Open("agentIdentifier");
                    premis.Element("agentIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("agentIdentifierValue", dto.BuiltByUserId);
                    premis.Close("agentIdentifier");
                    premis.Element("agentName", dto.BuiltBy);
                    premis.Element("agentType", PackageBuildConst.PREMIS_AGENT_PERSON);
                    premis.Open("linkingEventIdentifier");
                    premis.Element("linkingEventIdentifierType", PackageBuildConst.PREMIS_IDENTIFIER_UUID);
                    premis.Element("linkingEventIdentifierValue", eventId);
                    premis.Close("linkingEventIdentifier");
                    premis.Close("agent");
                    premis.Close("premis");
                    WriteFile(packageFolder, $"{representationFolder}/{representationPremisHref}", premis.ToBytes(), checksums);
                    WriteFile(packageFolder, $"{PackageBuildConst.PRESERVATION_FOLDER}/{PackageBuildConst.PREMIS_FILE_NAME}", premis.ToBytes(), checksums);
                }

                var representationMets = new PackageXmlBuilder(PackageBuildConst.METS_DECLARATION);
                // METS gốc của AIP không ghi mã phông ở phần mềm: mã phông đã nằm trong OBJID và ở tổ chức tạo gói đại diện
                var softwareAgent = new PackageMetsAgent("CREATOR", "OTHER", "SOFTWARE", _packagingSettings.SoftwareName, isAip ? null : dto.FondsCode, _packagingSettings.SoftwareVersion);
                List<PackageMetsAgent> representationAgents = dto.PackageType switch
                {
                    PackageConst.AIP_HOSO or PackageConst.AIP_TAILIEU => [softwareAgent, new PackageMetsAgent("CREATOR", "ORGANIZATION", String.Empty, dto.FondsCode, dto.FondsCode, null)],
                    PackageConst.DIP => [new PackageMetsAgent("DISSEMINATOR", "INDIVIDUAL", String.Empty, dto.BuiltBy, dto.PackageCode, null)],
                    _ => [new PackageMetsAgent("CREATOR", "INDIVIDUAL", String.Empty, dto.BuiltBy, dto.FondsCode, null)],
                };
                if (isPreservation && dto.ArchiveCode != null)
                {
                    representationAgents.Add(new PackageMetsAgent("ARCHIVIST", "ORGANIZATION", String.Empty, dto.ArchiveName!, dto.ArchiveCode, null));
                }
                OpenMets(representationMets, dto.PackageType, representationName, String.Empty, isAip ? PackageBuildConst.METS_PROFILES[dto.PackageType] : PackageBuildConst.CSIP_PROFILE, "../../schemas/", createdDate,
                    representationAgents, null);
                var dmdSecIds = new Dictionary<PackageArchiveFileDto, string>();
                foreach (var file in dto.Files)
                {
                    var href = $"{PackageBuildConst.DESCRIPTIVE_FOLDER}/{file.MetadataFilePrefix}{file.DocKey}.xml";
                    dmdSecIds[file] = AppendDmdSec(representationMets, href, checksums[$"{representationFolder}/{href}"]);
                }
                var representationAmdSecId = NewId();
                var representationDigiprovMdId = NewId();
                var representationPremisMdRefId = NewId();
                AppendAmdSec(representationMets, representationAmdSecId, representationDigiprovMdId, representationPremisMdRefId, dto.PackageType, representationPremisHref,
                    isPreservation ? checksums[$"{representationFolder}/{representationPremisHref}"] : null);
                var dataGroupId = NewId();
                representationMets.Open("fileSec", ("ID", NewId()));
                representationMets.Open("fileGrp", ("ID", dataGroupId), ("USE", "Data"));
                foreach (var file in dto.Files)
                {
                    var href = $"{PackageBuildConst.DATA_FOLDER}/{file.DocKey}{file.Extension}";
                    AppendFile(representationMets, fileIds[file], file.MimeType, href, checksums[$"{representationFolder}/{href}"]);
                }
                representationMets.Close("fileGrp");
                representationMets.Close("fileSec");
                representationMets.Open("structMap", ("ID", NewId()), ("TYPE", "PHYSICAL"), ("LABEL", "CSIP"));
                representationMets.Open("div", ("ID", NewId()), ("TYPE", PackageBuildConst.REPRESENTATION_DIV_TYPES[dto.PackageType]), ("LABEL", representationName));
                if (isPreservation)
                {
                    representationMets.Open("div", ("ID", NewId()), ("ADMID", isAip ? representationAmdSecId : null), ("LABEL", "Metadata"));
                    representationMets.Empty("fptr", ("FILEID", representationPremisMdRefId));
                    representationMets.Close("div");
                }
                representationMets.Open("div", ("ID", NewId()), ("ADMID", isAip ? representationDigiprovMdId : null), ("LABEL", "MetadataLink"));
                foreach (var file in dto.Files)
                {
                    representationMets.Open("div", ("ID", NewId()), ("ADMID", isPreservation ? representationAmdSecId : null), ("DMDID", dmdSecIds[file]), ("LABEL", "MetadataLink/File"));
                    representationMets.Empty("fptr", ("FILEID", fileIds[file]));
                    representationMets.Close("div");
                }
                representationMets.Close("div");
                representationMets.Open("div", ("ID", NewId()), ("LABEL", "Data"));
                representationMets.Empty("fptr", ("FILEID", dataGroupId));
                representationMets.Close("div");
                representationMets.Close("div");
                representationMets.Close("structMap");
                representationMets.Close("mets");
                WriteFile(packageFolder, $"{representationFolder}/{PackageBuildConst.METS_FILE_NAME}", representationMets.ToBytes(), checksums);

                var mets = new PackageXmlBuilder(PackageBuildConst.METS_DECLARATION);
                // altRecordID chỉ có ở SIP: mã đăng ký yêu cầu nộp, chưa có đăng ký thì ghi mã hồ sơ
                OpenMets(mets, dto.PackageType, dto.Objid, dto.Metadata.FirstOrDefault(e => e.ElementName == PackageBuildConst.TITLE)?.Value ?? String.Empty,
                    PackageBuildConst.METS_PROFILES[dto.PackageType], $"{PackageBuildConst.SCHEMAS_FOLDER}/", createdDate, [softwareAgent],
                    isPreservation ? null : dto.RegistrationCode ?? dto.PackageCode);
                var eadHref = $"{PackageBuildConst.DESCRIPTIVE_FOLDER}/{dto.MetadataFilePrefix}.xml";
                var dmdSecId = AppendDmdSec(mets, eadHref, checksums[eadHref]);
                var amdSecId = NewId();
                var premisHref = $"{PackageBuildConst.PRESERVATION_FOLDER}/{PackageBuildConst.PREMIS_FILE_NAME}";
                AppendAmdSec(mets, amdSecId, NewId(), NewId(), dto.PackageType, premisHref, isPreservation ? checksums[premisHref] : null);
                var schemasGroupId = NewId();
                var documentationGroupId = NewId();
                var representationGroupId = NewId();
                mets.Open("fileSec", ("ID", NewId()));
                mets.Open("fileGrp", ("ID", schemasGroupId), ("USE", "Schemas"));
                foreach (var fileName in copiedSchemaFileNames.Concat(dto.Schemas.Select(s => s.XsdFileName)))
                {
                    var href = $"{PackageBuildConst.SCHEMAS_FOLDER}/{fileName}";
                    AppendFile(mets, NewId("ID-"), HttpConst.CONTENT_TYPE_OCTET_STREAM, href, checksums[href]);
                }
                mets.Close("fileGrp");
                if (dto.DocumentationFile != null)
                {
                    var href = $"{PackageBuildConst.DOCUMENTATION_FOLDER}/{dto.DocumentationFile.DocKey}{dto.DocumentationFile.Extension}";
                    mets.Open("fileGrp", ("ID", documentationGroupId), ("USE", "Documentation"));
                    AppendFile(mets, NewId("ID-"), dto.DocumentationFile.MimeType, href, checksums[href]);
                    mets.Close("fileGrp");
                }
                mets.Open("fileGrp", ("ID", representationGroupId),
                    ("USE", String.Format(PackageBuildConst.REPRESENTATION_LABEL_FORMAT, isAip ? $"urn:{dto.FondsCode}:uuid:{representationUuid}" : representationName)));
                AppendFile(mets, NewId("ID-"), HttpConst.CONTENT_TYPE_XML, $"{representationFolder}/{PackageBuildConst.METS_FILE_NAME}", checksums[$"{representationFolder}/{PackageBuildConst.METS_FILE_NAME}"]);
                mets.Close("fileGrp");
                mets.Close("fileSec");
                mets.Open("structMap", ("ID", NewId()), ("TYPE", "PHYSICAL"), ("LABEL", "CSIP"));
                mets.Open("div", ("ID", NewId()), ("LABEL", dto.Objid));
                mets.Empty("div", ("ID", NewId()), ("ADMID", isPreservation ? amdSecId : null), ("DMDID", dmdSecId), ("LABEL", "Metadata"));
                mets.Open("div", ("ID", NewId()), ("LABEL", "Schemas"));
                mets.Empty("fptr", ("FILEID", schemasGroupId));
                mets.Close("div");
                mets.Open("div", ("ID", NewId()), ("LABEL", String.Format(PackageBuildConst.REPRESENTATION_LABEL_FORMAT, representationName)));
                mets.Empty("mptr", ("xlink:type", "simple"), ("xlink:href", $"{representationFolder}/{PackageBuildConst.METS_FILE_NAME}"), ("xlink:title", representationGroupId), ("LOCTYPE", "URL"));
                mets.Close("div");
                if (dto.DocumentationFile != null)
                {
                    mets.Open("div", ("ID", NewId()), ("LABEL", "Documentation"));
                    mets.Empty("fptr", ("FILEID", documentationGroupId));
                    mets.Close("div");
                }
                mets.Close("div");
                mets.Close("structMap");
                mets.Close("mets");
                WriteFile(packageFolder, PackageBuildConst.METS_FILE_NAME, mets.ToBytes(), checksums);

                // Tự kiểm lại 100% checksum trên đĩa trước khi nén
                foreach (var (relativePath, checksum) in checksums)
                {
                    var actual = ComputeChecksum(Path.Combine(packageFolder, relativePath));
                    if (actual.Size != checksum.Size || actual.Sha256 != checksum.Sha256)
                    {
                        throw new UserFriendlyException(ErrorCodes.BadRequest, $"Checksum file \"{relativePath}\" lệch sau khi ghi gói");
                    }
                }

                ZipFile.CreateFromDirectory(workFolder, zipPath, CompressionLevel.Optimal, false);
                if (onStepDone != null)
                {
                    await onStepDone();
                }
                await using (var content = File.OpenRead(zipPath))
                {
                    await _fileStorageExternal.UploadPrivateAsync(content, objectKey, PackageBuildConst.ZIP_MIME_TYPE);
                }
                return new FileInfo(zipPath).Length;
            }
            finally
            {
                if (Directory.Exists(workFolder))
                {
                    Directory.Delete(workFolder, true);
                }
                File.Delete(zipPath);
            }
        }

        private async Task DownloadFileAsync(string packageFolder, string relativePath, PackageArchiveFileDto file, Dictionary<string, PackageFileChecksum> checksums)
        {
            var path = Path.Combine(packageFolder, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using (var destination = File.Create(path))
            {
                await _fileStorageExternal.DownloadToAsync(file.ObjectKey, destination);
            }
            var checksum = ComputeChecksum(path);
            if (!string.Equals(checksum.Sha256, file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"File \"{Path.GetFileName(path)}\" trên kho khác lúc kiểm (SHA-256 lệch)");
            }
            checksums[relativePath] = checksum;
        }

        private void WriteFile(string packageFolder, string relativePath, byte[] content, Dictionary<string, PackageFileChecksum> checksums)
        {
            var path = Path.Combine(packageFolder, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, content);
            checksums[relativePath] = ComputeChecksum(path);
        }

        private PackageFileChecksum ComputeChecksum(string path)
        {
            using var stream = File.OpenRead(path);
            return new PackageFileChecksum(stream.Length, Convert.ToHexString(SHA256.HashData(stream)), FormatNow());
        }

        private string FormatNow()
        {
            return _timeProvider.GetUtcNow().ToOffset(PackageBuildConst.VIETNAM_OFFSET).ToString(PackageBuildConst.XML_DATE_FORMAT, CultureInfo.InvariantCulture);
        }

        private void OpenMets(PackageXmlBuilder xml, int packageType, string objid, string label, string profile, string schemaFolder, string createdDate,
            List<PackageMetsAgent> agents, string? altRecordId)
        {
            var metsSchemaFileName = PackageBuildConst.AIP_PACKAGE_TYPES.Contains(packageType) ? PackageBuildConst.AIP_METS_SCHEMA_FILE_NAME : PackageBuildConst.METS_SCHEMA_FILE_NAME;
            xml.Open("mets",
                ("xmlns:xsi", PackageBuildConst.XSI_NAMESPACE),
                ("xmlns:sip", "https://DILCIS.eu/XML/METS/SIPExtensionMETS"),
                ("xmlns", PackageBuildConst.METS_NAMESPACE),
                ("xmlns:csip", "https://DILCIS.eu/XML/METS/CSIPExtensionMETS"),
                ("xmlns:xlink", PackageBuildConst.XLINK_NAMESPACE),
                ("OBJID", objid),
                ("LABEL", label),
                ("TYPE", PackageBuildConst.METS_TYPES[packageType]),
                ("csip:CONTENTINFORMATIONTYPE", "MIXED"),
                ("PROFILE", profile),
                ("xsi:schemaLocation", $"{PackageBuildConst.METS_NAMESPACE} {schemaFolder}{metsSchemaFileName} {PackageBuildConst.XLINK_NAMESPACE} {schemaFolder}xlink.xsd "
                    + $"https://dilcis.eu/XML/METS/CSIPExtensionMETS {schemaFolder}DILCISExtensionMETS.xsd https://dilcis.eu/XML/METS/SIPExtensionMETS {schemaFolder}DILCISExtensionSIPMETS.xsd"));
            xml.Open("metsHdr", ("CREATEDATE", createdDate), ("LASTMODDATE", createdDate), ("RECORDSTATUS", "NEW"),
                ("csip:OAISPACKAGETYPE", PackageBuildConst.OAIS_PACKAGE_TYPES[packageType]));
            foreach (var agent in agents)
            {
                xml.Open("agent", ("ROLE", agent.Role), ("TYPE", agent.Type), ("OTHERTYPE", agent.OtherType));
                xml.Element("name", agent.Name);
                if (agent.IdentificationCode != null)
                {
                    xml.Element("note", agent.IdentificationCode, ("csip:NOTETYPE", PackageBuildConst.IDENTIFICATION_CODE));
                }
                if (agent.SoftwareVersion != null)
                {
                    xml.Element("note", agent.SoftwareVersion, ("csip:NOTETYPE", "SOFTWARE VERSION"));
                }
                xml.Close("agent");
            }
            if (altRecordId != null)
            {
                xml.Element("altRecordID", altRecordId, ("TYPE", "SUBMISSIONAGREEMENT"));
            }
            xml.Close("metsHdr");
        }

        private string AppendDmdSec(PackageXmlBuilder xml, string href, PackageFileChecksum checksum)
        {
            var dmdSecId = NewId();
            xml.Open("dmdSec", ("ID", dmdSecId), ("CREATED", checksum.Created), ("STATUS", "CURRENT"));
            AppendMdRef(xml, NewId(), "DC", href, checksum);
            xml.Close("dmdSec");
            return dmdSecId;
        }

        // Khối quản trị của METS: AIP, DIP trỏ sang PREMIS; SIP không có PREMIS nên khối rỗng
        private static void AppendAmdSec(PackageXmlBuilder xml, string amdSecId, string digiprovMdId, string mdRefId, int packageType, string href, PackageFileChecksum? checksum)
        {
            if (checksum == null)
            {
                xml.Empty("amdSec", ("ID", amdSecId));
                return;
            }

            xml.Open("amdSec", ("ID", amdSecId));
            xml.Open("digiprovMD", ("ID", digiprovMdId), ("STATUS", "CURRENT"));
            AppendMdRef(xml, mdRefId, PackageBuildConst.AIP_PACKAGE_TYPES.Contains(packageType) ? "OTHER" : "PREMIS", href, checksum);
            xml.Close("digiprovMD");
            xml.Close("amdSec");
        }

        private static void AppendMdRef(PackageXmlBuilder xml, string mdRefId, string mdType, string href, PackageFileChecksum checksum)
        {
            xml.Empty("mdRef",
                ("ID", mdRefId),
                ("LOCTYPE", "URL"),
                ("MDTYPE", mdType),
                ("MDTYPEVERSION", mdType == "DC" ? "1.0.0" : null),
                ("xlink:type", "simple"),
                ("xlink:href", href),
                ("MIMETYPE", HttpConst.CONTENT_TYPE_XML),
                ("SIZE", checksum.Size.ToString(CultureInfo.InvariantCulture)),
                ("CREATED", checksum.Created),
                ("CHECKSUM", checksum.Sha256),
                ("CHECKSUMTYPE", PackageBuildConst.CHECKSUM_TYPE));
        }

        private static void AppendFile(PackageXmlBuilder xml, string fileId, string mimeType, string href, PackageFileChecksum checksum)
        {
            xml.Open("file",
                ("ID", fileId),
                ("MIMETYPE", mimeType),
                ("SIZE", checksum.Size.ToString(CultureInfo.InvariantCulture)),
                ("CREATED", checksum.Created),
                ("CHECKSUM", checksum.Sha256),
                ("CHECKSUMTYPE", PackageBuildConst.CHECKSUM_TYPE));
            xml.Empty("FLocat", ("xlink:type", "simple"), ("xlink:href", href), ("LOCTYPE", "URL"));
            xml.Close("file");
        }

        private static byte[] BuildEad(List<PackageArchiveElementDto> metadata)
        {
            var xml = new PackageXmlBuilder(PackageBuildConst.EAD_DECLARATION);
            xml.Open("simpledc");
            foreach (var element in metadata)
            {
                xml.Element(element.ElementName, element.Value);
            }
            xml.Close("simpledc");
            return xml.ToBytes();
        }

        // Khuôn byte đúng 4 file ead*.xsd của gói mẫu: xs:all, xs:string, thụt 4, LF, không xuống dòng cuối file
        private static byte[] BuildXsd(List<string> elementNames)
        {
            var content = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"\n"
                + "           elementFormDefault=\"qualified\"\n           attributeFormDefault=\"unqualified\">\n\n"
                + "    <xs:complexType name=\"elementContainer\">\n        <xs:all>\n");
            foreach (var elementName in elementNames)
            {
                content.Append($"            <xs:element type=\"xs:string\" name=\"{elementName}\"/>\n");
            }
            content.Append("        </xs:all>\n    </xs:complexType>\n\n    <xs:element name=\"simpledc\" type=\"elementContainer\"/>\n\n</xs:schema>");
            return Utf8WithoutBom.GetBytes(content.ToString());
        }

        private static string NewId(string prefix = "uuid-")
        {
            return $"{prefix}{Guid.NewGuid().ToString().ToUpperInvariant()}";
        }

        // Git trên Windows (autocrlf) có thể checkout .xsd thành CRLF: bỏ "\r" để trả đúng byte gốc LF của gói mẫu
        private static byte[] ReadResource(string fileName)
        {
            // METS.xsd của AIP và mets1_12.xsd là một tệp, chỉ khác tên
            var resourceFileName = fileName == PackageBuildConst.AIP_METS_SCHEMA_FILE_NAME ? PackageBuildConst.METS_SCHEMA_FILE_NAME : fileName;
            var resourceName = $"{StorageConst.EMBEDDED_FILES_NAMESPACE}.{resourceFileName}";
            using var stream = typeof(PackageArchiveExternal).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException(resourceName);
            using var content = new MemoryStream();
            stream.CopyTo(content);
            return content.ToArray().Where(b => b != (byte)'\r').ToArray();
        }
    }

    public record PackageFileChecksum(long Size, string Sha256, string Created);

    public record PackageMetsAgent(string Role, string Type, string OtherType, string Name, string? IdentificationCode, string? SoftwareVersion);
}
