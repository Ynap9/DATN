namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class GetListAgencyFondsDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public string TypeName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int DossierCount { get; set; }
    }
}
