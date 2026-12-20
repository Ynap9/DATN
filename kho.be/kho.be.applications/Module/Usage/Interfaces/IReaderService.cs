using kho.be.applications.Module.Usage.Dtos.Reader;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IReaderService
    {
        Task<int> Register(RegisterReaderDto dto);
        PagingResult<GetListReaderDto> FindPaging(FindPagingReaderDto dto);
        FindReaderByIdDto FindById(int id);
        Task Approve(int id, ApproveReaderDto dto);
        Task Reject(int id, RejectReaderDto dto);
        void Update(int id, UpdateReaderDto dto);
        string FindAttachmentUrl(int id);
    }
}
