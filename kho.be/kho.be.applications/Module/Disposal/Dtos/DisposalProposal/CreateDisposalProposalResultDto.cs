using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
    public class CreateDisposalProposalResultDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
    }
}
