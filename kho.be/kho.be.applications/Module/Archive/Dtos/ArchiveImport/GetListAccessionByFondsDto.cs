using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    public class GetListAccessionByFondsDto
    {
        public int Id { get; set; }
        public int? AccessionNo { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int AgencyId { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? CreatedByName { get; set; }
    }
}
