using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Implements;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Core.Services;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class ProjectStorageReleaseTests
    {
        private static readonly DateTime Today = new(2026, 12, 10);

        private static Project CreateDone()
        {
            var project = Project.Create("A", Today.AddDays(-30), Today.AddDays(30), true, null, Today);
            project.StartAcceptance(null, Today);
            project.FinishAcceptance(null, Today);
            return project;
        }

        private static Project CreateArchived()
        {
            var project = CreateDone();
            project.Archive(null, Today);
            return project;
        }

        private static int ErrorCodeOf(Action action)
        {
            return Assert.Throws<UserFriendlyException>(action).ErrorCode;
        }

        [Fact]
        public void Archive_only_from_done()
        {
            Assert.Equal(ProjectConst.ARCHIVED, CreateArchived().Status);

            var doing = Project.Create("B", Today.AddDays(-30), Today.AddDays(30), true, null, Today);
            Assert.Equal(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid, ErrorCodeOf(() => doing.Archive(null, Today)));
        }

        [Fact]
        public void Update_cannot_set_archived_by_hand()
        {
            var project = CreateDone();

            Assert.Equal(ErrorCodes.ConstructionErrorProjectArchivedManual,
                ErrorCodeOf(() => project.Update("A", project.StartedAt, project.EndedAt, ProjectConst.ARCHIVED, null, Today)));
        }

        [Theory]
        [InlineData(ProjectConst.DOING)]
        [InlineData(ProjectConst.ACCEPTING)]
        [InlineData(ProjectConst.DONE)]
        [InlineData(ProjectConst.EXPIRED)]
        public void Update_archived_cannot_leave_archived(int status)
        {
            var project = CreateArchived();

            Assert.Equal(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid,
                ErrorCodeOf(() => project.Update("A", project.StartedAt, project.EndedAt, status, null, Today)));
        }

        [Fact]
        public void Update_archived_keeps_archived_when_renaming()
        {
            var project = CreateArchived();

            project.Update("Tên mới", project.StartedAt, project.EndedAt, ProjectConst.ARCHIVED, null, Today);

            Assert.Equal("Tên mới", project.Name);
            Assert.Equal(ProjectConst.ARCHIVED, project.Status);
        }

        [Fact]
        public void Archived_only_admin_edits()
        {
            var project = CreateArchived();

            project.EnsureEditable(false, true);
            project.EnsureImportable(true);
            project.EnsureAiOcrRunnable(true);
            project.EnsureDocumentTypesChangeable([1], [], true);
            Assert.Equal(ErrorCodes.ConstructionErrorProjectArchivedNotEditable, ErrorCodeOf(() => project.EnsureEditable(false, false)));
            Assert.Equal(ErrorCodes.ConstructionErrorProjectArchivedNotEditable, ErrorCodeOf(() => project.EnsureImportable(false)));
            Assert.Equal(ErrorCodes.ConstructionErrorProjectArchivedNotEditable, ErrorCodeOf(() => project.EnsureAiOcrRunnable(false)));
            Assert.Equal(ErrorCodes.ConstructionErrorProjectArchivedNotEditable, ErrorCodeOf(() => project.EnsureDocumentTypesChangeable([1], [], false)));
        }

        [Fact]
        public void Done_rules_unchanged_for_admin()
        {
            var project = CreateDone();

            Assert.Equal(ErrorCodes.ConstructionErrorProjectDoneNotEditable, ErrorCodeOf(() => project.EnsureEditable(false, true)));
            project.EnsureEditable(true, true);
        }

        [Fact]
        public void Archived_blocks_sampling_for_everyone()
        {
            Assert.Equal(ErrorCodes.ConstructionErrorProjectArchivedNotEditable, ErrorCodeOf(() => CreateArchived().EnsureSampleReviewable()));
        }

        [Fact]
        public void Archived_acceptance_report_allowed()
        {
            CreateArchived().EnsureAcceptanceReportable();
        }

        [Fact]
        public void Release_only_done_and_admin()
        {
            CreateDone().EnsureStorageReleasable();
            Assert.Equal(ErrorCodes.ConstructionErrorProjectNotReleasable, ErrorCodeOf(() => CreateArchived().EnsureStorageReleasable()));
            Assert.Equal(ErrorCodes.BadRequest, ErrorCodeOf(() => ProjectDomainService.EnsureCanReleaseStorage(false)));
            ProjectDomainService.EnsureCanReleaseStorage(true);
        }

        [Theory]
        [InlineData(3, 0, 0, true, ProjectStorageReleaseConst.LINK_UNSIGNED)]
        [InlineData(2, 2, 2, true, ProjectStorageReleaseConst.LINK_RELEASED)]
        [InlineData(2, 2, 0, false, ProjectStorageReleaseConst.LINK_EXTERNAL)]
        [InlineData(3, 2, 0, true, ProjectStorageReleaseConst.LINK_SHARED)]
        [InlineData(2, 2, 0, true, ProjectStorageReleaseConst.LINK_RELEASABLE)]
        public void Classify_storage_link(int submissionCount, int signedCount, int releasedCount, bool isInStorage, int expected)
        {
            var link = new ProjectStorageLinkState("https://kho/a.pdf", submissionCount, signedCount, releasedCount);

            Assert.Equal(expected, ProjectDomainService.ClassifyStorageLink(link, isInStorage));
        }

        [Fact]
        public void BuildTitle_storage_release()
        {
            Assert.Equal(BackgroundTaskConst.TITLE_PROJECT_STORAGE_RELEASE, BackgroundTaskDomainService.BuildTitle(BackgroundTaskConst.KIND_PROJECT_STORAGE_RELEASE, "{\"ProjectId\":1}"));
        }

        [Fact]
        public void Notification_text_storage_release()
        {
            var (doneTitle, doneBody) = NotificationTextBuilder.Build(NotificationConst.TYPE_PROJECT_STORAGE_RELEASE_DONE, true, new NotificationTextDto { PairName = "Dự án A" });
            Assert.Equal(NotificationConst.TITLE_PROJECT_STORAGE_RELEASE_DONE, doneTitle);
            Assert.Contains(NotificationConst.BODY_PROJECT_STORAGE_RELEASE_DONE, doneBody);

            var (failedTitle, failedBody) = NotificationTextBuilder.Build(NotificationConst.TYPE_PROJECT_STORAGE_RELEASE_FAILED, true,
                new NotificationTextDto { PairName = "Dự án A", ErrorMessage = "Kho lỗi" });
            Assert.Equal(NotificationConst.TITLE_PROJECT_STORAGE_RELEASE_FAILED, failedTitle);
            Assert.Contains("Kho lỗi", failedBody);
        }
    }
}
