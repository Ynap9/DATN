using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.ArchiveSearch
{
    public class FindPagingPublicDossierDto : BaseRequestPagingDto
    {
        public int? FondsId { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int? Kind { get; set; }
        public int? TopicId { get; set; }
    }
}
