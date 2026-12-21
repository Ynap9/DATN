using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Ledger
{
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
