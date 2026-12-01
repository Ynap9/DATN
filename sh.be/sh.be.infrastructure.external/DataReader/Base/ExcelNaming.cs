using System.Text.RegularExpressions;
using sh.be.shared.Constants.DataReader;

namespace sh.be.infrastructure.external.DataReader.Base
{
    public static class ExcelNaming
    {
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private static readonly Regex InvalidSheetNameCharsRegex = new(@"[\[\]:*?/\\]", RegexOptions.Compiled);

        public static string ToSheetName(string name)
        {
            var sheetName = InvalidSheetNameCharsRegex.Replace(name, "_").Trim().Trim('\'');
            if (sheetName.Length > SpreadsheetConst.EXCEL_SHEET_NAME_MAX_LENGTH)
            {
                sheetName = sheetName[..SpreadsheetConst.EXCEL_SHEET_NAME_MAX_LENGTH];
            }
            return string.IsNullOrWhiteSpace(sheetName) ? SpreadsheetConst.EXCEL_DEFAULT_NAME : sheetName;
        }

        public static string ToFileName(string name, string suffix = "")
        {
            var fileName = string.Join("_", name.Split(Path.GetInvalidFileNameChars())).Trim();
            return (string.IsNullOrWhiteSpace(fileName) ? SpreadsheetConst.EXCEL_DEFAULT_NAME : fileName) + suffix + SpreadsheetConst.EXCEL_EXTENSION;
        }
    }
}
