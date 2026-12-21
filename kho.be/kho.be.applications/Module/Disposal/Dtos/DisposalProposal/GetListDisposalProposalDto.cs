using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalProposal
{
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
}
