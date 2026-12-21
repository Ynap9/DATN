using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    // Giỏ ở FE gửi lên một lần: phiếu đọc chọn hồ sơ, phiếu sao chọn văn bản (kèm khoảng trang, định dạng, hình thức)
    public class CreateUsageRequestDto
    {
        public int Kind { get; set; }
        public string? Purpose { get; set; }
        public string? ResearchTopic { get; set; }
        public int DeliveryMethod { get; set; }
        public string? DeliveryAddress { get; set; }
        public IFormFile? Evidence { get; set; }
        public List<CreateUsageRequestItemDto> Items { get; set; } = [];
    }

    public class CreateUsageRequestItemDto
    {
        public int? DossierId { get; set; }
        public int? DocumentId { get; set; }
        public int? FromPage { get; set; }
        public int? ToPage { get; set; }
        public int? CopyFormat { get; set; }
        public int? AuthType { get; set; }
    }

    public class CreateUsageRequestResultDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public DateTime Deadline { get; set; }
    }

    public class FindPagingMyUsageRequestDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }

    public class FindPagingUsageRequestDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
        public int? Kind { get; set; }
        public bool? IsOverdue { get; set; }
        // Tab Chờ duyệt của Lãnh đạo: phiếu có đợt đã trình, chưa duyệt
        public bool? WaitingApproval { get; set; }
    }

    public class FindPagingStateUsageRequestDto : BaseRequestPagingDto
    {
        // true: chỉ phiếu còn dòng đang trình chờ ý kiến
        public bool? Pending { get; set; }
    }

    public class GetListUsageRequestDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public string? ReaderName { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime ReceivedDate { get; set; }
        public DateTime Deadline { get; set; }
        public bool IsOverdue { get; set; }
        public int ItemCount { get; set; }
        public int AtStateCount { get; set; }
        public int? PendingBatchNo { get; set; }
    }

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

    // Viên chức xét nhiều dòng một lần; dòng có điều kiện "Đồng ý" nghĩa là đồng ý trình QLNN
    public class ReviewUsageRequestItemsDto
    {
        public List<ReviewUsageRequestItemDto> Items { get; set; } = [];
    }

    public class ReviewUsageRequestItemDto
    {
        public int ItemId { get; set; }
        public bool Agree { get; set; }
        public string? Opinion { get; set; }
        public string? RejectReason { get; set; }
    }

    // QLNN cho ý kiến từng dòng, hoặc ý kiến chung áp mọi dòng đang trình (TT05 Đ36.2b)
    public class StateReviewUsageRequestDto
    {
        public List<StateReviewUsageRequestItemDto> Items { get; set; } = [];
        public bool? GeneralAgree { get; set; }
        public string? GeneralOpinion { get; set; }
    }

    public class StateReviewUsageRequestItemDto
    {
        public int ItemId { get; set; }
        public bool Agree { get; set; }
        public string? Opinion { get; set; }
    }

    // Lãnh đạo duyệt đợt; dòng nào đổi Đồng ý → Từ chối thì liệt kê kèm lý do
    public class ApproveUsageRequestBatchDto
    {
        public List<RejectUsageRequestItemDto> RejectItems { get; set; } = [];
    }

    public class RejectUsageRequestItemDto
    {
        public int ItemId { get; set; }
        public string? Reason { get; set; }
    }

    public class ReturnUsageRequestBatchDto
    {
        public string? Reason { get; set; }
    }
}
