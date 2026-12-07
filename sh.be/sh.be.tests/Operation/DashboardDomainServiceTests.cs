using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Operation.Dashboards.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Operation
{
    public class DashboardDomainServiceTests
    {
        private static readonly DateTime Today = new(2026, 12, 5);

        [Fact]
        public void SummarizeDocuments_GroupsDoNotOverlapAndSumToTotal()
        {
            var groups = DashboardDomainService.SummarizeDocuments(
            [
                new(SubmissionConst.NOT_CHECKED, SubmissionConst.QA_NOT_REVIEWED, true, true, 4),
                new(SubmissionConst.NOT_CHECKED, SubmissionConst.QA_NOT_REVIEWED, true, false, 3),
                new(SubmissionConst.RETURNED, SubmissionConst.QA_FAILED, true, true, 2),
                new(SubmissionConst.RETURNED, SubmissionConst.QA_FAILED, true, false, 1),
                new(SubmissionConst.CHECKED, SubmissionConst.QA_PASSED, true, true, 5),
                new(SubmissionConst.CHECKED, SubmissionConst.QA_NOT_REVIEWED, true, true, 6),
                new(SubmissionConst.CHECKED, SubmissionConst.QA_FAILED, true, true, 1),
                new(SubmissionConst.CHECKED, SubmissionConst.QA_NOT_REVIEWED, false, true, 7),
                new(SubmissionConst.CHECKED, SubmissionConst.QA_PASSED, false, false, 2),
            ]);

            Assert.Equal(31, groups.Total);
            Assert.Equal(7, groups.NotChecked);
            Assert.Equal(3, groups.Unassigned);
            Assert.Equal(3, groups.Returned);
            Assert.Equal(2, groups.ReturnedHeld);
            Assert.Equal(1, groups.ReturnedPool);
            Assert.Equal(7, groups.QaPassed);
            Assert.Equal(7, groups.WaitingQa);
            Assert.Equal(7, groups.CheckedNoQa);
            Assert.Equal(groups.Total, groups.NotChecked + groups.Returned + groups.QaPassed + groups.WaitingQa + groups.CheckedNoQa);
            Assert.Equal(groups.Checked, groups.QaPassed + groups.WaitingQa + groups.CheckedNoQa);
        }

        [Fact]
        public void SummarizeDocuments_EmptyGivesZeros()
        {
            var groups = DashboardDomainService.SummarizeDocuments([]);

            Assert.Equal(0, groups.Total);
            Assert.Equal(0, DashboardDomainService.ToPercent(groups.Checked, groups.Total));
        }

        [Theory]
        [InlineData(100, 40, 30, 30, 60)]
        [InlineData(100, 40, 7, 30, 258)]
        [InlineData(100, 40, 0, 30, null)]
        [InlineData(100, 100, 10, 30, null)]
        public void CalculateEtaDays_RoundsUpRemainingBySpeedOfPeriod(int total, int checkedCount, int checkedInPeriod, int periodDays, int? expected)
        {
            Assert.Equal(expected, DashboardDomainService.CalculateEtaDays(total, checkedCount, checkedInPeriod, periodDays));
        }

        [Fact]
        public void ResolvePreviousRange_SameLengthRightBeforeFromDate()
        {
            var (fromDate, toDate) = DashboardDomainService.ResolvePreviousRange(new DateTime(2026, 11, 6), new DateTime(2026, 12, 5));

            Assert.Equal(new DateTime(2026, 10, 7), fromDate);
            Assert.Equal(new DateTime(2026, 11, 5), toDate);
        }

        [Fact]
        public void Deltas_NullWhenPreviousHasNoData()
        {
            Assert.Null(DashboardDomainService.CalculateDeltaPercent(10, 0));
            Assert.Equal(-50m, DashboardDomainService.CalculateDeltaPercent(5, 10));
            Assert.Null(DashboardDomainService.ToRate(0, 0));
            Assert.Null(DashboardDomainService.CalculateDeltaPoints(80m, null));
            Assert.Equal(-5m, DashboardDomainService.CalculateDeltaPoints(75m, 80m));
        }

        [Fact]
        public void Accumulate_StartsFromEarlierAndUndatedAndEndsAtCurrentTotal()
        {
            var countByDay = new Dictionary<DateTime, int>
            {
                [new DateTime(2026, 12, 1)] = 5,
                [new DateTime(2026, 12, 3)] = 2,
                [new DateTime(2026, 12, 5)] = 1,
            };

            var cumulative = DashboardDomainService.Accumulate(countByDay, 3, new DateTime(2026, 12, 3), Today);

            Assert.Equal([10, 10, 11], cumulative);
            Assert.Equal(3 + countByDay.Values.Sum(), cumulative[^1]);
        }

        [Fact]
        public void SummarizeDeadlines_OverdueIsExpiredOrAcceptingOverdueAndWarningIsWithinWarningDays()
        {
            var warning = Project.Create("A", null, Today.AddDays(3), true, null, Today);
            var warningLater = Project.Create("B", null, Today.AddDays(6), true, null, Today);
            var overdue = Project.Create("C", null, Today.AddDays(-4), true, null, Today);
            var accepting = Project.Create("D", null, Today.AddDays(-2), true, null, Today);
            accepting.StartAcceptance(null, Today);
            var farAway = Project.Create("E", null, Today.AddDays(30), true, null, Today);
            var noEnd = Project.Create("F", null, null, true, null, Today);

            var summary = DashboardDomainService.SummarizeDeadlines([warning, warningLater, overdue, accepting, farAway, noEnd], Today, 7);

            Assert.Equal(2, summary.OverdueCount);
            Assert.Equal(4, summary.MaxOverdueDays);
            Assert.Equal(2, summary.WarningCount);
            Assert.Equal(3, summary.MinDaysLeft);
        }

        [Fact]
        public void SummarizeDeadlines_NoneGivesNulls()
        {
            var summary = DashboardDomainService.SummarizeDeadlines([], Today, 7);

            Assert.Equal(0, summary.OverdueCount);
            Assert.Null(summary.MaxOverdueDays);
            Assert.Null(summary.MinDaysLeft);
        }

        [Fact]
        public void EnsureRole_AdminDashboardForAdminOrSuperAdminOnly()
        {
            DashboardDomainService.EnsureRole([RoleConstants.ROLE_SUPER_ADMIN], RoleConstants.ROLE_ADMIN);
            DashboardDomainService.EnsureRole([RoleConstants.ROLE_QA], RoleConstants.ROLE_QA);

            Assert.Throws<UserFriendlyException>(() => DashboardDomainService.EnsureRole([RoleConstants.ROLE_LEADER], RoleConstants.ROLE_ADMIN));
            Assert.Throws<UserFriendlyException>(() => DashboardDomainService.EnsureRole([RoleConstants.ROLE_DATA], RoleConstants.ROLE_QA));
        }

        [Fact]
        public void EnsureProjectInScope_RejectsProjectOutsideLeaderPairs()
        {
            DashboardDomainService.EnsureProjectInScope([1, 2], null);
            DashboardDomainService.EnsureProjectInScope([1, 2], 2);

            Assert.Throws<UserFriendlyException>(() => DashboardDomainService.EnsureProjectInScope([1, 2], 3));
        }

        [Theory]
        [InlineData(1, false)]
        [InlineData(2, true)]
        public void IsOneReturnFromPool_TrueFromSecondReturn(int returnCount, bool expected)
        {
            Assert.Equal(expected, DashboardDomainService.IsOneReturnFromPool(returnCount));
        }

        [Fact]
        public void SumCost_SkipsExpiredProjectAndCompanyPriceMissingLines()
        {
            var total = DashboardDomainService.SumCost(
            [
                new(ProjectConst.DOING, 1000m, 1500m),
                new(ProjectConst.ACCEPTING, 400m, null),
                new(ProjectConst.DONE, 600m, 900m),
                new(ProjectConst.EXPIRED, 5000m, 7000m),
            ]);

            Assert.Equal(2000m, total.ActualAmount);
            Assert.Equal(2400m, total.CompanyAmount);
            // Chênh lệch chỉ trên dòng có giá công ty: 2400 − (1000 + 600)
            Assert.Equal(800m, total.Difference);
        }

        [Fact]
        public void SumCost_CompanyAmountNullWhenNoCountedLineHasCompanyPrice()
        {
            var noCompanyPrice = DashboardDomainService.SumCost([new(ProjectConst.DOING, 300m, null), new(ProjectConst.EXPIRED, 100m, 200m)]);
            var onlyExpired = DashboardDomainService.SumCost([new(ProjectConst.EXPIRED, 100m, 200m)]);

            Assert.Equal(300m, noCompanyPrice.ActualAmount);
            Assert.Null(noCompanyPrice.CompanyAmount);
            Assert.Null(noCompanyPrice.Difference);
            Assert.Equal(0m, onlyExpired.ActualAmount);
            Assert.Null(onlyExpired.CompanyAmount);
        }

        [Fact]
        public void ResolveCostStatuses_DefaultsToAllFourAndRejectsUnknown()
        {
            Assert.Equal(ProjectConst.STATUSES, DashboardDomainService.ResolveCostStatuses(null));
            Assert.Equal([ProjectConst.EXPIRED], DashboardDomainService.ResolveCostStatuses([ProjectConst.EXPIRED, ProjectConst.EXPIRED]));

            Assert.Throws<UserFriendlyException>(() => DashboardDomainService.ResolveCostStatuses([1]));
        }

        [Fact]
        public void EnsureCostRole_AcceptsDataOrQaAndRequiresRoleWhenAsked()
        {
            DashboardDomainService.EnsureCostRole(null, false);
            DashboardDomainService.EnsureCostRole(RoleConstants.ROLE_QA, true);

            Assert.Throws<UserFriendlyException>(() => DashboardDomainService.EnsureCostRole(null, true));
            Assert.Throws<UserFriendlyException>(() => DashboardDomainService.EnsureCostRole(RoleConstants.ROLE_LEADER, false));
        }

        [Fact]
        public void CalculateAveragePerDay_DividesByCalendarDaysOfPeriod()
        {
            Assert.Equal(261.4m, DashboardDomainService.CalculateAveragePerDay(7842, 30));
            Assert.Equal(0m, DashboardDomainService.CalculateAveragePerDay(0, 7));
            Assert.Equal(0m, DashboardDomainService.CalculateAveragePerDay(10, 0));
        }
    }
}
