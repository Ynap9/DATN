using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.shared.Constants.Auth;

namespace sh.be.tests.Operation
{
    public class ProjectMemberRemovalTests
    {
        private static readonly DateTime CreatedDate = new(2026, 12, 1, 9, 0, 0);

        private static ProjectMember Create(int projectId, string role) =>
            ProjectMember.Create(projectId, 1, "user-1", role, null, null, "admin", CreatedDate);

        [Fact]
        public void SelectMembersLosingRole_ReturnsRowsWhoseRoleIsDropped()
        {
            var data = Create(1, RoleConstants.ROLE_DATA);
            var otherData = Create(2, RoleConstants.ROLE_DATA);
            var qa = Create(3, RoleConstants.ROLE_QA);

            var removed = ProjectMemberDomainService.SelectMembersLosingRole([data, otherData, qa], [RoleConstants.ROLE_QA]);

            Assert.Equal([data, otherData], removed);
        }

        [Fact]
        public void SelectMembersLosingRole_KeepsAllRowsWhenRolesStillHeld()
        {
            var data = Create(1, RoleConstants.ROLE_DATA);
            var leader = Create(2, RoleConstants.ROLE_LEADER);

            var removed = ProjectMemberDomainService.SelectMembersLosingRole([data, leader],
                [RoleConstants.ROLE_LEADER, RoleConstants.ROLE_DATA, RoleConstants.ROLE_ADMIN]);

            Assert.Empty(removed);
        }

        [Fact]
        public void SelectMembersLosingRole_RemovesEveryRowWhenNoStaffRoleLeft()
        {
            var data = Create(1, RoleConstants.ROLE_DATA);
            var leader = Create(2, RoleConstants.ROLE_LEADER);

            var removed = ProjectMemberDomainService.SelectMembersLosingRole([data, leader], [RoleConstants.ROLE_ADMIN]);

            Assert.Equal([data, leader], removed);
        }
    }
}
