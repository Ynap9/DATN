using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    // Year null là năm hiện tại; Keyword tìm theo mã hồ sơ / mã tài liệu / tiêu đề
    public class FindPagingDisposalListDto : BaseRequestPagingDto
    {
        public int? Year { get; set; }
        public int? Reason { get; set; }
        public int? Status { get; set; }
    }
}
