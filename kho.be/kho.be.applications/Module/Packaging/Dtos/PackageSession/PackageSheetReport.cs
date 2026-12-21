using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public record PackageSheetReport(string SheetName, int MetadataType, List<PackageMatchedColumn> Matched, List<string> Missing, List<string> MissingRequired, List<string> Unused);
}
