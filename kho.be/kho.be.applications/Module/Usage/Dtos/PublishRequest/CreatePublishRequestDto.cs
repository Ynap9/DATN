namespace kho.be.applications.Module.Usage.Dtos.PublishRequest
{
    public class CreatePublishRequestDto
    {
        public List<int> DossierIds { get; set; } = [];
        public int Level { get; set; }
        public int? NationalityScope { get; set; }
        public int? OrganizationScope { get; set; }
        public string Reason { get; set; } = String.Empty;
    }
}
