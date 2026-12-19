namespace kho.be.applications.Module.Archive.Dtos.Topic
{
    public class GetListTopicDossierDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
    }
}
