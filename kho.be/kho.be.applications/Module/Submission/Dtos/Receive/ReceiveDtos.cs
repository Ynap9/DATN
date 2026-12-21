using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    public class FindPagingReceiveDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }

    // Một dòng danh sách Tiếp nhận
    public class ViewReceiveRegistrationDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        // Hồ sơ Chờ duyệt đã đưa vào hệ thống
        public int DossierCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ApprovalDeadline { get; set; }
        public bool IsOverdue { get; set; }
        // Lúc đăng ký sang Chờ tiếp nhận (nộp đủ gói theo mục lục)
        public DateTime? CompletedDate { get; set; }
    }

    // 10 thông tin tiếp nhận (TT05 Đ23.1) + số đếm xử lý nghiệp vụ
    public class ReceiveSummaryDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string AgencyCode { get; set; } = String.Empty;
        public string AgencyName { get; set; } = String.Empty;
        public int PackageCount { get; set; }
        public int CatalogCount { get; set; }
        public int ApprovedBeforeCount { get; set; }
        public int ReceivedIntoSystemCount { get; set; }
        public long TotalSize { get; set; }
        public string TotalSizeText { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ApprovalDeadline { get; set; }
        public bool IsOverdue { get; set; }
        public DateTime? SubmittedForApprovalDate { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int UnreviewedCount { get; set; }
        public int UndecidedDuplicateCount { get; set; }
        public int DecidedDuplicateCount { get; set; }
    }

    public class FindPagingReceiveDossierDto : BaseRequestPagingDto
    {
    }

    // Một hồ sơ Chờ duyệt của đăng ký với cờ trùng, cảnh báo của gói và kết quả đánh giá
    public class ViewReceiveDossierDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int DocumentCount { get; set; }
        public bool IsDuplicate { get; set; }
        public int? DuplicateDecision { get; set; }
        public string? DuplicateDecisionName { get; set; }
        public List<string> Warnings { get; set; } = new();
        public int PassedDocumentCount { get; set; }
        public int FailedDocumentCount { get; set; }
        public int UnreviewedDocumentCount { get; set; }
        public bool DossierFailed { get; set; }
        public string? DossierReason { get; set; }
        // REVIEW_RESULT_*; null khi chưa đánh giá xong
        public int? Result { get; set; }
        public string? ResultName { get; set; }
    }

    // Một văn bản của hồ sơ Chờ duyệt với kết quả đánh giá
    public class ViewReceiveDocumentDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? Subject { get; set; }
        public string? NumberOfPage { get; set; }
        public List<string> Warnings { get; set; } = new();
        public int? Result { get; set; }
        public string? Reason { get; set; }
    }

    public class ReviewDocumentDto
    {
        public int DocumentId { get; set; }
        // REVIEW_RESULT_*
        public int Result { get; set; }
        public string? Reason { get; set; }
    }

    public class ReviewDocumentsDto
    {
        public List<ReviewDocumentDto> Items { get; set; } = new();
    }

    // Đánh Không đạt cả hồ sơ (Failed) hoặc bỏ đánh giá cả hồ sơ
    public class ReviewDossierDto
    {
        public bool Failed { get; set; }
        public string? Reason { get; set; }
    }

    // Phần viên chức nhập của Báo cáo xử lý nghiệp vụ; lưu nguyên vào ReportJson
    public class SaveProcessReportDto
    {
        public string? SymbolNo { get; set; }
        public string? PlaceName { get; set; }
        public string? AgencyProposal { get; set; }
        public string? ApproverProposal { get; set; }
    }

    public class ProcessReportFailedDto
    {
        public int OrderNo { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string Reason { get; set; } = String.Empty;
    }

    // Báo cáo xử lý nghiệp vụ: phần tự tính và phần đã lưu
    public class ProcessReportDto
    {
        public string? RegistrationCode { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public int ProposedCount { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public List<ProcessReportFailedDto> FailedItems { get; set; } = new();
        public SaveProcessReportDto? Saved { get; set; }
    }

    // Kết quả xử lý nghiệp vụ của một hồ sơ, dùng cho phê duyệt và văn bản phê duyệt
    public class SubmissionDossierResultDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int DocumentCount { get; set; }
        public int? DuplicateDecision { get; set; }
        public string? DecisionNote { get; set; }
        public int? Result { get; set; }
        public string? FailedReason { get; set; }
    }
}
