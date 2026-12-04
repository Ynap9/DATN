using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using Xunit;

namespace sh.be.tests.DigitalSignature
{
    public class TemplateDomainServiceTests
    {
        [Fact]
        public void EnsureConfigured_RejectsTemplateWithoutSavedPosition()
        {
            AssertNotConfigured(CreateTemplate(), []);
        }

        [Fact]
        public void EnsureConfigured_AcceptsArchiveTemplateAfterItsPositionIsCreated()
        {
            var template = Template.Create("TT05", null, TemplateConst.KIND_ARCHIVE, "user", DateTime.Now);

            TemplateDomainService.EnsureConfigured(template, [template.CreateArchiveSignaturePosition("user", DateTime.Now)]);
        }

        [Fact]
        public void EnsureConfigured_RejectsHiddenDigitalSignature()
        {
            var template = CreateTemplate(isShowDigitalSignature: false);

            AssertNotConfigured(template, [CreatePosition(template, TemplatePositionConst.DIGITAL_SIGNATURE)]);
        }

        [Theory]
        [InlineData(TemplatePositionConst.STAMP)]
        [InlineData(TemplatePositionConst.WET_SIGNATURE)]
        public void EnsureConfigured_RejectsImageThatIsNotTheSignatureField(int positionKind)
        {
            var template = CreateTemplate(isDigitalSignatureInImage: false);
            AddImages(template);

            AssertNotConfigured(template, [CreatePosition(template, positionKind)]);
        }

        [Theory]
        [InlineData(TemplatePositionConst.STAMP)]
        [InlineData(TemplatePositionConst.WET_SIGNATURE)]
        public void EnsureConfigured_AcceptsImageUsedAsSignatureField(int positionKind)
        {
            var template = CreateTemplate(isDigitalSignatureInImage: true);
            AddImages(template);

            TemplateDomainService.EnsureConfigured(template, [CreatePosition(template, positionKind)]);
        }

        [Fact]
        public void EnsureConfigured_RejectsSignatureInImageWithoutImage()
        {
            var template = CreateTemplate(isDigitalSignatureInImage: true);

            AssertNotConfigured(template, [CreatePosition(template, TemplatePositionConst.STAMP)]);
        }

        private static Template CreateTemplate(bool isShowDigitalSignature = true, bool isDigitalSignatureInImage = false)
        {
            var template = Template.Create("Văn bản", null, TemplateConst.KIND_STANDARD, "user", DateTime.Now);
            template.UpdateConfig(null, null, isShowDigitalSignature, isDigitalSignatureInImage, false, 100, 100, 0, null, null, null, 10, "user", DateTime.Now);
            return template;
        }

        private static void AddImages(Template template)
        {
            template.ChangeStampImage("stamp-url", "stamp-key");
            template.ChangeWetSignatureImage("wet-url", "wet-key");
        }

        private static TemplatePosition CreatePosition(Template template, int positionKind)
        {
            return TemplatePosition.Create(template.Id, positionKind, 1, 0.1, 0.1, 0.2, 0.1, "user", DateTime.Now);
        }

        private static void AssertNotConfigured(Template template, List<TemplatePosition> positions)
        {
            var exception = Assert.Throws<UserFriendlyException>(() => TemplateDomainService.EnsureConfigured(template, positions));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorTemplateNotConfigured, exception.ErrorCode);
        }
    }
}
