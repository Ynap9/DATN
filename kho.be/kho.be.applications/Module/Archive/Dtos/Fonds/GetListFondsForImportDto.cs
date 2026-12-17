namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class GetListFondsForImportDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int? AgencyId { get; set; }
    }
}
