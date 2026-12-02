using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.DigitalSignature
{
    public class SigningBatchDomainServiceTests
    {
        private const long MaxLength = 10 * SigningBatchConst.BYTES_PER_MEGABYTE;

        [Theory]
        [InlineData("a.pdf", 0, SigningBatchConst.SKIP_REASON_EMPTY)]
        [InlineData("a.txt", 10, SigningBatchConst.SKIP_REASON_NOT_PDF)]
        public void FindRejectReason_ReportsEmptyAndNonPdfFiles(string fileName, long length, string expected)
        {
            Assert.Equal(expected, SigningBatchDomainService.FindRejectReason(fileName, length, MaxLength, []));
        }

        [Fact]
        public void FindRejectReason_ReportsFileLargerThanLimitWithLimitInMegabytes()
        {
            var reason = SigningBatchDomainService.FindRejectReason("a.pdf", MaxLength + 1, MaxLength, []);

            Assert.Equal(string.Format(SigningBatchConst.SKIP_REASON_TOO_LARGE, 10), reason);
        }

        [Fact]
        public void FindRejectReason_AcceptsFirstFileAndRejectsDuplicateIgnoringCase()
        {
            var acceptedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Assert.Null(SigningBatchDomainService.FindRejectReason("A.pdf", 10, MaxLength, acceptedNames));
            Assert.Equal(SigningBatchConst.SKIP_REASON_DUPLICATE, SigningBatchDomainService.FindRejectReason("a.PDF", 10, MaxLength, acceptedNames));
        }

        [Fact]
        public void ToErrorMessage_KeepsCustomMessageOfUserFriendlyException()
        {
            var exception = new UserFriendlyException(1, "thiếu font X");

            Assert.Equal("thiếu font X", SigningBatchDomainService.ToErrorMessage(exception));
        }
    }
}
