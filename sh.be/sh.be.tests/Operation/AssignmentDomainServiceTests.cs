using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;

namespace sh.be.tests.Operation
{
    public class AssignmentDomainServiceTests
    {
        private const string Assignee = "B";
        private const string OtherHolder = "A";

        private static AssignmentSubmissionRow Row(int submissionId, int statusCheck, string? dataHolderUserId) =>
            new(submissionId, "H1", "HS1", statusCheck, SubmissionConst.QA_NOT_REVIEWED, dataHolderUserId, null);

        private static AssignmentPlan Plan(params AssignmentSubmissionRow[] rows) =>
            AssignmentDomainService.BuildDataPlan(Assignee, [new AssignmentNode("H1", "HS1")], [], [.. rows], []);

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
    }
}
