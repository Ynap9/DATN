using ClosedXML.Excel;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.shared.Constants.DataReader;
using System.Text.RegularExpressions;

namespace kho.be.infrastructure.external.DataReader.Implements
{
    public class ExcelExternal : IExcelExternal
    {
        // Ký tự Excel cấm trong tên sheet
        private static readonly Regex InvalidSheetNameCharsRegex = new(@"[\[\]:*?/\\]", RegexOptions.Compiled);

        // File mẫu nhiều sheet, mỗi sheet chỉ có dòng tiêu đề in đậm, cố định dòng đầu
        public ExportFileDto CreateMultiSheetTemplate(string templateName, IReadOnlyList<ExcelSheetTemplateDto> sheets)
        {
            using var workbook = new XLWorkbook();
            foreach (var sheet in sheets)
            {
                var worksheet = workbook.Worksheets.Add(ToSheetName(sheet.SheetName));
                for (var columnIndex = 0; columnIndex < sheet.Headers.Count; columnIndex++)
                {
                    worksheet.Cell(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX, columnIndex + 1).SetValue(sheet.Headers[columnIndex]);
                }
                worksheet.Row(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX).Style.Font.Bold = true;
                worksheet.SheetView.FreezeRows(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX);
                worksheet.Columns(1, sheet.Headers.Count).AdjustToContents(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX,
                    SpreadsheetConst.EXCEL_HEADER_ROW_INDEX + SpreadsheetConst.EXCEL_ADJUST_WIDTH_ROW_COUNT,
                    SpreadsheetConst.EXCEL_MIN_COLUMN_WIDTH, SpreadsheetConst.EXCEL_MAX_COLUMN_WIDTH);
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return new ExportFileDto
            {
                FileName = ToFileName(templateName) + SpreadsheetConst.EXCEL_TEMPLATE_FILE_SUFFIX + SpreadsheetConst.EXCEL_EXTENSION,
                ContentType = SpreadsheetConst.EXCEL_CONTENT_TYPE,
                Content = stream.ToArray(),
            };
        }

        // Một sheet: dòng tiêu đề in đậm, cố định dòng đầu, dữ liệu ghi dạng chữ để mã / IP không bị Excel đổi kiểu
        public ExportFileDto CreateTable(string fileName, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add(ToSheetName(sheetName));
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
                    worksheet.Cell(rowIndex, columnIndex + 1).SetValue(row[columnIndex]);
                }
            }
            worksheet.Row(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX).Style.Font.Bold = true;
            worksheet.SheetView.FreezeRows(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX);
            worksheet.Columns(1, headers.Count).AdjustToContents(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX,
                SpreadsheetConst.EXCEL_HEADER_ROW_INDEX + SpreadsheetConst.EXCEL_ADJUST_WIDTH_ROW_COUNT,
                SpreadsheetConst.EXCEL_MIN_COLUMN_WIDTH, SpreadsheetConst.EXCEL_MAX_COLUMN_WIDTH);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return new ExportFileDto
            {
                FileName = ToFileName(fileName),
                ContentType = SpreadsheetConst.EXCEL_CONTENT_TYPE,
                Content = stream.ToArray(),
            };
        }

