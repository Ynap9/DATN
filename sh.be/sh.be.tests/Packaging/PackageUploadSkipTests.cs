using sh.be.domain.Module.Packaging.Services;
using sh.be.shared.Constants.Packaging;

namespace sh.be.tests.Packaging
{
    public class PackageUploadSkipTests
    {
        private static readonly List<int> MetadataTypes = [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT];

        private static PackageUploadCheck Check(string relativePath) =>
            PackageSessionDomainService.CheckUploadFile(PackageConst.SIP_HOSO, MetadataTypes, relativePath, 1024);

        [Fact]
        public void SkipUploadedPaths_SkipsPathAlreadyInSession()
        {
            var result = PackageSessionDomainService.SkipUploadedPaths([Check("Ho so/a.pdf"), Check("Ho so/b.pdf")], ["Ho so/a.pdf"]);

            Assert.False(result[0].IsAccepted);
            Assert.True(result[0].IsSkipped);
            Assert.Equal(PackageSessionConst.ALREADY_UPLOADED_REASON, result[0].Reason);
            Assert.True(result[1].IsAccepted);
        }

        [Fact]
        public void SkipUploadedPaths_KeepsFirstOfRepeatedPathInSameBatch()
        {
            var result = PackageSessionDomainService.SkipUploadedPaths([Check("Ho so/metadata.xlsx"), Check("Ho so/metadata.xlsx")], []);

            Assert.True(result[0].IsAccepted);
            Assert.Equal(PackageSessionConst.FILE_ROLE_EXCEL, result[0].FileRole);
            Assert.True(result[1].IsSkipped);
            Assert.Equal(PackageSessionConst.ALREADY_UPLOADED_REASON, result[1].Reason);
        }

        [Fact]
        public void SkipUploadedPaths_ComparesPathIgnoringCase()
        {
            var result = PackageSessionDomainService.SkipUploadedPaths([Check("HO SO/A.PDF")], ["Ho so/a.pdf"]);

            Assert.True(result[0].IsSkipped);
        }

        [Fact]
        public void SkipUploadedPaths_LeavesRejectedAndSkippedFilesUnchanged()
        {
            var legacyExcel = Check("Ho so/cu.xls");
            var otherExtension = Check("Ho so/video.mp4");

            var result = PackageSessionDomainService.SkipUploadedPaths([legacyExcel, otherExtension], ["Ho so/cu.xls", "Ho so/video.mp4"]);

            Assert.Equal(legacyExcel, result[0]);
            Assert.Equal(otherExtension, result[1]);
        }
    }
}
