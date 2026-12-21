using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Thông tin đăng ký cơ quan nhập (TT05 Đ20.3); dùng chung cho lập và sửa
    public class SaveRegistrationDto
    {
        public string? SubmissionSymbol { get; set; }
        public int? FondsId { get; set; }
        public string? ProposedFondsName { get; set; }
        public int? PaperStatus { get; set; }
        public string? PaperNote { get; set; }
        public string? ContentSummary { get; set; }
        public decimal? TotalSize { get; set; }
        public int? CatalogType { get; set; }
        public DateTime? ExpectedSubmitDate { get; set; }
        public int? SubmitMethod { get; set; }
        public string? ContactName { get; set; }
        public string? ContactTitle { get; set; }
        public string? ContactPhone { get; set; }
        public string? ContactEmail { get; set; }
        public string? SpecialNote { get; set; }
        public int? ClassificationType { get; set; }
        public int? CurrentArchiveYear { get; set; }
        public string? DigitizationProject { get; set; }
    }
}
