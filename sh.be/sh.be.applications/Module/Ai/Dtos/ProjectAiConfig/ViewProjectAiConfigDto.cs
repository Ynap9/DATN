namespace sh.be.applications.Module.Ai.Dtos.ProjectAiConfig
{
    public class ViewProjectAiConfigDto : SaveProjectAiConfigDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}
