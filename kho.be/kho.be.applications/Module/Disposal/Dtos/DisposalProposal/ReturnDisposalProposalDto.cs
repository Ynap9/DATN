using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    public class ReturnDisposalProposalDto
    {
        public string? Reason { get; set; }
    }
}
