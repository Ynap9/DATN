using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class ViewArchiveTreeDto
    {
        public int PendingDuplicateCount { get; set; }
        public List<ViewArchiveTreeFondsDto> Fonds { get; set; } = [];
    }

    public class ViewArchiveTreeFondsDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public int DossierCount { get; set; }
        public List<ViewArchiveTreeGroupDto> Groups { get; set; } = [];
    }

    public class ViewArchiveTreeGroupDto
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public int Level { get; set; }
        public string? Number { get; set; }
        public string Name { get; set; } = String.Empty;
        public bool IsSystem { get; set; }
        public bool HasChildren { get; set; }
        public int DossierCount { get; set; }
    }
}
