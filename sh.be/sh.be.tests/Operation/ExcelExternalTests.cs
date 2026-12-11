using ClosedXML.Excel;
using sh.be.infrastructure.external.DataReader.Implements;
using sh.be.shared.Constants.DataReader;

namespace sh.be.tests.Operation
{
    public class ExcelExternalTests
    {
        private static readonly List<string> Headers = ["STT", "Họ tên", "Khối lượng", "Lượt đạt", "Thành tiền"];

        private static readonly List<IReadOnlyList<string>> Rows =
        [
            new List<string> { "1", "Nguyễn A", "1200", "", "1500000" },
            new List<string> { "2", "Trần B", "80", "5", "150.75" },
            new List<string> { "Tổng", "", "Data: 1200, QA: 80", "", "1500150.75" },
        ];

        private static IXLWorksheet Open(int[]? numberColumnIndexes)
        {
            var file = new ExcelExternal().CreateTable("TienCong", "Tiền công", Headers, Rows, numberColumnIndexes);
            return new XLWorkbook(new MemoryStream(file.Content)).Worksheet(1);
        }

        [Fact]
        public void CreateTable_NumberColumnsWriteNumbersKeepTextAndBlankCells()
        {
            var sheet = Open([0, 2, 3, 4]);

            Assert.Equal(XLDataType.Text, sheet.Cell(1, 1).DataType);
            Assert.Equal(XLDataType.Number, sheet.Cell(2, 1).DataType);
            Assert.Equal(1200d, sheet.Cell(2, 3).GetDouble());
            Assert.Equal(SpreadsheetConst.EXCEL_NUMBER_FORMAT, sheet.Cell(2, 5).Style.NumberFormat.Format);
            Assert.Equal(XLAlignmentHorizontalValues.Right, sheet.Cell(2, 5).Style.Alignment.Horizontal);
            Assert.True(sheet.Cell(2, 4).IsEmpty());
            Assert.Equal(XLDataType.Text, sheet.Cell(2, 2).DataType);
            Assert.Equal(XLDataType.Text, sheet.Cell(4, 1).DataType);
            Assert.Equal("Data: 1200, QA: 80", sheet.Cell(4, 3).GetString());
            Assert.Equal(XLDataType.Text, sheet.Cell(4, 3).DataType);
        }

        [Fact]
        public void CreateTable_FractionalMoneyKeepsFullValueAndShowsDecimals()
        {
            var sheet = Open([4]);

            Assert.Equal(150.75m, (decimal)sheet.Cell(3, 5).GetDouble());
            Assert.Equal(SpreadsheetConst.EXCEL_DECIMAL_NUMBER_FORMAT, sheet.Cell(3, 5).Style.NumberFormat.Format);
            Assert.Equal(1500150.75m, (decimal)sheet.Cell(4, 5).GetDouble());
        }

        [Fact]
        public void CreateTable_WithoutNumberColumnsWritesEveryCellAsText()
        {
            var sheet = Open(null);

            Assert.Equal(XLDataType.Text, sheet.Cell(2, 1).DataType);
            Assert.Equal(XLDataType.Text, sheet.Cell(2, 3).DataType);
            Assert.Equal(XLDataType.Text, sheet.Cell(3, 5).DataType);
            Assert.Equal("150.75", sheet.Cell(3, 5).GetString());
        }
    }
}
