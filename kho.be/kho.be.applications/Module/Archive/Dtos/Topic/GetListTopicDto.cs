namespace kho.be.applications.Module.Archive.Dtos.Topic
{
    public class GetListTopicDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public int DossierCount { get; set; }
    }
}
