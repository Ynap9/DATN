using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    public class FindUsageRequestByIdDto : GetListUsageRequestDto
    {
        public string ReaderUserId { get; set; } = String.Empty;
        public string? ReaderEmail { get; set; }
        public string Purpose { get; set; } = String.Empty;
        public string? ResearchTopic { get; set; }
        public int DeliveryMethod { get; set; }
        public string DeliveryMethodName { get; set; } = String.Empty;
        public string? DeliveryAddress { get; set; }
        public string? EvidenceFileName { get; set; }
        public DateTime? ReadUntil { get; set; }
        public string? PaidConfirmedByName { get; set; }
        public DateTime? PaidConfirmedDate { get; set; }
        // Phiếu cung cấp thông tin (Kind 3)
        public int? InfoForm { get; set; }
        public string? InfoFormName { get; set; }
        public string? InfoTopic { get; set; }
        public string? InfoDescription { get; set; }
        public List<UsageInfoCatalogFieldDto> CatalogFields { get; set; } = [];
        public bool RequiresSigning { get; set; }
        public string? ResultFileName { get; set; }
        public List<UsageInfoExtraFileDto> ResultExtras { get; set; } = [];
        public string? ResultNote { get; set; }
        public string? ResultApprovedByName { get; set; }
        public DateTime? ResultApprovedDate { get; set; }
        public int? ResultSigningBatchId { get; set; }
        public bool IsResultSigned { get; set; }
        public List<UsageRequestItemDto> Items { get; set; } = [];
        public List<UsageRequestHistoryDto> Histories { get; set; } = [];
    }

    public class UsageRequestItemDto
    {
        public int Id { get; set; }
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string DossierTitle { get; set; } = String.Empty;
        public int? DocumentId { get; set; }
        public string? DocId { get; set; }
        public int? FromPage { get; set; }
        public int? ToPage { get; set; }
        public int? CopyFormat { get; set; }
        public string? CopyFormatName { get; set; }
        public int? AuthType { get; set; }
        public string? AuthTypeName { get; set; }
        public bool IsConditional { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? ReviewOpinion { get; set; }
        public string? RejectReason { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public DateTime? StateSubmittedDate { get; set; }
        public string? StateOpinion { get; set; }
        public string? StateByName { get; set; }
        public DateTime? StateDate { get; set; }
        public int? BatchNo { get; set; }
        public DateTime? ApprovedDate { get; set; }
        // Kết quả cuối sau khi Lãnh đạo duyệt đợt; null khi chưa có
        public bool? IsGranted { get; set; }
    }

    public class UsageRequestHistoryDto
    {
        public int? FromStatus { get; set; }
        public string? FromStatusName { get; set; }
        public int ToStatus { get; set; }
        public string ToStatusName { get; set; } = String.Empty;
        public string? Note { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
