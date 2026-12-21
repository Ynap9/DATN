using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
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
}
