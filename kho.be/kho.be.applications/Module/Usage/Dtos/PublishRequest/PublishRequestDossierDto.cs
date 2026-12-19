namespace kho.be.applications.Module.Usage.Dtos.PublishRequest
{
    public class PublishRequestDossierDto
    {
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int OldLevel { get; set; }
        public string OldLevelName { get; set; } = String.Empty;
        public int NewLevel { get; set; }
        public string NewLevelName { get; set; } = String.Empty;
        public int? OldNationalityScope { get; set; }
        public int? NewNationalityScope { get; set; }
        public string NewNationalityScopeName { get; set; } = String.Empty;
        public int? OldOrganizationScope { get; set; }
        public int? NewOrganizationScope { get; set; }
        public string NewOrganizationScopeName { get; set; } = String.Empty;
        public bool Applied { get; set; }
        public string? SkipReason { get; set; }
    }
}
