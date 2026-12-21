using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public class PackageDocumentCheck(PackageDocument document)
    {
        public PackageDocument Document { get; } = document;
        public string FileRole { get; set; } = document.FileRole;
        public PackageDossier? Dossier { get; set; }
        public int? MetadataType { get; set; }
        public string? DocKey { get; set; }
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
    }
}
