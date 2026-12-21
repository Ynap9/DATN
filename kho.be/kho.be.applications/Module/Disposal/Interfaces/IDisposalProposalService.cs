using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Disposal.Dtos.DisposalProposal;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Interfaces
{
    public interface IDisposalProposalService
    {
        PagingResult<GetListDisposalProposalDto> FindPaging(FindPagingDisposalProposalDto dto);
        FindDisposalProposalByIdDto FindById(int id);
        CreateDisposalProposalResultDto Create(CreateDisposalProposalDto dto);
        void Update(int id, UpdateDisposalProposalDto dto);
        Task Submit(int id);
        void Return(int id, ReturnDisposalProposalDto dto);
        void Appraise(int id, AppraiseDisposalProposalDto dto);
        ExportFileDto ExportAppraisal(int id);
        Task Decide(int id, DecideDisposalProposalDto dto);
        ViewDisposalDecisionFileDto FindDecisionFileUrl(int id);
    }
}
