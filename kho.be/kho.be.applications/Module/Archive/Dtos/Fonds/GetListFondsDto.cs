namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class GetListFondsDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public int? AgencyId { get; set; }
        public string? AgencyName { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int DossierCount { get; set; }
        public int Status { get; set; }
    }
}
