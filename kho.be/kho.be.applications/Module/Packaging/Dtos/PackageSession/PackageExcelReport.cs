using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public record PackageExcelReport(int ExcelDocumentId, string RelativePath, List<string> Errors, List<PackageSheetReport> Sheets);
}
