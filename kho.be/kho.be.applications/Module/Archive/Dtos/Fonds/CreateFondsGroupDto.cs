namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class CreateFondsGroupDto
    {
        public int? ParentId { get; set; }
        public string Name { get; set; } = String.Empty;
    }
}
