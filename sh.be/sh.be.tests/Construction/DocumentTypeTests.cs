using sh.be.domain.Module.Construction.DocumentTypes.Entities;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class DocumentTypeTests
    {
        private static readonly DateTime Now = new(2026, 12, 4, 9, 0, 0);

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_RejectsEmptyOrWhitespaceName(string name)
        {
            var exception = Assert.Throws<UserFriendlyException>(() => DocumentType.Create(name, null, Now));

            Assert.Equal(ErrorCodes.BadRequest, exception.ErrorCode);
            Assert.Equal(DocumentTypeConst.NAME_REQUIRED_MESSAGE, exception.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Update_RejectsEmptyOrWhitespaceNameAndKeepsOldName(string name)
        {
            var documentType = DocumentType.Create("Hợp đồng", null, Now);

            var exception = Assert.Throws<UserFriendlyException>(() => documentType.Update(name, 1, null, Now));

            Assert.Equal(DocumentTypeConst.NAME_REQUIRED_MESSAGE, exception.Message);
            Assert.Equal("Hợp đồng", documentType.Name);
        }

        [Fact]
        public void CreateAndUpdate_KeepValidNameAsIs()
        {
            var documentType = DocumentType.Create(" Hợp đồng ", null, Now);
            Assert.Equal(" Hợp đồng ", documentType.Name);

            documentType.Update("Quyết định", 2, null, Now);
            Assert.Equal("Quyết định", documentType.Name);
        }
    }
}
