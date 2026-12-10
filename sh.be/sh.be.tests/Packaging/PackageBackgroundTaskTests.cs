using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Implements;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.applications.Module.Packaging.Jobs;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Services;
using sh.be.shared.Constants.Core;

namespace sh.be.tests.Packaging
{
    public class PackageBackgroundTaskTests
    {
        private static readonly DateTime Now = new(2026, 12, 10, 9, 0, 0);

        [Theory]
        [InlineData(BackgroundTaskConst.KIND_PACKAGE_VERIFY, BackgroundTaskConst.TITLE_PACKAGE_VERIFY_FORMAT)]
        [InlineData(BackgroundTaskConst.KIND_PACKAGE_BUILD, BackgroundTaskConst.TITLE_PACKAGE_BUILD_FORMAT)]
        public void BuildTitle_shows_session_id(string kind, string titleFormat)
        {
            Assert.Equal(String.Format(titleFormat, 42), BackgroundTaskDomainService.BuildTitle(kind, "{\"SessionId\":42}"));
        }

        [Theory]
        [InlineData(BackgroundTaskConst.KIND_PACKAGE_VERIFY, "{")]
        [InlineData(BackgroundTaskConst.KIND_PACKAGE_BUILD, "{}")]
        [InlineData(BackgroundTaskConst.KIND_PACKAGE_BUILD, null)]
        public void BuildTitle_broken_parameters_falls_back_to_kind(string kind, string? parametersJson)
        {
            Assert.Equal(kind, BackgroundTaskDomainService.BuildTitle(kind, parametersJson));
        }

        [Theory]
        [InlineData(NotificationConst.TYPE_PACKAGE_VERIFY_DONE, NotificationConst.TITLE_PACKAGE_VERIFY_DONE)]
        [InlineData(NotificationConst.TYPE_PACKAGE_BUILD_DONE, NotificationConst.TITLE_PACKAGE_BUILD_DONE)]
        public void Notification_text_when_done(string type, string title)
        {
            var text = new NotificationTextDto();

            foreach (var isManager in new[] { true, false })
            {
                var (actualTitle, body) = NotificationTextBuilder.Build(type, isManager, text);
                Assert.Equal(title, actualTitle);
                Assert.Equal(NotificationConst.BODY_PACKAGE_DONE, body);
            }
        }

        [Theory]
        [InlineData(NotificationConst.TYPE_PACKAGE_VERIFY_FAILED, NotificationConst.TITLE_PACKAGE_VERIFY_FAILED)]
        [InlineData(NotificationConst.TYPE_PACKAGE_BUILD_FAILED, NotificationConst.TITLE_PACKAGE_BUILD_FAILED)]
        public void Notification_text_when_failed_shows_reason(string type, string title)
        {
            var text = new NotificationTextDto { ErrorMessage = "Phiên đóng gói đã bị huỷ" };

            foreach (var isManager in new[] { true, false })
            {
                var (actualTitle, body) = NotificationTextBuilder.Build(type, isManager, text);
                Assert.Equal(title, actualTitle);
                Assert.Equal("Phiên đóng gói đã bị huỷ", body);
            }
        }

        [Fact]
        public void Finished_notification_goes_to_runner_and_admins_on_failure_only()
        {
            var handlers = new IBackgroundTaskHandler[]
            {
                new PackageVerifyBackgroundTaskHandler(null!, null!),
                new PackageBuildBackgroundTaskHandler(null!, null!),
            };
            foreach (var handler in handlers)
            {
                var succeeded = BackgroundTask.Create("PACKAGE", null, null, "admin", Guid.NewGuid(), 3, "{\"SessionId\":1}", "PACKAGE_SESSION:1", Now);
                succeeded.Succeed(null, Now);
                var failed = BackgroundTask.Create("PACKAGE", null, null, "admin", Guid.NewGuid(), 3, "{\"SessionId\":1}", "PACKAGE_SESSION:1", Now);
                failed.Fail("Lỗi", null, Now);

                var succeededRequest = BackgroundTaskService.BuildFinishedNotifyRequest(succeeded, handler);
                var failedRequest = BackgroundTaskService.BuildFinishedNotifyRequest(failed, handler);

                Assert.Equal(handler.SucceededNotificationType, succeededRequest.Type);
                Assert.Equal(new List<string> { "admin" }, succeededRequest.UserIds);
                Assert.False(succeededRequest.IncludeAdmins);
                Assert.Empty(succeededRequest.MemberRoles);
                Assert.Equal(handler.FailedNotificationType, failedRequest.Type);
                Assert.True(failedRequest.IncludeAdmins);
            }
        }
    }
}
