using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Operation;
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

        private static readonly DateTime DayStart = new(2026, 12, 14);

        // 4 hộp, 14 hồ sơ, 1.000 văn bản; Id tăng theo đúng thứ tự Hộp → Hồ sơ của pool
        private static readonly (string Box, string Profile, int Documents)[] SampleProfiles =
        [
            ("H01", "HS-01", 120), ("H01", "HS-02", 95), ("H01", "HS-03", 60), ("H01", "HS-04", 40),
            ("H02", "HS-05", 150), ("H02", "HS-06", 80), ("H02", "HS-07", 75),
            ("H03", "HS-08", 110), ("H03", "HS-09", 65), ("H03", "HS-10", 30), ("H03", "HS-11", 20),
            ("H04", "HS-12", 90), ("H04", "HS-13", 45), ("H04", "HS-14", 20),
        ];

        private static List<AssignmentSubmissionRow> ProfileRows(params (string Box, string Profile, int Documents)[] profiles)
        {
            List<AssignmentSubmissionRow> rows = [];
            foreach (var (box, profile, documents) in profiles)
            {
                for (var index = 0; index < documents; index++)
                {
                    rows.Add(new(rows.Count + 1, box, profile, SubmissionConst.NOT_CHECKED, SubmissionConst.QA_NOT_REVIEWED, null, null));
                }
            }
            return rows;
        }

        private static BulkAssignmentPool DataPool(List<AssignmentSubmissionRow> rows) =>
            new() { Role = RoleConstants.ROLE_DATA, CandidateRows = rows, CanUseBox = true, CanUseProfile = true };

        // Năng suất dựng tay, nguồn SELF; tồn tính ra ngày bằng tồn / năng suất
        private static Dictionary<string, AssigneeSpeed> SelfSpeeds((string UserId, double PerDay, int Backlog)[] people) =>
            people.ToDictionary(person => person.UserId,
                person => new AssigneeSpeed(person.UserId, person.PerDay, AssignmentConst.SPEED_SOURCE_SELF, person.Backlog / person.PerDay));

        private static BulkAssignmentPlan ByProgress(List<AssignmentSubmissionRow> rows, HashSet<(int SubmissionId, string UserId)> previousHolderKeys,
            params (string UserId, double PerDay, int Backlog)[] people) =>
            AssignmentDomainService.BuildBulkPlan(DataPool(rows), AssignmentConst.BULK_UNIT_PROFILE, AssignmentConst.BULK_MODE_BY_PROGRESS,
                people.Select(person => new BulkAssignee(person.UserId, null)).ToList(), [], SelfSpeeds(people), previousHolderKeys);

        private static List<string> ProfilesOf(BulkAssignmentPlan plan, string userId) =>
            plan.Persons.Single(person => person.UserId == userId).Rows.Select(row => row.ProfileRange).Distinct().ToList();

        private static int[] DocumentCounts(BulkAssignmentPlan plan) => plan.Persons.Select(person => person.Rows.Count).ToArray();

        private static List<ProductivityDayRow> DaysBefore(string userId, params int[] documentsPerDay) =>
            documentsPerDay.Select((documents, index) => new ProductivityDayRow(userId, DayStart.AddDays(index - documentsPerDay.Length), documents)).ToList();

        [Fact]
        public void BuildBulkPlan_ByProgress_GivesFasterPeopleMoreAndKeepsSameBoxWhenFinishIsNear()
        {
            var plan = ByProgress(ProfileRows(SampleProfiles), [], ("an", 120, 100), ("binh", 80, 0), ("cuong", 50, 50));

            Assert.Equal(new[] { 445, 380, 175 }, DocumentCounts(plan));
            Assert.Equal(0, plan.UnassignedDocuments);
            // HS-13 và HS-14: an xong sớm hơn chưa tới 0,2 ngày nên về binh, người đã giữ HS-12 cùng hộp H04
            Assert.Contains("HS-13", ProfilesOf(plan, "binh"));
            Assert.Contains("HS-14", ProfilesOf(plan, "binh"));
            Assert.Contains("HS-02", ProfilesOf(plan, "cuong"));
            Assert.All(plan.Persons, person => Assert.Equal(AssignmentConst.SPEED_SOURCE_SELF, person.Speed!.Source));
        }

        [Fact]
        public void BuildBulkPlan_ByProgress_IsDeterministicAndBreaksTiesByPoolOrder()
        {
            var first = ByProgress(ProfileRows(SampleProfiles), [], ("an", 120, 100), ("binh", 80, 0), ("cuong", 50, 50));
            var second = ByProgress(ProfileRows(SampleProfiles), [], ("an", 120, 100), ("binh", 80, 0), ("cuong", 50, 50));
            Assert.Equal(first.PreviewToken, second.PreviewToken);

            // Hai hồ sơ cùng cỡ, hai người như nhau: hồ sơ đứng trước trong pool về người đứng trước, không xáo ngẫu nhiên
            var original = ByProgress(ProfileRows(("H01", "HS-A", 10), ("H02", "HS-B", 10)), [], ("an", 10, 0), ("binh", 10, 0));
            var swapped = ByProgress(ProfileRows(("H02", "HS-B", 10), ("H01", "HS-A", 10)), [], ("an", 10, 0), ("binh", 10, 0));
            Assert.Equal(["HS-A"], ProfilesOf(original, "an"));
            Assert.Equal(["HS-B"], ProfilesOf(swapped, "an"));
        }

        [Fact]
        public void BuildBulkPlan_ByProgress_GivesOversizedUnitToEmptyPersonAndLeavesUnitWithoutRoomUnassigned()
        {
            var cap = AssignmentConst.DATA_TICKET_MAX_DOCUMENTS;

            var oversized = ByProgress(ProfileRows(("H01", "HS-01", cap + 1)), [], ("an", 100, 0), ("binh", 100, 0));
            Assert.Equal(new[] { cap + 1, 0 }, DocumentCounts(oversized));
            Assert.True(oversized.Persons[0].OverLimit);
            Assert.Contains(AssignmentDomainService.ResolveBulkBlockErrors(oversized), error => error.ErrorCode == ErrorCodes.OperationErrorTicketTooLarge);

            var full = ByProgress(ProfileRows(("H01", "HS-01", cap), ("H01", "HS-02", cap), ("H01", "HS-03", cap)), [], ("an", 100, 0), ("binh", 100, 0));
            Assert.Equal(cap, full.UnassignedDocuments);
            Assert.DoesNotContain(full.Persons, person => person.OverLimit);
            Assert.Empty(AssignmentDomainService.ResolveBulkBlockErrors(full));
        }

        [Fact]
        public void BuildBulkPlan_ByProgress_AvoidsPreviousCheckerUnlessNoOneElse()
        {
            var rows = ProfileRows(("H01", "HS-01", 5));
            rows[0] = rows[0] with { StatusCheck = SubmissionConst.RETURNED };
            HashSet<(int SubmissionId, string UserId)> previousHolderKeys = [(rows[0].SubmissionId, "an")];

            // an nhanh hơn nhiều, vẫn không nhận lại hồ sơ có văn bản về pool mà an từng kiểm
            var plan = ByProgress(rows, previousHolderKeys, ("an", 100, 0), ("binh", 10, 0));
            Assert.Equal(new[] { 0, 5 }, DocumentCounts(plan));

            var onlyPrevious = ByProgress(rows, previousHolderKeys, ("an", 100, 0));
            Assert.Equal(new[] { 5 }, DocumentCounts(onlyPrevious));
        }

        [Fact]
        public void ResolveSpeeds_UsesEwmaWithZeroForDaysWithoutChecks()
        {
            // Ngày thứ 3 và thứ 7 không có lượt kiểm nên không có dòng, vẫn tính là 0
            var days = DaysBefore("an", 55, 60, 0, 52, 58, 30, 0, 50, 48, 55).Where(day => day.Documents > 0).ToList();

            var speed = AssignmentDomainService.ResolveSpeeds(["an"], DayStart, days, [])["an"];

            Assert.Equal(44.1, speed.DocumentsPerDay, 0.05);
            Assert.Equal(AssignmentConst.SPEED_SOURCE_SELF, speed.Source);
        }

        [Fact]
        public void ResolveSpeeds_FallsBackToGroupMedianThenToEqualSpeeds()
        {
            List<ProductivityDayRow> days = [.. DaysBefore("an", 120, 120, 120), .. DaysBefore("binh", 80, 80, 80), .. DaysBefore("dung", 100, 100)];

            var speeds = AssignmentDomainService.ResolveSpeeds(["an", "binh", "cuong", "dung"], DayStart, days, []);

            Assert.Equal(120, speeds["an"].DocumentsPerDay, 0.001);
            Assert.Equal(AssignmentConst.SPEED_SOURCE_GROUP_MEDIAN, speeds["cuong"].Source);
            Assert.Equal(100, speeds["cuong"].DocumentsPerDay, 0.001);
            // Chuỗi mới 2 ngày chưa đủ tối thiểu nên cũng dùng trung vị của nhóm
            Assert.Equal(AssignmentConst.SPEED_SOURCE_GROUP_MEDIAN, speeds["dung"].Source);

            var unknown = AssignmentDomainService.ResolveSpeeds(["an", "binh"], DayStart, [], []);
            Assert.All(unknown.Values, speed =>
            {
                Assert.Equal(AssignmentConst.SPEED_SOURCE_NONE, speed.Source);
                Assert.Equal(AssignmentConst.PRODUCTIVITY_UNKNOWN_DOCUMENTS_PER_DAY, speed.DocumentsPerDay);
            });
        }

        [Fact]
        public void ResolveSpeeds_ConvertsBacklogToDaysAndBacklogReducesNewDocuments()
        {
            var speeds = AssignmentDomainService.ResolveSpeeds(["an"], DayStart, DaysBefore("an", 120, 120, 120), [new DataBacklogRow("an", 240)]);
            Assert.Equal(2, speeds["an"].BacklogDays, 0.001);

            var idle = ByProgress(ProfileRows(SampleProfiles), [], ("an", 120, 0), ("binh", 80, 0), ("cuong", 50, 50));
            var busy = ByProgress(ProfileRows(SampleProfiles), [], ("an", 120, 240), ("binh", 80, 0), ("cuong", 50, 50));
            Assert.True(busy.Persons[0].Rows.Count < idle.Persons[0].Rows.Count);
        }

        [Fact]
        public void BuildBulkPlan_EvenIgnoresSpeedsButStillAttachesThem()
        {
            var rows = ProfileRows(SampleProfiles);
            (string UserId, double PerDay, int Backlog)[] people = [("an", 120, 100), ("binh", 80, 0), ("cuong", 50, 50)];
            var assignees = people.Select(person => new BulkAssignee(person.UserId, null)).ToList();

            var withoutSpeeds = AssignmentDomainService.BuildBulkPlan(DataPool(rows), AssignmentConst.BULK_UNIT_PROFILE, AssignmentConst.BULK_MODE_EVEN, assignees, []);
            var withSpeeds = AssignmentDomainService.BuildBulkPlan(DataPool(rows), AssignmentConst.BULK_UNIT_PROFILE, AssignmentConst.BULK_MODE_EVEN, assignees, [],
                SelfSpeeds(people), []);

            Assert.Equal(withoutSpeeds.PreviewToken, withSpeeds.PreviewToken);
            Assert.Equal(DocumentCounts(withoutSpeeds), DocumentCounts(withSpeeds));
            Assert.All(withoutSpeeds.Persons, person => Assert.Null(person.Speed));
            Assert.All(withSpeeds.Persons, person => Assert.NotNull(person.Speed));
        }
    }
}
