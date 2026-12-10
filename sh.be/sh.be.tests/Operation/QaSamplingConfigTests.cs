using Moq;
using sh.be.domain.Module.Construction.DocumentTypes.Entities;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Repositories;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Operation
{
    public class QaSamplingConfigTests
    {
        private static readonly DateTime Now = new(2026, 12, 10, 9, 0, 0);

        [Theory]
        [InlineData(0)]
        [InlineData(101)]
        [InlineData(10.123)]
        public void Update_RejectsSamplePercentOutOfRange(double percent)
        {
            var config = QaSamplingConfig.Default(1);

            var exception = Assert.Throws<UserFriendlyException>(() => config.Update(true, (decimal)percent, 100, "admin", Now));

            Assert.Equal(ErrorCodes.BadRequest, exception.ErrorCode);
        }

        [Fact]
        public void Update_AcceptsBoundsAndKeepsFlag()
        {
            var config = QaSamplingConfig.Default(1);

            config.Update(true, 1, 100, "admin", Now);

            Assert.True(config.IsEnabled);
            Assert.Equal(1, config.SamplePercent);
            Assert.Equal(100, config.ThresholdPercent);
        }

        [Fact]
        public void EnsureCanDisable_BlocksWhenOpenSampleTicketExists()
        {
            var exception = Assert.Throws<UserFriendlyException>(() => QaAssignmentDomainService.EnsureCanDisable(true));
            Assert.Equal(ErrorCodes.ConstructionErrorQaSamplingInUse, exception.ErrorCode);
            QaAssignmentDomainService.EnsureCanDisable(false);
        }

        [Fact]
        public void EnsureCanEnable_BlocksWhenQaActivityExists()
        {
            var exception = Assert.Throws<UserFriendlyException>(() => QaAssignmentDomainService.EnsureCanEnable(true));
            Assert.Equal(ErrorCodes.ConstructionErrorQaSamplingHasQaActivity, exception.ErrorCode);
            QaAssignmentDomainService.EnsureCanEnable(false);
        }

        private static (AssignmentDomainService Service, Mock<IAssignmentRepository> Repo, OperationAccess Access) Setup(bool samplingEnabled)
        {
            var repo = new Mock<IAssignmentRepository>();
            repo.Setup(r => r.IsQaSamplingEnabledAsync(It.IsAny<int>())).ReturnsAsync(samplingEnabled);
            repo.Setup(r => r.GetWaitingSampleTicketsOfEntryUserAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>())).ReturnsAsync([]);
            repo.Setup(r => r.GetActiveDataTicketsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>())).ReturnsAsync([]);
            var qaAssignmentDomainService = new QaAssignmentDomainService(new Mock<IQaSamplingConfigRepository>().Object, new Mock<IQaTicketRepository>().Object,
                new Mock<IUserRepository>().Object, new Mock<IRoleRepository>().Object);
            var service = new AssignmentDomainService(repo.Object, new Mock<IRoleRepository>().Object, new Mock<IProjectMemberRepository>().Object,
                qaAssignmentDomainService);
            var project = Project.Create("P", null, null, true, "admin", Now);
            var documentType = DocumentType.Create("D", "admin", Now);
            return (service, repo, new OperationAccess(project, documentType, true, null));
        }

        private static ProjectMember Member(string userId, string role) => ProjectMember.Create(0, 0, userId, role, null, "admin", Now);

        [Fact]
        public async Task ApplyQaReviewer_RejectsWhenSamplingDisabled()
        {
            var (service, _, access) = Setup(false);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => service.ApplyQaReviewerAsync(access, ["d1"], "qa1", "admin", Now));

            Assert.Equal(ErrorCodes.ConstructionErrorQaSamplingDisabled, exception.ErrorCode);
        }

        [Fact]
        public async Task ApplyQaReviewer_RejectsNonDataMember()
        {
            var (service, repo, access) = Setup(true);
            repo.Setup(r => r.FindMemberAsync(It.IsAny<int>(), It.IsAny<int>(), "d1", RoleConstants.ROLE_DATA)).ReturnsAsync((ProjectMember?)null);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => service.ApplyQaReviewerAsync(access, ["d1"], "qa1", "admin", Now));

            Assert.Equal(ErrorCodes.OperationErrorAssigneeNotMember, exception.ErrorCode);
        }

        [Fact]
        public async Task ApplyQaReviewer_RejectsInactiveQa()
        {
            var (service, repo, access) = Setup(true);
            repo.Setup(r => r.FindMemberAsync(It.IsAny<int>(), It.IsAny<int>(), "d1", RoleConstants.ROLE_DATA)).ReturnsAsync(Member("d1", RoleConstants.ROLE_DATA));
            repo.Setup(r => r.FindActiveMemberAsync(It.IsAny<int>(), It.IsAny<int>(), "qa1", RoleConstants.ROLE_QA)).ReturnsAsync((ProjectMember?)null);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => service.ApplyQaReviewerAsync(access, ["d1"], "qa1", "admin", Now));

            Assert.Equal(ErrorCodes.OperationErrorAssigneeNotMember, exception.ErrorCode);
        }

        [Fact]
        public async Task ApplyQaReviewer_AddsChangesAndSkipsSameQa()
        {
            var (service, repo, access) = Setup(true);
            repo.Setup(r => r.FindMemberAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), RoleConstants.ROLE_DATA))
                .ReturnsAsync((int _, int _, string u, string _) => Member(u, RoleConstants.ROLE_DATA));
            repo.Setup(r => r.FindActiveMemberAsync(It.IsAny<int>(), It.IsAny<int>(), "qa2", RoleConstants.ROLE_QA)).ReturnsAsync(Member("qa2", RoleConstants.ROLE_QA));
            repo.Setup(r => r.GetReviewerAssignmentsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyCollection<string>>()))
                .ReturnsAsync([
                    QaReviewerAssignment.Create(0, 0, "d2", "qa1", "admin", Now),
                    QaReviewerAssignment.Create(0, 0, "d3", "qa2", "admin", Now),
                ]);

            var change = await service.ApplyQaReviewerAsync(access, ["d1", "d2", "d3"], "qa2", "admin", Now);

            Assert.Equal(["d1", "d2"], change.AssignedDataUserIds);
            Assert.Empty(change.UnassignedDataUserIds);
            Assert.Equal(1, change.UnchangedCount);
            repo.Verify(r => r.AddReviewerAssignment(It.Is<QaReviewerAssignment>(a => a.DataUserId == "d1" && a.QaUserId == "qa2")), Times.Once);
        }

        [Fact]
        public async Task ApplyQaReviewer_NullQaRemovesExistingRows()
        {
            var (service, repo, access) = Setup(true);
            repo.Setup(r => r.FindMemberAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), RoleConstants.ROLE_DATA))
                .ReturnsAsync((int _, int _, string u, string _) => Member(u, RoleConstants.ROLE_DATA));
            var existing = QaReviewerAssignment.Create(0, 0, "d1", "qa1", "admin", Now);
            repo.Setup(r => r.GetReviewerAssignmentsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IReadOnlyCollection<string>>())).ReturnsAsync([existing]);

            var change = await service.ApplyQaReviewerAsync(access, ["d1", "d2"], null, "admin", Now);

            Assert.Equal(["d1"], change.UnassignedDataUserIds);
            Assert.Equal(1, change.UnchangedCount);
            Assert.True(existing.Deleted);
        }

        [Fact]
        public async Task EnsureNotQaSampling_BlocksSamplingProject()
        {
            var (service, _, _) = Setup(true);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => service.EnsureNotQaSamplingAsync(1));

            Assert.Equal(ErrorCodes.ConstructionErrorQaSamplingByEntryUser, exception.ErrorCode);
        }
    }
}
