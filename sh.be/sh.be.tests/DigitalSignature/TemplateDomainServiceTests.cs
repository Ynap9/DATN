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
            var exception = Assert.Throws<UserFriendlyException>(() => TemplateDomainService.EnsureConfigured([]));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorTemplateNotConfigured, exception.ErrorCode);
        }

        [Fact]
        public void EnsureConfigured_AcceptsArchiveTemplateAfterItsPositionIsCreated()
        {
            var template = Template.Create("TT05", null, TemplateConst.KIND_ARCHIVE, "user", DateTime.Now);

            TemplateDomainService.EnsureConfigured([template.CreateArchiveSignaturePosition("user", DateTime.Now)]);
        }
    }
}
