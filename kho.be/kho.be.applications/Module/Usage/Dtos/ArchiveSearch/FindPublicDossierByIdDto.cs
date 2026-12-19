namespace kho.be.applications.Module.Usage.Dtos.ArchiveSearch
{
    public class FindPublicDossierByIdDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int TotalDoc { get; set; }
        public int NumberOfPage { get; set; }
        public string? LanguageName { get; set; }
        public string? Keyword { get; set; }
        public string? ModeName { get; set; }
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
    }
}
