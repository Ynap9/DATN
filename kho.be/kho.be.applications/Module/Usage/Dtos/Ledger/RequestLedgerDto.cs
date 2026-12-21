using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Ledger
{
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
}
