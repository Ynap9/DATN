using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public class PackageDossierCheck(PackageDossier dossier)
    {
        public PackageDossier Dossier { get; } = dossier;
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
        public bool HasAuthFile { get; set; }
    }
}
