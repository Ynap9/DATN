using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class GetListArchiveDossierDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public int GroupId { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int DocumentCount { get; set; }
        public int NumberOfPage { get; set; }
        public string Maintenance { get; set; } = String.Empty;
        public string? MaintenanceName { get; set; }
        public int? ExpiryYear { get; set; }
        public string Mode { get; set; } = String.Empty;
        public string? ModeName { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool AipOutdated { get; set; }
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
    }
}
