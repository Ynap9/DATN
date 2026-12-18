namespace kho.be.applications.Module.Archive.Dtos.Topic
{
    public class FindTopicByIdDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public string? Description { get; set; }
        public int DossierCount { get; set; }
    }
}
