namespace kho.be.applications.Module.Archive.Dtos.Topic
{
    public class UpdateTopicPublicDto
    {
        public bool IsPublic { get; set; }
        public int? NationalityScope { get; set; }
        public int? OrganizationScope { get; set; }
    }
}