        // Sổ in khổ A4 ngang: sheet bìa (dòng trên căn giữa, tên sổ, dòng cuối) rồi sheet bảng có kẻ ô, tiêu đề in đậm xuống dòng
        public ExportFileDto CreateTableWithCover(string fileName, IReadOnlyList<string> coverTopLines, string coverTitle, string coverBottomLine,
            string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
        {
            using var workbook = new XLWorkbook();
            var cover = workbook.Worksheets.Add(SpreadsheetConst.EXCEL_COVER_SHEET_NAME);
            cover.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            cover.PageSetup.PaperSize = XLPaperSize.A4Paper;
            cover.Columns(1, SpreadsheetConst.EXCEL_COVER_COLUMN_COUNT).Width = SpreadsheetConst.EXCEL_COVER_COLUMN_WIDTH;
            var lines = coverTopLines
                .Select((text, index) => (Row: index + 1, Text: text, Size: SpreadsheetConst.EXCEL_COVER_FONT_SIZE))
                .Append((Row: coverTopLines.Count + SpreadsheetConst.EXCEL_COVER_TITLE_GAP_ROWS, Text: coverTitle, Size: SpreadsheetConst.EXCEL_COVER_TITLE_FONT_SIZE))
                .Append((Row: coverTopLines.Count + SpreadsheetConst.EXCEL_COVER_TITLE_GAP_ROWS * 2, Text: coverBottomLine, Size: SpreadsheetConst.EXCEL_COVER_FONT_SIZE));
            foreach (var line in lines)
            {
                var range = cover.Range(line.Row, 1, line.Row, SpreadsheetConst.EXCEL_COVER_COLUMN_COUNT).Merge();
                range.FirstCell().SetValue(line.Text);
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Font.Bold = true;
                range.Style.Font.FontSize = line.Size;
            }

            var worksheet = workbook.Worksheets.Add(ToSheetName(sheetName));
            worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            worksheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
            worksheet.PageSetup.SetRowsToRepeatAtTop(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX, SpreadsheetConst.EXCEL_HEADER_ROW_INDEX);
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
                    worksheet.Cell(rowIndex, columnIndex + 1).SetValue(row[columnIndex]);
                }
            }
            var header = worksheet.Row(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX);
            header.Style.Font.Bold = true;
            header.Style.Alignment.WrapText = true;
            header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            worksheet.SheetView.FreezeRows(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX);
            worksheet.Columns(1, headers.Count).AdjustToContents(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX + 1,
                SpreadsheetConst.EXCEL_HEADER_ROW_INDEX + SpreadsheetConst.EXCEL_ADJUST_WIDTH_ROW_COUNT,
                SpreadsheetConst.EXCEL_MIN_COLUMN_WIDTH, SpreadsheetConst.EXCEL_MAX_COLUMN_WIDTH);
            var table = worksheet.Range(SpreadsheetConst.EXCEL_HEADER_ROW_INDEX, 1, rowIndex, headers.Count);
            table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return new ExportFileDto
            {
                FileName = ToFileName(fileName),
                ContentType = SpreadsheetConst.EXCEL_CONTENT_TYPE,
                Content = stream.ToArray(),
            };
        }

        // Báo cáo nhiều sheet, mỗi sheet nhiều bảng xếp dọc cách nhau một dòng trống; ô giữ kiểu số để Excel cộng được
        public ExportFileDto CreateWorkbook(string fileName, IReadOnlyList<ExcelSheetDto> sheets)
        {
            using var workbook = new XLWorkbook();
            foreach (var sheet in sheets)
            {
                var worksheet = workbook.Worksheets.Add(ToSheetName(sheet.SheetName));
                var rowIndex = SpreadsheetConst.EXCEL_FIRST_ROW_NUMBER;
                var columnWidths = new Dictionary<int, double>();
                if (sheet.Title != null)
                {
                    WriteTitle(worksheet, rowIndex, sheet.Title);
                    rowIndex += 2;
                }
                foreach (var section in sheet.Sections)
                {
                    if (section.Title != null)
                    {
                        WriteTitle(worksheet, rowIndex, section.Title);
                        rowIndex++;
                    }
                    WriteRow(worksheet, rowIndex, section.Headers, columnWidths);
                    worksheet.Row(rowIndex).Style.Font.Bold = true;
                    foreach (var row in section.Rows)
                    {
                        rowIndex++;
                        WriteRow(worksheet, rowIndex, row, columnWidths);
                    }
                    rowIndex += 2;
                }
                foreach (var (columnIndex, width) in columnWidths)
                {
                    worksheet.Column(columnIndex).Width = Math.Clamp(width, SpreadsheetConst.EXCEL_MIN_COLUMN_WIDTH, SpreadsheetConst.EXCEL_MAX_COLUMN_WIDTH);
                }
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return new ExportFileDto
            {
                FileName = ToFileName(fileName),
                ContentType = SpreadsheetConst.EXCEL_CONTENT_TYPE,
                Content = stream.ToArray(),
            };
        }

        // Câu tiêu đề dài tràn sang ô bên nên không tính vào độ rộng cột
        private static void WriteTitle(IXLWorksheet worksheet, int rowIndex, string title)
        {
            worksheet.Cell(rowIndex, 1).SetValue(title).Style.Font.SetBold();
        }

        private static void WriteRow(IXLWorksheet worksheet, int rowIndex, IReadOnlyList<object> values, Dictionary<int, double> columnWidths)
        {
            for (var columnIndex = 1; columnIndex <= values.Count; columnIndex++)
            {
                var value = XLCellValue.FromObject(values[columnIndex - 1]);
                worksheet.Cell(rowIndex, columnIndex).Value = value;
                columnWidths[columnIndex] = Math.Max(columnWidths.GetValueOrDefault(columnIndex), value.ToString().Length + SpreadsheetConst.EXCEL_COLUMN_PADDING);
            }
        }

        // Tên sheet Excel tối đa 31 ký tự, không chứa ký tự cấm, không được rỗng
        private static string ToSheetName(string name)
        {
            var sheetName = InvalidSheetNameCharsRegex.Replace(name, "_").Trim().Trim('\'');
            if (sheetName.Length > SpreadsheetConst.EXCEL_SHEET_NAME_MAX_LENGTH)
            {
                sheetName = sheetName[..SpreadsheetConst.EXCEL_SHEET_NAME_MAX_LENGTH];
            }
            return string.IsNullOrWhiteSpace(sheetName) ? SpreadsheetConst.EXCEL_DEFAULT_NAME : sheetName;
        }

        private static string ToFileName(string name)
        {
            var fileName = string.Join("_", name.Split(Path.GetInvalidFileNameChars())).Trim();
            return string.IsNullOrWhiteSpace(fileName) ? SpreadsheetConst.EXCEL_DEFAULT_NAME : fileName;
        }
    }
}
