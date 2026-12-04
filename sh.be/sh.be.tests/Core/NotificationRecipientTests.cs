using sh.be.applications.Module.Construction.Jobs;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Implements;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Core;

namespace sh.be.tests.Core
{
    public class NotificationRecipientTests
    {
        private const string LeaderA = "leader-a";
        private const string LeaderB = "leader-b";
        private const string Data = "data";
        private const string Qa = "qa";
        private const string Admin = "admin";
        private const string Reason = "Sheet không còn cột F01";

        private static readonly DateTime Now = new(2026, 12, 4, 9, 0, 0);
        private static readonly List<ProjectMember> Members =
        [
            ProjectMember.Create(1, 1, LeaderA, RoleConstants.ROLE_LEADER, null, null, null, Now),
            ProjectMember.Create(1, 1, LeaderB, RoleConstants.ROLE_LEADER, null, null, null, Now),
            ProjectMember.Create(1, 1, Data, RoleConstants.ROLE_DATA, LeaderA, null, null, Now),
            ProjectMember.Create(1, 1, Qa, RoleConstants.ROLE_QA, LeaderA, null, null, Now),
        ];
        private static readonly HashSet<string> Admins = [Admin];
        private static readonly IBackgroundTaskHandler ImportHandler = new SubmissionImportBackgroundTaskHandler(null!, null!, null!, null!, null!, null!);
        private static readonly IBackgroundTaskHandler ExportHandler = new SubmissionExportBackgroundTaskHandler(null!);

        private static BackgroundTask Task(string kind, string createdByUserId, bool isSucceeded)
        {
            var backgroundTask = BackgroundTask.Create(kind, 1, 1, createdByUserId, Guid.NewGuid(), 3, "{}", null, Now);
            if (isSucceeded)
            {
                backgroundTask.Succeed(null, Now);
            }
            else
            {
                backgroundTask.Fail(Reason, null, Now);
            }
            return backgroundTask;
        }

        // Tiêu đề và nội dung từng người nhận, chọn câu như NotificationWriter
        private static Dictionary<string, (string Title, string Body)> Texts(NotifyRequestDto dto)
        {
            var managerUserIds = NotificationWriter.ResolveManagerUserIds(dto, Members, Admins);
            var text = new NotificationTextDto { PairName = "Dự án · Loại", ActorName = "Người chạy", ErrorMessage = dto.ErrorMessage };
            return NotificationWriter.ResolveRecipientUserIds(dto, Members, Admins)
                .ToDictionary(userId => userId, userId => NotificationTextBuilder.Build(dto.Type, managerUserIds.Contains(userId), text));
        }

        [Fact]
        public void ImportSucceeded_ByLeader_RunnerAndAdminGetManagerTextOtherLeaderGetsStaffText()
        {
            var texts = Texts(BackgroundTaskService.BuildFinishedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_IMPORT, LeaderA, true), ImportHandler));

            Assert.Equal([Admin, Data, LeaderA, LeaderB, Qa], texts.Keys.Order());
            Assert.Equal(NotificationConst.TITLE_IMPORT_DONE_MANAGER, texts[LeaderA].Title);
            Assert.Equal(NotificationConst.TITLE_IMPORT_DONE_MANAGER, texts[Admin].Title);
            Assert.All([LeaderB, Data, Qa], userId => Assert.Equal(NotificationConst.TITLE_IMPORT_DONE_STAFF, texts[userId].Title));
        }

        [Fact]
        public void ImportFailed_ByLeader_OnlyRunnerAndAdminSeeReason()
        {
            var texts = Texts(BackgroundTaskService.BuildFinishedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_IMPORT, LeaderA, false), ImportHandler));

            Assert.Equal([Admin, Data, LeaderA, LeaderB, Qa], texts.Keys.Order());
            Assert.All([LeaderA, Admin], userId =>
            {
                Assert.Equal(NotificationConst.TITLE_IMPORT_FAILED_MANAGER, texts[userId].Title);
                Assert.Contains(Reason, texts[userId].Body);
            });
            Assert.All([LeaderB, Data, Qa], userId =>
            {
                Assert.Equal(NotificationConst.TITLE_ENTRY_REOPENED_STAFF, texts[userId].Title);
                Assert.DoesNotContain(Reason, texts[userId].Body);
            });
        }

        [Fact]
        public void ImportStarted_ByLeader_RunnerExcludedOtherLeaderGetsStaffText()
        {
            var texts = Texts(SubmissionImportBackgroundTaskHandler.BuildStartedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_IMPORT, LeaderA, true)));

            Assert.Equal([Admin, Data, LeaderB, Qa], texts.Keys.Order());
            Assert.Equal(NotificationConst.TITLE_IMPORT_STARTED_MANAGER, texts[Admin].Title);
            Assert.All([LeaderB, Data, Qa], userId => Assert.Equal(NotificationConst.TITLE_IMPORT_STARTED_STAFF, texts[userId].Title));
        }

        [Fact]
        public void ImportByAdmin_AdminGetsResultAndEveryLeaderGetsStaffText()
        {
            var started = Texts(SubmissionImportBackgroundTaskHandler.BuildStartedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_IMPORT, Admin, true)));
            var finished = Texts(BackgroundTaskService.BuildFinishedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_IMPORT, Admin, true), ImportHandler));

            Assert.DoesNotContain(Admin, started.Keys);
            Assert.Equal(NotificationConst.TITLE_IMPORT_DONE_MANAGER, finished[Admin].Title);
            Assert.All([LeaderA, LeaderB], userId =>
            {
                Assert.Equal(NotificationConst.TITLE_IMPORT_STARTED_STAFF, started[userId].Title);
                Assert.Equal(NotificationConst.TITLE_IMPORT_DONE_STAFF, finished[userId].Title);
            });
        }

        [Fact]
        public void Export_RecipientsUnchanged_CreatorOnSuccessCreatorAndAdminOnFailure()
        {
            var succeeded = BackgroundTaskService.BuildFinishedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL, LeaderA, true), ExportHandler);
            var failed = BackgroundTaskService.BuildFinishedNotifyRequest(Task(BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL, LeaderA, false), ExportHandler);

            Assert.Equal([LeaderA], NotificationWriter.ResolveRecipientUserIds(succeeded, Members, Admins));
            Assert.Equal([Admin, LeaderA], NotificationWriter.ResolveRecipientUserIds(failed, Members, Admins).Order());
        }

        [Fact]
        public void OtherTypes_EveryLeaderOfPairStillGetsManagerText()
        {
            var dto = new NotifyRequestDto { Type = NotificationConst.TYPE_ACCEPTANCE_STARTED, ActorUserId = LeaderA };

            Assert.Equal([Admin, LeaderA, LeaderB], NotificationWriter.ResolveManagerUserIds(dto, Members, Admins).Order());
        }
    }
}
