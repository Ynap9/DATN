using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;

namespace kho.be.tests.Archive
{
    public class ArchivePackageReadTests
    {
        private const string FONDS = "P_H49_24";
        private const string FILE_CODE = "H49.24.2020.10";
        private const string DOC_ID = FILE_CODE + ".1";
        private const string REP = "representations/rep1/";
        private const string EAD = "metadata/descriptive/EAD.xml";
        private const string EAD_DOC = REP + "metadata/descriptive/EAD_DOC_" + DOC_ID + ".xml";
        private const string PDF = REP + "data/" + DOC_ID + ".pdf";

        [Fact]
        public void ValidPackageIsRead()
        {
            var result = Read(CreatePackage());

            Assert.Empty(result.Errors);
            Assert.Empty(result.Warnings);
            Assert.Equal(PackageConst.SIP_HOSO, result.PackageType);
            Assert.Equal(FONDS, result.FondsCode);
            Assert.Equal(FILE_CODE, result.FileCode);
            Assert.Equal("urn:test:1", result.Objid);
            Assert.Equal(result.CheckedFileCount, result.VerifiedFileCount);
            var document = Assert.Single(result.Documents);
            Assert.Equal(DOC_ID, document.DocId);
            Assert.Equal(1, document.OrderNo);
            Assert.Equal(Sha256("%PDF noi dung"), document.Sha256);
        }

        [Fact]
        public void ChangedPdfFailsChecksum()
        {
            var package = CreatePackage();
            package[PDF] = "%PDF da bi sua";

            Assert.Contains(String.Format(AccessionConst.CHECKSUM_MISMATCH_FORMAT, $"data/{DOC_ID}.pdf"), Read(package, updateChecksums: false).Errors);
        }

        [Fact]
        public void MissingPdfIsRejected()
        {
            var package = CreatePackage();
            package.Remove(PDF);

            var errors = Read(package, updateChecksums: false).Errors;

            Assert.Contains(String.Format(AccessionConst.FILE_MISSING_FORMAT, $"data/{DOC_ID}.pdf"), errors);
            Assert.Contains(String.Format(AccessionConst.PDF_MISSING_FORMAT, DOC_ID), errors);
        }

        [Fact]
        public void PackageOfAnotherFondsIsRejected()
        {
            Assert.Contains(String.Format(AccessionConst.FONDS_CODE_MISMATCH_FORMAT, FONDS, "P_KHAC"), Read(CreatePackage(), CreateContext() with { FondsCode = "P_KHAC" }).Errors);
        }

        [Fact]
        public void AipIsNotAcceptedAsSubmission()
        {
            var package = CreatePackage();
            package["METS.xml"] = package["METS.xml"].Replace("OAISPACKAGETYPE=\"SIP\"", "OAISPACKAGETYPE=\"AIP\"");

            Assert.Equal(String.Format(AccessionConst.OAIS_PACKAGE_TYPE_NOT_ALLOWED_FORMAT, "AIP"), Assert.Single(Read(package).Errors));
        }

        [Fact]
        public void SecretDocumentIsRejected()
        {
            var package = CreatePackage();
            package[EAD_DOC] = package[EAD_DOC].Replace("<mode>01</mode>", $"<mode>{ArchiveConst.MODE_SECRET}</mode>");

            Assert.Contains(AccessionConst.SECRET_MODE_BLOCKED, Read(package).Errors);
        }

        [Fact]
        public void NonPermanentMaintenanceIsRejected()
        {
            var package = CreatePackage();
            package[EAD] = package[EAD].Replace("<maintenance>01</maintenance>", "<maintenance>50</maintenance>");

            Assert.Contains(String.Format(AccessionConst.MAINTENANCE_NOT_PERMANENT_FORMAT, AccessionConst.DOSSIER_LABEL, "50"), Read(package).Errors);
        }

