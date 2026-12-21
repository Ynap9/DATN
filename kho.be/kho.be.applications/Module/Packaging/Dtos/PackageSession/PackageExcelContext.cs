using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public class PackageDocumentRow(PackageSheetMatch match, SheetRow row, string docKey, PackageDossierCheck? dossierCheck, string? dossierError)
    {
        public PackageSheetMatch Match { get; } = match;
        public SheetRow Row { get; } = row;
        public string DocKey { get; } = docKey;
        public PackageDossierCheck? DossierCheck { get; } = dossierCheck;
        public string? DossierError { get; } = dossierError;
        public bool HasFile { get; set; }
    }

    public class PackageExcelContext(PackageDocument excel, string folder)
    {
        public PackageDocument Excel { get; } = excel;
        public string Folder { get; } = folder;
        public Dictionary<int, (PackageSheetMatch Match, List<SheetRow> Rows)> Sheets { get; } = new();
        public List<PackageDossierCheck> Dossiers { get; } = new();
        public List<PackageDocumentRow> Rows { get; } = new();
    }
}
