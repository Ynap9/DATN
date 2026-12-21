using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public record PackageVerifyPlan(List<PackageDossierCheck> Dossiers, List<PackageDocumentCheck> Documents, List<PackageExcelReport> ExcelReports, bool HasErrorOutsideDossier);
}
