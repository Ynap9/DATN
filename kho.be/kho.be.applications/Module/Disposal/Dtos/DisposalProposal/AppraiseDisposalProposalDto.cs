using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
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
}
