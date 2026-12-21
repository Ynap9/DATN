using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    public class FindPagingApprovalDto : BaseRequestPagingDto
    {
        // Đã trình hoặc Hoàn thành; trống là cả hai
        public int? Status { get; set; }
        public int? Year { get; set; }
    }

    // Một dòng danh sách Phê duyệt
    public class ViewApprovalRegistrationDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public int DossierCount { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ReceivedDate { get; set; }
        public DateTime? SubmittedForApprovalDate { get; set; }
        public DateTime? ApprovalDeadline { get; set; }
        // Đã trình mà quá hạn phê duyệt 60 ngày (TT05 Đ25.6)
        public bool IsOverdue { get; set; }
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
    }

    public class ApproveSubmissionDto
    {
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
    }

    public class SendBackSubmissionDto
    {
        public string? Reason { get; set; }
    }

    // Một văn bản phê duyệt: trạng thái ký và các ô nhập tay (giá trị đã lưu, chưa lưu thì giá trị gợi ý)
    public class ViewMinutesDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool HasFile { get; set; }
        public bool HasSignedFile { get; set; }
        public bool HasAgencySignedFile { get; set; }
        // Biên bản giao nhận / trả lại: cơ quan nộp ký lại sau lưu trữ (TT05 Đ25.5)
        public bool NeedAgencySign { get; set; }
        // Lô ký gần nhất đã tạo cho văn bản (mở màn Ký số theo lô)
        public int? SigningBatchId { get; set; }
        public string? SignedByName { get; set; }
        public DateTime? SignedDate { get; set; }
        public string? AgencySignedByName { get; set; }
        public DateTime? AgencySignedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public List<MinutesInputFieldDto> Fields { get; set; } = new();
    }

    public class MinutesInputFieldDto
    {
        public string Key { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public bool Required { get; set; }
        public string? Value { get; set; }
        // Chưa lưu: Value là giá trị hệ thống gợi ý
        public bool IsSaved { get; set; }
    }

    public class SaveMinutesInputDto
    {
        public Dictionary<string, string?> Values { get; set; } = new();
    }

    public class CreateMinutesSigningBatchDto
    {
        public List<int> MinutesIds { get; set; } = new();
        public int TemplateId { get; set; }
    }

    // Văn bản phê duyệt cơ quan nộp xem ở chi tiết đăng ký: chỉ văn bản lưu trữ đã ký
    public class ViewAgencyMinutesDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool NeedAgencySign { get; set; }
        public bool HasAgencySignedFile { get; set; }
    }

    // Tham số tác vụ nền nén hồ sơ không đạt
    public class SubmissionReturnZipParametersDto
    {
        public int RegistrationId { get; set; }
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }

    // Kết quả tác vụ nền nén hồ sơ không đạt
    public class SubmissionReturnZipResultDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public long? TotalSize { get; set; }
    }

    // Trạng thái ZIP hồ sơ không đạt; Sẵn sàng tải thì kèm link tạm
    public class ViewReturnZipDto
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int PassedDossierCount { get; set; }
        public int FailedDossierCount { get; set; }
        public int? BackgroundTaskId { get; set; }
        public int? Progress { get; set; }
        public string? FileName { get; set; }
        public long? TotalSize { get; set; }
        public string? DownloadUrl { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
