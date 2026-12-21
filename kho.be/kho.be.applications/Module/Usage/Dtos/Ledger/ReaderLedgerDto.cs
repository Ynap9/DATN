using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Ledger
{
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
}
