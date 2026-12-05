using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;

namespace sh.be.tests.Operation
{
    public class AssignmentDomainServiceTests
    {
        private const string Assignee = "B";
        private const string OtherHolder = "A";

        private static AssignmentSubmissionRow Row(int submissionId, int statusCheck, string? dataHolderUserId, int statusQa = SubmissionConst.QA_NOT_REVIEWED) =>
            new(submissionId, "H1", "HS1", statusCheck, statusQa, dataHolderUserId, null);

        private static AssignmentPlan Plan(params AssignmentSubmissionRow[] rows) => PlanFor(true, rows);

        private static AssignmentPlan PlanFor(bool isQaEnabled, params AssignmentSubmissionRow[] rows) =>
            AssignmentDomainService.BuildDataPlan(Assignee, [new AssignmentNode("H1", "HS1")], [], [.. rows], [], isQaEnabled);

        [Fact]
        public void BuildDataPlan_GivesFreeRowsAndKeepsCheckedOrReturnedRowsWithOtherHolder()
        {
            var plan = Plan(
                Row(1, SubmissionConst.NOT_CHECKED, null),
                Row(2, SubmissionConst.NOT_CHECKED, Assignee),
                Row(3, SubmissionConst.CHECKED, OtherHolder),
                Row(4, SubmissionConst.RETURNED, OtherHolder));

            Assert.Equal([1], plan.NewSubmissionIds);
            Assert.Equal(1, plan.AlreadyHeldDocuments);
            Assert.Equal(0, plan.ConflictDocuments);
            Assert.Empty(plan.Conflicts);
            Assert.Equal(2, plan.KeptByHolderDocuments);
            Assert.Empty(AssignmentDomainService.ResolveBlockErrors(plan));
        }

        [Fact]
        public void BuildDataPlan_BlocksWhenOtherHolderStillHasUncheckedRows()
        {
            var plan = Plan(
                Row(1, SubmissionConst.NOT_CHECKED, null),
                Row(2, SubmissionConst.NOT_CHECKED, OtherHolder),
                Row(3, SubmissionConst.CHECKED, OtherHolder));

            Assert.Equal(1, plan.ConflictDocuments);
            Assert.Equal(1, Assert.Single(plan.Conflicts).DocumentCount);
            Assert.Equal(1, plan.KeptByHolderDocuments);
            Assert.Contains(AssignmentDomainService.ResolveBlockErrors(plan), error => error.ErrorCode == ErrorCodes.OperationErrorAssignmentConflict);
        }

        [Fact]
        public void BuildDataPlan_ReportsNothingToAssignWhenOnlyCheckedRowsOfOtherHolderRemain()
        {
            var plan = Plan(Row(1, SubmissionConst.CHECKED, OtherHolder), Row(2, SubmissionConst.RETURNED, OtherHolder));

            Assert.Empty(plan.NewSubmissionIds);
            Assert.Equal(0, plan.ConflictDocuments);
            Assert.Equal(ErrorCodes.OperationErrorNothingToAssign, Assert.Single(AssignmentDomainService.ResolveBlockErrors(plan)).ErrorCode);
        }

        [Theory]
        [InlineData(true, SubmissionConst.CHECKED, SubmissionConst.QA_PASSED, true)]
        [InlineData(true, SubmissionConst.CHECKED, SubmissionConst.QA_NOT_REVIEWED, false)]
        [InlineData(true, SubmissionConst.RETURNED, SubmissionConst.QA_FAILED, false)]
        [InlineData(false, SubmissionConst.CHECKED, SubmissionConst.QA_NOT_REVIEWED, true)]
        [InlineData(false, SubmissionConst.NOT_CHECKED, SubmissionConst.QA_NOT_REVIEWED, false)]
        public void IsDataDone_FollowsQaSettingOfProject(bool isQaEnabled, int statusCheck, int statusQa, bool expected)
        {
            Assert.Equal(expected, AssignmentDomainService.IsDataDone(statusCheck, statusQa, isQaEnabled));
        }

        [Fact]
        public void BuildDataPlan_QaProjectSkipsFreeQaPassedRowsButKeepsWaitingQaAndPoolRows()
        {
            var plan = PlanFor(true,
                Row(1, SubmissionConst.CHECKED, null, SubmissionConst.QA_PASSED),
                Row(2, SubmissionConst.NOT_CHECKED, null),
                Row(3, SubmissionConst.CHECKED, null),
                Row(4, SubmissionConst.RETURNED, null, SubmissionConst.QA_FAILED),
                Row(5, SubmissionConst.CHECKED, OtherHolder, SubmissionConst.QA_PASSED));

            Assert.Equal([2, 3, 4], plan.NewSubmissionIds);
            Assert.Equal(1, plan.DoneDocuments);
            Assert.Equal(1, plan.KeptByHolderDocuments);
            Assert.Equal(5, plan.TotalDocuments);
            Assert.Empty(AssignmentDomainService.ResolveBlockErrors(plan));
        }

        [Fact]
        public void BuildDataPlan_NoQaProjectSkipsFreeCheckedRows()
        {
            var plan = PlanFor(false, Row(1, SubmissionConst.CHECKED, null), Row(2, SubmissionConst.NOT_CHECKED, null));

            Assert.Equal([2], plan.NewSubmissionIds);
            Assert.Equal(1, plan.DoneDocuments);
        }

        [Fact]
        public void BuildDataPlan_ReportsNothingToAssignWhenOnlyDoneRowsRemain()
        {
            var plan = PlanFor(true,
                Row(1, SubmissionConst.CHECKED, null, SubmissionConst.QA_PASSED),
                Row(2, SubmissionConst.CHECKED, OtherHolder, SubmissionConst.QA_PASSED));

            Assert.Empty(plan.NewSubmissionIds);
            Assert.Equal(1, plan.DoneDocuments);
            Assert.Equal(ErrorCodes.OperationErrorNothingToAssign, Assert.Single(AssignmentDomainService.ResolveBlockErrors(plan)).ErrorCode);
        }
    }
}
