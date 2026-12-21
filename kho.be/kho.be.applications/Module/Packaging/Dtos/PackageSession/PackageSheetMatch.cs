using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    // Columns: thẻ metadata → chỉ số cột trong sheet
    public record PackageSheetMatch(PackageVerifySchema Schema, Dictionary<string, int> Columns, PackageSheetReport Report);
}
