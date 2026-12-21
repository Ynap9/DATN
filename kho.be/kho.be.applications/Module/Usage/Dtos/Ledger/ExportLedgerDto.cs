using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Ledger
{
    public class ExportLedgerDto
    {
        public int Kind { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        // Địa danh in ở tờ bìa, không lưu
        public string? PlaceName { get; set; }
    }
}
