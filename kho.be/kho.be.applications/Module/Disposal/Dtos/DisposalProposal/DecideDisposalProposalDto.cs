using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    public class DecideDisposalProposalDto
    {
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
        public string? DecisionSigner { get; set; }
        public IFormFile? File { get; set; }
    }
}
