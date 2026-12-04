using sh.be.domain.Module.Construction.DocumentFields.Entities;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class DocumentFieldTests
    {
        private static readonly DateTime Now = new(2026, 12, 4, 9, 0, 0);

        private static DocumentField Create(string name, string field) =>
            DocumentField.Create(1, name, field, DocumentFieldConst.FIELD_TYPE_STRING, null, name, true, true, null, false, 1, null, Now);

        private static void Update(DocumentField documentField, string name, string field) =>
            documentField.Update(name, field, DocumentFieldConst.FIELD_TYPE_STRING, null, name, true, true, true, null, true, null, false, null, Now);

        [Theory]
        [InlineData("", "so_hieu", DocumentFieldConst.NAME_REQUIRED_MESSAGE)]
        [InlineData("   ", "so_hieu", DocumentFieldConst.NAME_REQUIRED_MESSAGE)]
        [InlineData("Số hiệu", "", DocumentFieldConst.FIELD_REQUIRED_MESSAGE)]
        [InlineData("Số hiệu", "   ", DocumentFieldConst.FIELD_REQUIRED_MESSAGE)]
        [InlineData("", "", DocumentFieldConst.NAME_REQUIRED_MESSAGE)]
        public void Create_RejectsEmptyOrWhitespaceNameOrField(string name, string field, string message)
        {
            var exception = Assert.Throws<UserFriendlyException>(() => Create(name, field));

            Assert.Equal(ErrorCodes.BadRequest, exception.ErrorCode);
            Assert.Equal(message, exception.Message);
        }

        [Theory]
        [InlineData("   ", "so_hieu", DocumentFieldConst.NAME_REQUIRED_MESSAGE)]
        [InlineData("Số hiệu", "", DocumentFieldConst.FIELD_REQUIRED_MESSAGE)]
        public void Update_RejectsEmptyOrWhitespaceNameOrFieldAndKeepsOldValues(string name, string field, string message)
        {
            var documentField = Create("Số hiệu", "so_hieu");

            var exception = Assert.Throws<UserFriendlyException>(() => Update(documentField, name, field));

            Assert.Equal(message, exception.Message);
            Assert.Equal("Số hiệu", documentField.Name);
            Assert.Equal("so_hieu", documentField.Field);
        }

        [Fact]
        public void CreateAndUpdate_KeepValidValuesAsIs()
        {
            var documentField = Create(" Số hiệu ", " so_hieu ");
            Assert.Equal(" Số hiệu ", documentField.Name);
            Assert.Equal(" so_hieu ", documentField.Field);

            Update(documentField, "Ngày ký", "ngay_ky");
            Assert.Equal("Ngày ký", documentField.Name);
            Assert.Equal("ngay_ky", documentField.Field);
        }
    }
}
