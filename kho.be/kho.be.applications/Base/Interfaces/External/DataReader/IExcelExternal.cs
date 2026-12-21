using kho.be.applications.Base.Dtos.DataReader;

namespace kho.be.applications.Base.Interfaces.External.DataReader
{
    public interface IExcelExternal
    {
        ExportFileDto CreateMultiSheetTemplate(string templateName, IReadOnlyList<ExcelSheetTemplateDto> sheets);
        ExportFileDto CreateTable(string fileName, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows);
        ExportFileDto CreateTableWithCover(string fileName, IReadOnlyList<string> coverTopLines, string coverTitle, string coverBottomLine,
            string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows);
        ExportFileDto CreateWorkbook(string fileName, IReadOnlyList<ExcelSheetDto> sheets);
    }
}
