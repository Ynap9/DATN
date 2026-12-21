using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    // ConfirmCode: gõ lại mã đề nghị để xác nhận lệnh huỷ (NĐ 113 Đ20.3); RequestId chống bấm hai lần
    public class ExecuteDisposalProposalDto
    {
        public string? ConfirmCode { get; set; }
        public Guid RequestId { get; set; }
    }
}
