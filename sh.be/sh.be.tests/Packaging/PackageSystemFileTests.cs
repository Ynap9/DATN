using sh.be.domain.Module.Packaging.Services;
using sh.be.shared.Constants.Packaging;

namespace sh.be.tests.Packaging
{
    public class PackageSystemFileTests
    {
        private static readonly List<int> MetadataTypes = [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT];

        private static PackageUploadCheck Check(string relativePath) =>
            PackageSessionDomainService.CheckUploadFile(PackageConst.SIP_HOSO, MetadataTypes, relativePath, 1024);

        [Theory]
        [InlineData("Ho so/Thumbs.db")]
        [InlineData("Ho so/thumbs.db")]
        [InlineData("Ho so/con/.DS_Store")]
        [InlineData("Ho so/desktop.ini")]
        [InlineData("Ho so/~$mau_so_1.xlsx")]
        [InlineData("Ho so/~$van_ban.pdf")]
        public void CheckUploadFile_SkipsSystemAndOfficeLockFiles(string relativePath)
        {
            var result = Check(relativePath);

            Assert.False(result.IsAccepted);
            Assert.True(result.IsSkipped);
            Assert.Equal(PackageSessionConst.SYSTEM_FILE_REASON, result.Reason);
        }

        [Fact]
        public void CheckUploadFile_KeepsRealExcelAndDocument()
        {
            Assert.Equal(PackageSessionConst.FILE_ROLE_EXCEL, Check("Ho so/mau_so_1.xlsx").FileRole);
            Assert.Equal(PackageSessionConst.FILE_ROLE_DATA, Check("Ho so/a~$b.pdf").FileRole);
        }
    }
}
