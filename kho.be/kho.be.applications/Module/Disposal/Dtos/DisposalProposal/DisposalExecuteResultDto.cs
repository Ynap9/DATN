using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    // AipErrorCount: hồ sơ còn lưu có tài liệu bị huỷ mà chưa dựng lại được gói AIP
    public class DisposalExecuteResultDto
    {
        public int ProposalId { get; set; }
        public int DestroyedCount { get; set; }
        public int ErrorCount { get; set; }
        public int AipErrorCount { get; set; }
    }
}