        [Fact]
        public void DeclaredDocumentCountMustMatch()
        {
            var package = CreatePackage();
            package[EAD] = package[EAD].Replace("<totalDoc>1</totalDoc>", "<totalDoc>3</totalDoc>");

            Assert.Contains(String.Format(AccessionConst.TOTAL_DOC_MISMATCH_FORMAT, 1, 3), Read(package).Errors);
        }

        [Fact]
        public void UnknownElementIsRejected()
        {
            var package = CreatePackage();
            package[EAD] = package[EAD].Replace("</simpledc>", "<theLa>1</theLa></simpledc>");

            Assert.Contains(String.Format(AccessionConst.UNKNOWN_ELEMENT_FORMAT, AccessionConst.DOSSIER_LABEL, "theLa"), Read(package).Errors);
        }

        [Fact]
        public void AttachmentWithoutDescriptionIsReportedByName()
        {
            var package = CreatePackage();
            package[REP + "data/phu-luc.xlsx"] = "bang";

            Assert.Contains(String.Format(AccessionConst.ATTACHMENT_UNSUPPORTED_FORMAT, "phu-luc.xlsx"), Read(package).Errors);
        }

        // Nạp gói của kho cho vào kèm cảnh báo để viên chức điền sau; thu nộp thì chấm lỗi để cơ quan bổ sung
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MissingAipFieldWarnsOnImportAndFailsOnSubmission(bool rejectAipMissing)
        {
            var package = CreatePackage();
            package[EAD] = package[EAD].Replace("<confidenceLevel>02</confidenceLevel>", "<confidenceLevel/>");

            var result = Read(package, CreateContext() with { RejectAipMissing = rejectAipMissing });

            Assert.Equal(!rejectAipMissing, result.IsValid);
            Assert.Equal(!rejectAipMissing, result.HasAipMissingFields);
            Assert.Contains("confidenceLevel", Assert.Single(rejectAipMissing ? result.Errors : result.Warnings));
        }

        [Theory]
        [InlineData(FILE_CODE, null, 0)]
        [InlineData("NL.BHD.2026.01.01", "NL.BHD.2026.01.01", 0)]
        [InlineData("NL.BHD.2026.01.02", "NL.BHD.2026.01.01", 1)]
        public void AltRecordIdMayBeFileCodeOrRegistrationCode(string altRecordId, string? registrationCode, int warningCount)
        {
            var package = CreatePackage();
            package["METS.xml"] = package["METS.xml"].Replace($"<altRecordID>{FILE_CODE}</altRecordID>", $"<altRecordID>{altRecordId}</altRecordID>");

            var result = Read(package, CreateContext() with { RegistrationCode = registrationCode });

            Assert.Empty(result.Errors);
            Assert.Equal(warningCount, result.Warnings.Count);
        }

        [Fact]
        public void BrokenMetsIsReportedInsteadOfThrown()
        {
            var package = CreatePackage();
            package["METS.xml"] = "<mets";

            Assert.False(Read(package, updateChecksums: false).IsValid);
        }

        [Fact]
        public void RootsSkipRepresentationMetsAndNestedMets()
        {
            using var zip = CreateZip(new() { ["A/METS.xml"] = "", ["A/representations/rep1/METS.xml"] = "", ["A/con/METS.xml"] = "", ["B/METS.xml"] = "" });
            var service = CreateService();

            Assert.Equal(["A/METS.xml", "B/METS.xml"], service.FindPackageRoots(service.IndexZipEntries(zip)));
        }

        private static ArchivePackageReadResult Read(Dictionary<string, string> package, ArchivePackageReadContext? context = null, bool updateChecksums = true)
        {
            if (updateChecksums)
            {
                package[REP + "METS.xml"] = RepresentationMets(package);
                package["METS.xml"] = package["METS.xml"].Replace(Sha256(CreateEad()), Sha256(package[EAD]));
            }
            using var zip = CreateZip(package);
            var service = CreateService();
            return service.ReadPackageAt(service.IndexZipEntries(zip), "METS.xml", context ?? CreateContext());
        }

