using System.Globalization;
using ClosedXML.Excel;
using sh.be.applications.Base.Dtos.DataReader;
using sh.be.applications.Base.Interfaces.External.DataReader;
using sh.be.infrastructure.external.DataReader.Base;
using sh.be.shared.Constants.DataReader;

namespace sh.be.infrastructure.external.DataReader.Implements
{
    public class ExcelExternal : IExcelExternal
    {
        public ExportFileDto CreateTemplate(string templateName, IReadOnlyList<string> headers)
        {
            return CreateWorkbook(ExcelNaming.ToFileName(templateName, SpreadsheetConst.EXCEL_TEMPLATE_FILE_SUFFIX), workbook => AddWorksheet(workbook, templateName, headers, []));
        }

        public ExportFileDto CreateMultiSheetTemplate(string templateName, IReadOnlyList<ExcelSheetTemplateDto> sheets)
        {
            return CreateWorkbook(ExcelNaming.ToFileName(templateName, SpreadsheetConst.EXCEL_TEMPLATE_FILE_SUFFIX), workbook =>
            {
                foreach (var sheet in sheets)
                {
                    AddWorksheet(workbook, sheet.SheetName, sheet.Headers, []);
                }
            });
        }

        public ExportFileDto CreateTable(string fileName, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows,
            IReadOnlyList<int>? numberColumnIndexes = null)
        {
            return CreateWorkbook(ExcelNaming.ToFileName(fileName), workbook => AddWorksheet(workbook, sheetName, headers, rows, numberColumnIndexes: numberColumnIndexes));
        }

        public ExportFileDto CreateMultiSheetTable(string fileName, IReadOnlyList<ExcelTableDto> sheets)
        {
            return CreateWorkbook(ExcelNaming.ToFileName(fileName), workbook => AddTables(workbook, sheets));
        }

        public void WriteMultiSheetTable(Stream destination, IReadOnlyList<ExcelTableDto> sheets)
        {
            using var workbook = new XLWorkbook();
            AddTables(workbook, sheets);
            workbook.SaveAs(destination);
        }

        private static void AddTables(XLWorkbook workbook, IReadOnlyList<ExcelTableDto> sheets)
        {
            foreach (var sheet in sheets)
            {
                AddWorksheet(workbook, sheet.SheetName, sheet.Headers, sheet.Rows, sheet.RightAlignedColumnIndexes);
            }
        }

        private static ExportFileDto CreateWorkbook(string fileName, Action<XLWorkbook> addWorksheets)
        {
            using var workbook = new XLWorkbook();
            addWorksheets(workbook);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return new ExportFileDto
            {
                FileName = fileName,
                ContentType = ExcelNaming.ContentType,
                Content = stream.ToArray(),
            };
        }

        private static void AddWorksheet(XLWorkbook workbook, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows,
            IReadOnlyList<int>? rightAlignedColumnIndexes = null, IReadOnlyList<int>? numberColumnIndexes = null)
        {
            var worksheet = workbook.Worksheets.Add(ExcelNaming.ToSheetName(sheetName));
            var numberColumns = (numberColumnIndexes ?? []).ToHashSet();

            for (var columnIndex = 0; columnIndex < headers.Count; columnIndex++)
            {
                worksheet.Cell(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX, columnIndex + 1).SetValue(headers[columnIndex]);
            }

            var rowIndex = SpreadsheetConst.EXCEL_HEADER_ROW_INDEX;
            foreach (var row in rows)
            {
                rowIndex++;
                for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
                {
                    var cell = worksheet.Cell(rowIndex, columnIndex + 1);
                    // Ô cột số đọc được thành số thì ghi số để Excel cộng được; ô có phần lẻ hiện đủ lẻ, không làm tròn khi hiển thị
                    if (numberColumns.Contains(columnIndex)
                        && decimal.TryParse(row[columnIndex], NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                    {
                        cell.SetValue(number);
                        cell.Style.NumberFormat.Format = number == decimal.Truncate(number)
                            ? SpreadsheetConst.EXCEL_NUMBER_FORMAT
                            : SpreadsheetConst.EXCEL_DECIMAL_NUMBER_FORMAT;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        continue;
                    }
                    cell.SetValue(row[columnIndex]);
                }
            }

            foreach (var columnIndex in rightAlignedColumnIndexes ?? [])
            {
                worksheet.Column(columnIndex + 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            worksheet.Row(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX).Style.Font.Bold = true;
            worksheet.SheetView.FreezeRows(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX);
            worksheet.Columns(1, headers.Count).AdjustToContents(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX, Math.Min(rowIndex, SpreadsheetConst.EXCEL_HEADER_ROW_INDEX + SpreadsheetConst.EXCEL_ADJUST_WIDTH_ROW_COUNT),
                SpreadsheetConst.EXCEL_MIN_COLUMN_WIDTH, SpreadsheetConst.EXCEL_MAX_COLUMN_WIDTH);
        }
    }
}
