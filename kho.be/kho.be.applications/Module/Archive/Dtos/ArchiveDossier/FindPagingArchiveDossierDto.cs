using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class FindPagingArchiveDossierDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "fondsId")]
        public int? FondsId { get; set; }
        [FromQuery(Name = "groupId")]
        public int? GroupId { get; set; }
        [FromQuery(Name = "mode")]
        public string? Mode { get; set; }
        [FromQuery(Name = "maintenance")]
        public string? Maintenance { get; set; }
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        [FromQuery(Name = "publishLevel")]
        public int? PublishLevel { get; set; }
    }
}
