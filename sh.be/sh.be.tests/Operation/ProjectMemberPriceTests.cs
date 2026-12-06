using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Operation
{
    public class ProjectMemberPriceTests
    {
        private static readonly DateTime CreatedDate = new(2026, 12, 6, 9, 0, 0);

        private static ProjectMember CreateData() =>
            ProjectMember.Create(1, 1, "user-1", RoleConstants.ROLE_DATA, "leader-1", null, "leader-1", CreatedDate);

        [Fact]
        public void ChangePrice_AllowsActualPriceBeforeCompanyPrice()
        {
            var member = CreateData();

            Assert.True(member.ChangePrice(null, 650m, "leader-1", CreatedDate));
            Assert.Null(member.CompanyPrice);
            Assert.Equal(650m, member.ActualPrice);
        }

        [Fact]
        public void ChangePrice_CompanyPriceSetLaterMustNotBeBelowActual()
        {
            var member = CreateData();
            member.ChangePrice(null, 650m, "leader-1", CreatedDate);

            var error = Assert.Throws<UserFriendlyException>(() => member.ChangePrice(600m, null, "admin", CreatedDate));
            Assert.Equal(ErrorCodes.OperationErrorPriceInvalid, error.ErrorCode);
            Assert.True(member.ChangePrice(800m, null, "admin", CreatedDate));
            Assert.Equal(800m, member.CompanyPrice);
            Assert.Equal(650m, member.ActualPrice);
        }

        [Fact]
        public void ChangePrice_RejectsActualPriceOutOfRangeWithoutCompanyPrice()
        {
            var member = CreateData();

            Assert.Throws<UserFriendlyException>(() => member.ChangePrice(null, -1m, "leader-1", CreatedDate));
            Assert.Throws<UserFriendlyException>(() => member.ChangePrice(null, PriceConst.PRICE_MAX + 1, "leader-1", CreatedDate));
        }

        [Fact]
        public void EnsureValidNewMemberPrice_ChecksActualNotAboveCompany()
        {
            ProjectMemberDomainService.EnsureValidNewMemberPrice(null, null);
            ProjectMemberDomainService.EnsureValidNewMemberPrice(800m, 650m);
            ProjectMemberDomainService.EnsureValidNewMemberPrice(800m, null);
            ProjectMemberDomainService.EnsureValidNewMemberPrice(null, 650m);

            var error = Assert.Throws<UserFriendlyException>(() => ProjectMemberDomainService.EnsureValidNewMemberPrice(800m, 900m));
            Assert.Equal(ErrorCodes.OperationErrorPriceInvalid, error.ErrorCode);
            Assert.Throws<UserFriendlyException>(() => ProjectMemberDomainService.EnsureValidNewMemberPrice(null, -5m));
        }
    }
}
