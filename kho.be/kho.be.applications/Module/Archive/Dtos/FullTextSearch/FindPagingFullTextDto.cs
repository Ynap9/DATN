using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.FullTextSearch
{
    public class FindPagingFullTextDto : BaseRequestPagingDto
    {
        public int? FondsId { get; set; }
        public int? DocumentTypeId { get; set; }
        // Năm ban hành văn bản
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
    }
}
