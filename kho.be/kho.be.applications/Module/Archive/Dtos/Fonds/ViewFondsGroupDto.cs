namespace kho.be.applications.Module.Archive.Dtos.Fonds
{
    public class ViewFondsGroupDto
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public int Level { get; set; }
        public string? Number { get; set; }
        public string Name { get; set; } = String.Empty;
        public bool IsSystem { get; set; }
        public int DossierCount { get; set; }
        public bool HasChildren { get; set; }
    }
}
