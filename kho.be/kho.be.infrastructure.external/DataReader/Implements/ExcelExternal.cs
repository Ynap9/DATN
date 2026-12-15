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
