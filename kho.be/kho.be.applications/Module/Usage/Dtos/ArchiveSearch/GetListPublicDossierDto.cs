namespace kho.be.applications.Module.Usage.Dtos.ArchiveSearch
{
    public class GetListPublicDossierDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
    }
}
