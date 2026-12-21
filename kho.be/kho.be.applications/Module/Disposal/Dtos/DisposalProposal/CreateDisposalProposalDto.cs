using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    public class CreateDisposalProposalDto
    {
        public int ListYear { get; set; }
        public string? Note { get; set; }
        public List<DisposalProposalSelectionDto> Items { get; set; } = [];
    }
}
