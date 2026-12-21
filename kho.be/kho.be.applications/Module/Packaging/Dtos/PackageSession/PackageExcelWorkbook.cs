using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    // Sheets null là không đọc được file Excel
    public record PackageExcelWorkbook(PackageDocument Excel, Dictionary<string, SheetTable>? Sheets);
}
