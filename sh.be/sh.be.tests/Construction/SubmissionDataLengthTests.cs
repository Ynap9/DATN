using sh.be.domain.Base.Models;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.tests.Construction
{
    public class SubmissionDataLengthTests
    {
        private const int FieldId = 7;
        private const int FileNameColumn = 0;
        private const int ValueColumn = 1;
        private static readonly DateTime Now = new(2026, 12, 10, 9, 0, 0);
        private static readonly string MaxValue = new('a', SubmissionConst.FIELD_DATA_MAX_LENGTH);
        private static readonly string TooLongValue = new('a', SubmissionConst.FIELD_DATA_MAX_LENGTH + 1);
        private static readonly SubmissionImportColumns Columns = new(FileNameColumn, null, null, null);

        private static SubmissionData NewData(string data)
        {
            return SubmissionData.Create(1, 2, 3, FieldId, data, 1, null, "admin", Now);
        }

        [Fact]
        public void Create_AcceptsValueAtMaxLength()
        {
            Assert.Equal(SubmissionConst.FIELD_DATA_MAX_LENGTH, NewData(MaxValue).Data.Length);
        }

        [Fact]
        public void Create_RejectsTooLongValue()
        {
            var exception = Assert.Throws<UserFriendlyException>(() => NewData(TooLongValue));

            Assert.Equal(ErrorCodes.ConstructionErrorSubmissionDataTooLong, exception.ErrorCode);
        }

        [Fact]
        public void ChangeData_RejectsTooLongValueAndKeepsOldValue()
        {
            var data = NewData("cũ");

            var exception = Assert.Throws<UserFriendlyException>(() => data.ChangeData(TooLongValue, "admin", Now));

            Assert.Equal(ErrorCodes.ConstructionErrorSubmissionDataTooLong, exception.ErrorCode);
            Assert.Equal("cũ", data.Data);
        }

        [Fact]
        public void ChangeData_CountsLengthAfterTrimming()
        {
            var data = NewData("cũ");

            Assert.True(data.ChangeData($"  {MaxValue}  ", "admin", Now));
            Assert.Equal(MaxValue, data.Data);
        }

        [Fact]
        public void OverwriteAndFillIfBlank_RejectTooLongValue()
        {
            Assert.Throws<UserFriendlyException>(() => NewData("cũ").Overwrite(TooLongValue, "admin", Now));
            Assert.Throws<UserFriendlyException>(() => NewData(String.Empty).FillIfBlank(TooLongValue, "B2", "admin", Now));
        }

        [Fact]
        public void EnsureCellsWithinLength_ReportsTooLongCellAddresses()
        {
            var table = new SheetTable(["Tên file", "Trích yếu"],
            [
                new SheetRow(2, ["vb1.pdf", "ngắn"]),
                new SheetRow(3, ["vb2.pdf", TooLongValue]),
                new SheetRow(4, [String.Empty, TooLongValue]),
            ]);

            var exception = Assert.Throws<UserFriendlyException>(() => SubmissionImportDomainService.EnsureCellsWithinLength(table, Columns, [ValueColumn]));

            Assert.Equal(ErrorCodes.ConstructionErrorSubmissionDataTooLong, exception.ErrorCode);
            Assert.Contains(SubmissionImportDomainService.BuildSheetCellAddress(ValueColumn, 3), exception.Message);
            Assert.DoesNotContain(SubmissionImportDomainService.BuildSheetCellAddress(ValueColumn, 4), exception.Message);
        }

        [Fact]
        public void EnsureCellsWithinLength_ShowsLimitedCellsAndHiddenCount()
        {
            var extraCount = 3;
            var rows = Enumerable.Range(2, SubmissionConst.FIELD_DATA_TOO_LONG_CELLS_SHOWN + extraCount)
                .Select(rowNumber => new SheetRow(rowNumber, [$"vb{rowNumber}.pdf", TooLongValue]))
                .ToList();

            var exception = Assert.Throws<UserFriendlyException>(() =>
                SubmissionImportDomainService.EnsureCellsWithinLength(new SheetTable(["Tên file", "Trích yếu"], rows), Columns, [ValueColumn]));

            Assert.EndsWith($"và {extraCount} ô khác", exception.Message);
        }

        [Fact]
        public void EnsureCellsWithinLength_AllowsValuesAtMaxLength()
        {
            var table = new SheetTable(["Tên file", "Trích yếu"], [new SheetRow(2, ["vb1.pdf", $" {MaxValue} "])]);

            SubmissionImportDomainService.EnsureCellsWithinLength(table, Columns, [ValueColumn]);
        }
    }
}
