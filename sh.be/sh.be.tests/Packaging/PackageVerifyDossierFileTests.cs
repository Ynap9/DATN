using sh.be.domain.Base.Models;
using sh.be.domain.Module.Packaging.Entities;
using sh.be.domain.Module.Packaging.Services;
using sh.be.shared.Constants.Packaging;

namespace sh.be.tests.Packaging
{
    public class PackageVerifyDossierFileTests
    {
        private const string PACKAGE_SHEET = "Hồ sơ";
        private const string DOCUMENT_SHEET = "Văn bản";
        private static readonly DateTime Now = new(2026, 12, 22);

        private static PackageSchemaField Field(string elementName, string displayName, int requirement) =>
            PackageSchemaField.Create(0, elementName, displayName, PackageSchemaFieldConst.DATA_TYPE_TEXT, 100, requirement, null, null, null, false, null, 1, "tester", Now);

        // Id do DB cấp nên test gán qua reflection: BuildVerifyPlan gom kết quả kiểm theo Id tài liệu
        private static PackageDocument Document(int id, string fileRole, string relativePath, string extension)
        {
            var document = PackageDocument.Create(0, fileRole, relativePath, Path.GetFileName(relativePath), extension, "application/octet-stream",
                relativePath, 1024, "sha", true, "2b", 1, "tester", Now);
            typeof(PackageDocument).GetProperty(nameof(PackageDocument.Id))!.SetValue(document, id);
            return document;
        }

        [Fact]
        public void BuildVerifyPlan_DossierWithoutAnyFile_IsError_PartialMissingStaysWarning()
        {
            var config = new PackageVerifyConfig(
            [
                new(PackageSchemaConst.METADATA_PACKAGE, PACKAGE_SHEET, "ead.xsd", "EAD", [Field(PackageSessionConst.FILE_CODE, "Mã hồ sơ", PackageSchemaFieldConst.REQUIRED)]),
                new(PackageSchemaConst.METADATA_TEXT, DOCUMENT_SHEET, "ead_doc.xsd", "EAD_DOC_", [Field("docId", "Mã định danh tài liệu", PackageSchemaFieldConst.OPTIONAL)]),
            ], []);
            var excel = Document(1, PackageSessionConst.FILE_ROLE_EXCEL, "Goi/metadata.xlsx", ".xlsx");
            var pdf = Document(2, PackageSessionConst.FILE_ROLE_DATA, "Goi/HS01.1.pdf", PackageSessionConst.PDF_EXTENSION);
            var sheets = new Dictionary<string, SheetTable>
            {
                [PACKAGE_SHEET] = new(["Mã hồ sơ"], [new(2, ["HS01"]), new(3, ["HS02"])]),
                [DOCUMENT_SHEET] = new(["Mã định danh tài liệu"], [new(2, ["HS01.1"]), new(3, ["HS01.2"]), new(4, ["HS02.1"])]),
            };
            var session = PackageSession.Create(PackageConst.SIP_HOSO, [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT], "tester", Now);

            var plan = PackageSessionDomainService.BuildVerifyPlan(session, config, [excel, pdf], [new(excel, sheets)], "tester", Now);

            var withFile = plan.Dossiers.Single(d => d.Dossier.PackageCode == "HS01");
            Assert.Empty(withFile.Errors);
            Assert.Contains(withFile.Warnings, w => w.Contains("HS01.2") && w.Contains("chưa có file"));
            var withoutFile = plan.Dossiers.Single(d => d.Dossier.PackageCode == "HS02");
            Assert.Contains(withoutFile.Errors, e => e.Contains("HS02") && e.Contains("chưa có file tài liệu nào"));
        }
    }
}
