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

        // "Hồ sơ 1" dựng sẵn (ồ = U+1ED3, ơ = U+01A1) và tổ hợp (o + mũ U+0302 + huyền U+0300, o + móc U+031B)
        private const string ProfileComposed = "H\u1ED3 s\u01A1 1";
        private const string ProfileDecomposed = "Ho\u0302\u0300 so\u031B 1";

        [Fact]
        public void ToNodeKey_TreatsComposedAndDecomposedVietnameseAsSameNode()
        {
            var composed = AssignmentDomainService.ToNodeKey("H-NFD", ProfileComposed);

            Assert.NotEqual(ProfileComposed, ProfileDecomposed);
            Assert.Equal(composed, AssignmentDomainService.ToNodeKey("H-NFD", ProfileDecomposed));
            Assert.Equal(composed, AssignmentDomainService.ToNodeKey(" h-nfd ", " " + ProfileDecomposed.ToLowerInvariant() + " "));
            Assert.NotEqual(AssignmentDomainService.ToNodeKey("HS1", "A"), AssignmentDomainService.ToNodeKey("HS2", "A"));
        }

        [Fact]
        public void ToMatchKey_KeepsDifferentAccentsAndDApart()
        {
            Assert.NotEqual(AssignmentDomainService.ToMatchKey(ProfileComposed), AssignmentDomainService.ToMatchKey("Ho so 1"));
            Assert.NotEqual(AssignmentDomainService.ToMatchKey("\u0110\u1EE3t 1"), AssignmentDomainService.ToMatchKey("Dot 1"));
        }

        [Fact]
        public void NormalizeItems_MergesUnicodeFormsAndDropsProfilesOfWholeBox()
        {
            var items = AssignmentDomainService.NormalizeItems([
                new AssignmentItem("H-NFD", ProfileComposed),
                new AssignmentItem("H-NFD", ProfileDecomposed),
                new AssignmentItem("H\u1ED9p A", null),
                new AssignmentItem("Ho\u0323\u0302p A", "HS1"),
            ]);

            Assert.Equal(2, items.Count);
            Assert.Equal(new AssignmentItem("H-NFD", ProfileComposed), items[0]);
            Assert.Equal(new AssignmentItem("H\u1ED9p A", null), items[1]);
        }

        [Fact]
        public void IsItemNode_MatchesUnicodeFormsWholeBoxAndOnlySameBox()
        {
            var item = new AssignmentItem("H-NFD", ProfileComposed);

            Assert.True(AssignmentDomainService.IsItemNode("H-NFD", ProfileDecomposed, item));
            Assert.True(AssignmentDomainService.IsItemNode("h-nfd", "HS9", new AssignmentItem("H-NFD", null)));
            Assert.False(AssignmentDomainService.IsItemNode("H10", ProfileDecomposed, item));
            Assert.False(AssignmentDomainService.IsItemNode("H-NFD", "Ho so 1", item));
            Assert.False(AssignmentDomainService.IsItemNode("H-NFD", null, item));
        }
    }
}
