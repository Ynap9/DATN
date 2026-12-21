using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Ledger
{
    // Khoảng ngày tính trọn ngày; bỏ trống thì lấy năm hiện tại
    public class FindPagingLedgerDto : BaseRequestPagingDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
