using sh.be.domain.Base.Models;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.shared.Constants.Construction;

namespace sh.be.tests.Construction
{
    // Import chỉ đổi dữ liệu ô, trạng thái văn bản không đổi; văn bản đã kiểm bị đổi ô để lại vết trong audit
    public class ImportKeepsStatusTests
    {
        private const int FieldId = 7;
        private static readonly DateTime Now = new(2026, 12, 11, 9, 0, 0);
        private static readonly SubmissionImportColumns Columns = new(0, null, null, null);

        private static ProjectDocumentTypeDocumentField Mapping() =>
            ProjectDocumentTypeDocumentField.Create(2, 3, FieldId, "Trích yếu", 1, false, "admin", Now);

        private static ExistingSubmissionSnapshot Snapshot(int id, string fileName, int statusCheck, int statusQa) =>
            new(id, fileName, String.Empty, String.Empty, statusCheck, statusQa);

        private static SubmissionData Data(int submissionId, string value) =>
            SubmissionData.Create(submissionId, 2, 3, FieldId, value, 1, null, "admin", Now);

        [Fact]
        public void BuildOverwritePlan_KeepsQaPassedSubmissionInChangedChecked()
        {
            var table = new SheetTable(["Tên file", "Trích yếu"], [new SheetRow(2, ["a.pdf", "mới"]), new SheetRow(3, ["b.pdf", "mới"])]);
            var snapshots = new List<ExistingSubmissionSnapshot>
            {
                Snapshot(1, "a.pdf", SubmissionConst.CHECKED, SubmissionConst.QA_PASSED),
                Snapshot(2, "b.pdf", SubmissionConst.CHECKED, SubmissionConst.QA_NOT_REVIEWED),
            };
            var datas = new List<SubmissionData> { Data(1, "cũ"), Data(2, "cũ") };

            var plan = SubmissionImportDomainService.BuildOverwritePlan(table, Columns, 1, Mapping(), snapshots, datas, true, "admin", Now);

            Assert.Equal(2, plan.ChangedDataCount);
            Assert.Equal([1, 2], plan.ChangedCheckedSubmissions.Select(submission => submission.Id).ToList());
            Assert.Equal(SubmissionConst.QA_PASSED, plan.ChangedCheckedSubmissions[0].OldStatusQa);
            Assert.All(datas, data => Assert.Equal("mới", data.Data));
        }

        [Fact]
        public void BuildChangedCheckedAudit_ReportsTotalAndListWithoutReQaCount()
        {
            List<ChangedCheckedSubmission> changed =
            [
                new(1, "a.pdf", 2, SubmissionConst.QA_PASSED),
                new(2, "b.pdf", 1, SubmissionConst.QA_NOT_REVIEWED),
            ];

            var audit = SubmissionImportDomainService.BuildChangedCheckedAudit(changed);

            Assert.Equal(2, audit.ChangedCheckedTotal);
            Assert.Equal(changed, audit.ChangedChecked);
            Assert.DoesNotContain(typeof(ChangedCheckedAudit).GetProperties(), property => property.Name == "ReQaCount");
        }

        [Fact]
        public void BuildBlankPlan_FillsBlankCellOfQaPassedSubmissionAndRecordsIt()
        {
            var table = new SheetTable(["Tên file", "Trích yếu"], [new SheetRow(2, ["a.pdf", "điền"])]);
            var snapshots = new List<ExistingSubmissionSnapshot> { Snapshot(1, "a.pdf", SubmissionConst.CHECKED, SubmissionConst.QA_PASSED) };
            var datas = new List<SubmissionData> { Data(1, String.Empty) };

            var plan = SubmissionImportDomainService.BuildBlankPlan(table, Columns, [new MappedImportColumn(FieldId, 1, 1)], snapshots, datas, 2, 3, "admin", Now);

            Assert.Equal(1, plan.ChangedDataCount);
            Assert.Single(plan.ChangedCheckedSubmissions);
            Assert.Equal(SubmissionConst.QA_PASSED, plan.ChangedCheckedSubmissions[0].OldStatusQa);
        }
    }
}
