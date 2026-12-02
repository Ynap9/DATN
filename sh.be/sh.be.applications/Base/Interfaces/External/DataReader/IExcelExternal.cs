using sh.be.applications.Base.Dtos.DataReader;

namespace sh.be.applications.Base.Interfaces.External.DataReader
{
    public interface IExcelExternal
    {
        ExportFileDto CreateTemplate(string templateName, IReadOnlyList<string> headers);
        ExportFileDto CreateMultiSheetTemplate(string templateName, IReadOnlyList<ExcelSheetTemplateDto> sheets);
        ExportFileDto CreateTable(string fileName, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows);
        ExportFileDto CreateMultiSheetTable(string fileName, IReadOnlyList<ExcelTableDto> sheets);
        // Như CreateMultiSheetTable nhưng ghi thẳng ra stream đích (vd. file tạm), không giữ thêm bản byte[] của file
        void WriteMultiSheetTable(Stream destination, IReadOnlyList<ExcelTableDto> sheets);
    }
}
