using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Ledger
{
    // Khoảng ngày tính trọn ngày; bỏ trống thì lấy năm hiện tại
    public class FindPagingLedgerDto : BaseRequestPagingDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class ExportLedgerDto
    {
        public int Kind { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        // Địa danh in ở tờ bìa, không lưu
        public string? PlaceName { get; set; }
    }

    public class ReaderLedgerDto
    {
        public int Id { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string FullName { get; set; } = String.Empty;
        public string NationalityName { get; set; } = String.Empty;
        public string IdentityNo { get; set; } = String.Empty;
        public string? Organization { get; set; }
        public string? ResearchTopic { get; set; }
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Note { get; set; }
    }

    public class RequestLedgerDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public DateTime ReceivedDate { get; set; }
        public string? ReaderName { get; set; }
        public int DeliveryMethod { get; set; }
        public string FondsText { get; set; } = String.Empty;
        // Sổ phiếu đọc
        public string FileCodes { get; set; } = String.Empty;
        public int DossierCount { get; set; }
        // Sổ phiếu sao
        public int TotalPages { get; set; }
        public string AuthTypeText { get; set; } = String.Empty;
        public string CopyFormatText { get; set; } = String.Empty;
        public string? Note { get; set; }
    }

    public class AuthLedgerDto
    {
        public int Id { get; set; }
        public string AuthNo { get; set; } = String.Empty;
        public DateTime SignedDate { get; set; }
        public int? DocumentId { get; set; }
        public int? DossierId { get; set; }
        public string DocumentName { get; set; } = String.Empty;
        public string RequestCode { get; set; } = String.Empty;
        public string? SignerName { get; set; }
        public string? Note { get; set; }
    }
}
