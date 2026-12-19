using kho.be.applications.Module.Archive.Dtos.StorageMedium;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IStorageMediumService
    {
        PagingResult<GetListStorageMediumDto> FindPaging(FindPagingStorageMediumDto dto);
        FindStorageMediumByIdDto FindById(int id);
        List<GetListStorageMediumOptionDto> FindInUseOptions();
        int Create(SaveStorageMediumDto dto);
        void Update(int id, SaveStorageMediumDto dto);
        void ChangeStatus(int id, ChangeStorageMediumStatusDto dto);
        void Delete(int id);
    }
}
