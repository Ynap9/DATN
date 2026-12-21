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
}