        private static ArchiveImportService CreateService()
        {
            var packageConfigService = new PackageConfigService(null!, null!, NullLogger<PackageConfigService>.Instance, null!, TimeProvider.System, null!);
            return new ArchiveImportService(null!, null!, NullLogger<ArchiveImportService>.Instance, null!, TimeProvider.System, null!, null!, packageConfigService,
                null!, null!, null!, null!, null!);
        }

        private static ArchivePackageReadContext CreateContext()
        {
            var packageFields = Fields("fileCode", "maintenance", "mode", "totalDoc", "confidenceLevel");
            var textFields = Fields("docId", "maintenance", "mode", "typeName");
            var aipPackageFields = Fields("confidenceLevel");
            aipPackageFields[0].Requirement = PackageSchemaFieldConst.REQUIRED;
            return new ArchivePackageReadContext(FONDS, packageFields, textFields, aipPackageFields, [], new(), []);
        }

        private static List<PackageSchemaField> Fields(params string[] elementNames)
        {
            return elementNames.Select(e => new PackageSchemaField { ElementName = e, DisplayName = e }).ToList();
        }

        private static string CreateEad()
        {
            return $"<simpledc><fileCode>{FILE_CODE}</fileCode><maintenance>01</maintenance><mode>01</mode><totalDoc>1</totalDoc><confidenceLevel>02</confidenceLevel></simpledc>";
        }

        private static Dictionary<string, string> CreatePackage()
        {
            var package = new Dictionary<string, string>
            {
                [EAD] = CreateEad(),
                [EAD_DOC] = $"<simpledc><docId>{DOC_ID}</docId><maintenance>01</maintenance><mode>01</mode><typeName>02</typeName></simpledc>",
                [PDF] = "%PDF noi dung",
            };
            package[REP + "METS.xml"] = RepresentationMets(package);
            package["METS.xml"] = $"""
                <mets xmlns="{PackageBuildConst.METS_NAMESPACE}" xmlns:xlink="{PackageBuildConst.XLINK_NAMESPACE}" xmlns:csip="{ArchiveConst.CSIP_NAMESPACE}" OBJID="urn:test:1">
                <metsHdr csip:OAISPACKAGETYPE="SIP"><agent><note csip:NOTETYPE="{PackageBuildConst.IDENTIFICATION_CODE}">{FONDS}</note></agent><altRecordID>{FILE_CODE}</altRecordID></metsHdr>
                <dmdSec><mdRef xlink:href="{EAD}" CHECKSUM="{Sha256(package[EAD])}"/></dmdSec>
                <structMap><div><mptr xlink:href="{REP}METS.xml"/></div></structMap></mets>
                """;
            return package;
        }

        private static string RepresentationMets(Dictionary<string, string> package)
        {
            return $"""
                <mets xmlns="{PackageBuildConst.METS_NAMESPACE}" xmlns:xlink="{PackageBuildConst.XLINK_NAMESPACE}">
                <dmdSec><mdRef xlink:href="{EAD_DOC[REP.Length..]}" CHECKSUM="{Sha256(package[EAD_DOC])}"/></dmdSec>
                <fileSec><fileGrp USE="data"><file CHECKSUM="{Sha256(package[PDF])}"><FLocat xlink:href="{PDF[REP.Length..]}"/></file></fileGrp></fileSec></mets>
                """;
        }

        private static ZipArchive CreateZip(Dictionary<string, string> package)
        {
            var stream = new MemoryStream();
            using (var writer = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var (path, content) in package)
                {
                    using var entry = writer.CreateEntry(path).Open();
                    entry.Write(Encoding.UTF8.GetBytes(content));
                }
            }
            return new ZipArchive(stream, ZipArchiveMode.Read);
        }

        private static string Sha256(string content)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
        }
    }
}
