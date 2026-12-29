using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.shared.Constants.Construction;

namespace sh.be.tests.Construction
{
    public class ProjectDeadlineMailTests
    {
        private static readonly DateTime Today = new(2026, 12, 28);

        [Theory]
        // Chưa gửi lần nào
        [InlineData(false, 0, null, false)]
        // Đã gửi được thì không bao giờ gửi lại
        [InlineData(true, 1, -30, true)]
        // Lỗi trong hôm nay: bật lại máy chủ không gửi lại
        [InlineData(false, 1, 0, true)]
        // Lỗi hôm trước: thử lại
        [InlineData(false, 1, -1, false)]
        [InlineData(false, ProjectDeadlineConst.MAX_MAIL_ATTEMPTS, -1, true)]
        public void IsDeadlineMailClosed_BlocksResend(bool isSent, int attemptCount, int? lastAttemptDays, bool expected)
        {
            var lastAttemptDate = lastAttemptDays == null ? (DateTime?)null : Today.AddDays(lastAttemptDays.Value).AddHours(7);

            Assert.Equal(expected, ProjectDomainService.IsDeadlineMailClosed(isSent, attemptCount, lastAttemptDate, Today));
        }
    }
}
