using sh.be.shared.Constants.DigitalSignature;
using Xunit;

namespace sh.be.tests.DigitalSignature
{
    public class AppearanceFontTests
    {
        [Fact]
        public void DefaultSignatureFont_AcceptsOnlyTimesNewRomanFiles()
        {
            var files = PdfSigningConst.FONT_FILES[TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT];

            Assert.Equal(["times.ttf", "Times_New_Roman.ttf"], files);
        }
    }
}
