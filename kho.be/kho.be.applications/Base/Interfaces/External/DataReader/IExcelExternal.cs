using kho.be.applications.Base.Dtos.DataReader;

namespace kho.be.applications.Base.Interfaces.External.DataReader
{
    public interface IExcelExternal
    {
        ExportFileDto CreateMultiSheetTemplate(string templateName, IReadOnlyList<ExcelSheetTemplateDto> sheets);
    }
}
