using sh.be.applications.Module.Construction.Implements;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Implements;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Core;

namespace sh.be.tests.Construction
{
    public class QaSampleNotificationTests
    {
        private static NotificationTextDto RejectedText()
        {
            return new NotificationTextDto { PairName = "Dự án A · Hồ sơ", EntryUserName = "Nguyễn An", DocumentCount = 10, SampleSize = 3, FailedCount = 2 };
        }

        [Fact]
        public void Build_rejected_for_entry_user()
        {
            var (title, body) = NotificationTextBuilder.Build(NotificationConst.TYPE_QA_SAMPLE_CONCLUDED, false, RejectedText());

            Assert.Equal(NotificationConst.TITLE_QA_SAMPLE_REJECTED, title);
            Assert.Contains("2/3 mẫu sai, rà lại 10 văn bản", body);
            Assert.DoesNotContain("Người nhập:", body);
        }

        [Fact]
        public void Build_rejected_for_manager_has_entry_user()
        {
            var (title, body) = NotificationTextBuilder.Build(NotificationConst.TYPE_QA_SAMPLE_CONCLUDED, true, RejectedText());

            Assert.Equal(NotificationConst.TITLE_QA_SAMPLE_REJECTED, title);
            Assert.Contains("Người nhập: Nguyễn An", body);
        }

        [Fact]
        public void Rejected_notifies_entry_user_and_leader_with_failed_samples()
        {
            var request = QaSampleNotification.Rejected(1, 2, "data1", "Nguyễn An", 10, 3, [5, 8], "qa1");

            Assert.Equal(NotificationConst.TYPE_QA_SAMPLE_CONCLUDED, request.Type);
            Assert.Equal(["data1"], request.UserIds);
            Assert.Equal([RoleConstants.ROLE_LEADER], request.MemberRoles);
            Assert.False(request.IsPassed);
            Assert.Equal([5, 8], request.SubmissionIds);
            Assert.Equal(2, request.FailedCount);
            Assert.Equal("qa1", request.ActorUserId);
            Assert.True(request.ExcludeActor);
        }
    }
}
