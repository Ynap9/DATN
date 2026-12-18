namespace kho.be.applications.Module.Usage.Dtos.PublishRequest
{
    public class FindPublishRequestByIdDto : GetListPublishRequestDto
    {
        public string? DecidedByName { get; set; }
        public DateTime? DecidedDate { get; set; }
        public string? DecisionNote { get; set; }
        public List<PublishRequestDossierDto> Dossiers { get; set; } = [];
    }
}
