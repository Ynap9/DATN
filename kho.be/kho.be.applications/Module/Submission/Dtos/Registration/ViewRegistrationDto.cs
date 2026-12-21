using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    public class ViewRegistrationDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public int AgencyId { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? FondsId { get; set; }
        public string? FondsName { get; set; }
        public string? ProposedFondsName { get; set; }
        public int CatalogType { get; set; }
        public string CatalogTypeName { get; set; } = String.Empty;
        public int CatalogItemCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ResponseDeadline { get; set; }
        // Chờ xác nhận mà đã qua hạn trả lời
        public bool IsOverdue { get; set; }
        public DateTime? FirstSubmittedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
}
