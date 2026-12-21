using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    // Keyword tìm theo mã đề nghị / số quyết định; Year là năm danh mục
    public class FindPagingDisposalProposalDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
        public int? Year { get; set; }
    }

    public class GetListDisposalProposalDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public int ListYear { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int DossierItemCount { get; set; }
        public int DocumentItemCount { get; set; }
        public int AgreedCount { get; set; }
        public int DestroyedCount { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime? ProposedDate { get; set; }
        public string? ProposedByName { get; set; }
        public DateTime? AppraisedDate { get; set; }
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
    }

    // WarningAcknowledged: đã tích "Đã xem cảnh báo", bắt buộc với dòng có cảnh báo
    public class DisposalProposalSelectionDto
    {
        public int ListItemId { get; set; }
        public bool WarningAcknowledged { get; set; }
    }

    public class CreateDisposalProposalDto
    {
        public int ListYear { get; set; }
        public string? Note { get; set; }
        public List<DisposalProposalSelectionDto> Items { get; set; } = [];
    }

    // Items là toàn bộ dòng của đề nghị sau khi sửa; để trống là gỡ hết dòng
    public class UpdateDisposalProposalDto
    {
        public string? Note { get; set; }
        public List<DisposalProposalSelectionDto> Items { get; set; } = [];
    }

    public class CreateDisposalProposalResultDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
    }

    public class ReturnDisposalProposalDto
    {
        public string? Reason { get; set; }
    }

    // Result theo DisposalProposalConst.APPRAISAL_*; Note bắt buộc khi Không đồng ý (thành lý do Giữ lại)
    public class AppraiseDisposalProposalItemDto
    {
        public int Id { get; set; }
        public int Result { get; set; }
        public string? Note { get; set; }
    }

    public class AppraiseDisposalProposalDto
    {
        public string? Opinion { get; set; }
        public List<AppraiseDisposalProposalItemDto> Items { get; set; } = [];
    }

    public class DecideDisposalProposalDto
    {
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
        public string? DecisionSigner { get; set; }
        public IFormFile? File { get; set; }
    }

    // ConfirmCode: gõ lại mã đề nghị để xác nhận lệnh huỷ (NĐ 113 Đ20.3); RequestId chống bấm hai lần
    public class ExecuteDisposalProposalDto
    {
        public string? ConfirmCode { get; set; }
        public Guid RequestId { get; set; }
    }

    public class DisposalExecuteTaskParametersDto
    {
        public int ProposalId { get; set; }
    }

    // AipErrorCount: hồ sơ còn lưu có tài liệu bị huỷ mà chưa dựng lại được gói AIP
    public class DisposalExecuteResultDto
    {
        public int ProposalId { get; set; }
        public int DestroyedCount { get; set; }
        public int ErrorCount { get; set; }
        public int AipErrorCount { get; set; }
    }

    // Id là dòng của đề nghị; ListItem là dòng danh mục hiện tại kèm cảnh báo
    public class DisposalProposalItemDto
    {
        public int Id { get; set; }
        public GetListDisposalListItemDto ListItem { get; set; } = new();
        public bool WarningAcknowledged { get; set; }
        public int? AppraisalResult { get; set; }
        public string? AppraisalResultName { get; set; }
        public string? AppraisalNote { get; set; }
        public int? ExecuteStatus { get; set; }
        public string? ExecuteStatusName { get; set; }
        public string? ExecuteError { get; set; }
        public DateTime? ExecutedDate { get; set; }
    }

    public class DisposalProposalHistoryDto
    {
        public string Content { get; set; } = String.Empty;
        public string? UserName { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class FindDisposalProposalByIdDto : GetListDisposalProposalDto
    {
        public string? Note { get; set; }
        public string? AppraisedByName { get; set; }
        public string? AppraisalOpinion { get; set; }
        public string? ReturnReason { get; set; }
        public string? DecisionSigner { get; set; }
        public bool HasDecisionFile { get; set; }
        public string? ExecutedByName { get; set; }
        public DateTime? ExecutedDate { get; set; }
        public int? BackgroundTaskId { get; set; }
        // Tác vụ thực hiện huỷ gần nhất còn chờ hoặc đang chạy; mọi người xem được tiến độ, không chỉ người bấm
        public bool IsTaskRunning { get; set; }
        public int TaskProgress { get; set; }
        public string? TaskProgressText { get; set; }
        // Kết quả thực hiện: phần dữ liệu huỷ còn bản sao và lý do
        public List<string> ExecutionNotes { get; set; } = [];
        public List<DisposalProposalItemDto> Items { get; set; } = [];
        public List<DisposalProposalHistoryDto> Histories { get; set; } = [];
    }

    public class ViewDisposalDecisionFileDto
    {
        public string Url { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
