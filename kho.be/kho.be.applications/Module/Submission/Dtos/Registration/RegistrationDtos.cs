using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Bộ lọc danh sách đăng ký nộp; Keyword tìm trong mã yêu cầu, tóm tắt nội dung, tên phông, tên phông đề nghị, tên cơ quan
    public class FindPagingRegistrationDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        // Chỉ viên chức dùng; cơ quan nộp luôn chỉ thấy cơ quan mình
        [FromQuery(Name = "agencyId")]
        public int? AgencyId { get; set; }
        // Năm của mã yêu cầu; Nháp chưa có mã thì theo năm lập
        [FromQuery(Name = "year")]
        public int? Year { get; set; }
    }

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

    public class UpdateRegistrationDto : SaveRegistrationDto
    {
        public int Id { get; set; }
    }

    public class SaveCatalogItemDto
    {
        public string? Code { get; set; }
        public string? Title { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? PageCount { get; set; }
        public string? AccessMode { get; set; }
        public string? Source { get; set; }
        public int? DocumentCount { get; set; }
        public string? Note { get; set; }
    }

    public class ImportCatalogDto
    {
        public IFormFile File { get; set; } = null!;
    }

    public class UploadRequestLetterDto
    {
        public IFormFile File { get; set; } = null!;
    }

    public class ViewCatalogItemDto
    {
        public int Id { get; set; }
        public int OrderNo { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? PageCount { get; set; }
        public string? AccessMode { get; set; }
        public string? Source { get; set; }
        public int? DocumentCount { get; set; }
        public string? Note { get; set; }
        public string? ReviewComment { get; set; }
    }

    public class ViewStatusHistoryDto
    {
        public DateTime CreatedDate { get; set; }
        public int? FromStatus { get; set; }
        public string? FromStatusName { get; set; }
        public int ToStatus { get; set; }
        public string ToStatusName { get; set; } = String.Empty;
        public string? UserName { get; set; }
        public string? Note { get; set; }
    }

    public class FindRegistrationByIdDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public int? Year { get; set; }
        public string? SubmissionSymbol { get; set; }
        public int AgencyId { get; set; }
        public string AgencyCode { get; set; } = String.Empty;
        public string AgencyName { get; set; } = String.Empty;
        // Số lần nộp đã giữ; chưa gửi thì là số sẽ cấp nếu gửi bây giờ (chỉ hiện)
        public int? SubmissionNo { get; set; }
        public int? FondsId { get; set; }
        public string? FondsCode { get; set; }
        public string? FondsName { get; set; }
        public string? ProposedFondsName { get; set; }
        public int? PaperStatus { get; set; }
        public string? PaperNote { get; set; }
        public string ContentSummary { get; set; } = String.Empty;
        // g) và h): đếm / cộng từ mục lục; mục lục tài liệu không có cột trang nên h trống
        public int TotalItemCount { get; set; }
        public int? TotalPageCount { get; set; }
        public decimal? TotalSize { get; set; }
        public int CatalogType { get; set; }
        public string CatalogTypeName { get; set; } = String.Empty;
        public string PackageType { get; set; } = String.Empty;
        public DateTime? ExpectedSubmitDate { get; set; }
        public int? SubmitMethod { get; set; }
        public string? ContactName { get; set; }
        public string? ContactTitle { get; set; }
        public string? ContactPhone { get; set; }
        public string? ContactEmail { get; set; }
        public string? SpecialNote { get; set; }
        public int? ClassificationType { get; set; }
        public int CurrentArchiveYear { get; set; }
        public string? DigitizationProject { get; set; }
        public string? RequestLetterFileName { get; set; }
        public string? RequestLetterUrl { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? FirstSubmittedDate { get; set; }
        public DateTime? ResponseDeadline { get; set; }
        public bool IsOverdue { get; set; }
        public bool LateRegistration { get; set; }
        // Cảnh báo hạn nộp vào lưu trữ lịch sử: chưa gửi thì tính theo hôm nay, đã gửi thì theo lần gửi đầu
        public string? LateWarning { get; set; }
        public string? ReviewNote { get; set; }
        public string? AgreedRequirement { get; set; }
        public string? AgreedMethod { get; set; }
        public DateTime? AgreedFromDate { get; set; }
        public DateTime? AgreedToDate { get; set; }
        public int? RejectReason { get; set; }
        public string? RejectReasonName { get; set; }
        public string? RejectNote { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanSubmit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanReview { get; set; }
        public List<ViewCatalogItemDto> CatalogItems { get; set; } = new();
        public List<ViewStatusHistoryDto> Histories { get; set; } = new();
    }

    public class SubmitRegistrationResultDto
    {
        public string Code { get; set; } = String.Empty;
        public string? Warning { get; set; }
    }

    public class CommentCatalogItemDto
    {
        public string? Comment { get; set; }
    }

    public class ReturnRegistrationDto
    {
        public string? Note { get; set; }
    }

    // Nội dung thống nhất khi Đồng ý (TT05 Đ21.2) + phông gắn cho đăng ký
    public class AgreeRegistrationDto
    {
        public int? FondsId { get; set; }
        public string? AgreedRequirement { get; set; }
        public string? AgreedMethod { get; set; }
        public DateTime? AgreedFromDate { get; set; }
        public DateTime? AgreedToDate { get; set; }
    }

    public class RejectRegistrationDto
    {
        public int? Reason { get; set; }
        public string? Note { get; set; }
    }

    public class RegistrationFondsDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int? ClassificationType { get; set; }
    }

    // Cơ quan của tài khoản đang đăng nhập, để màn lập đăng ký hiện b, c
    public class RegistrationAgencyDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public string ShortName { get; set; } = String.Empty;
    }

    // Bộ lọc cơ quan cho viên chức
    public class RegistrationAgencyOptionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
    }
}
