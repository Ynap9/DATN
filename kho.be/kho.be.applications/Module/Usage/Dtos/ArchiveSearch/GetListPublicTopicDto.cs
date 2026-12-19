namespace kho.be.applications.Module.Usage.Dtos.ArchiveSearch
{
    public class GetListPublicTopicDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public string? Description { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int DossierCount { get; set; }
    }
}
