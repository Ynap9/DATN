using kho.be.applications.Module.Category.Dtos.Agency;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Category.Interfaces
{
    public interface IAgencyService
    {
        PagingResult<ViewAgencyDto> FindPaging(FindPagingAgencyDto dto);
        FindAgencyByIdDto FindById(int id);
        List<GetListAgencySelectDto> FindForSelect(bool includeInactive);
        void Create(CreateAgencyDto dto);
        void Update(UpdateAgencyDto dto);
        void ChangeStatus(int id, int status);
        List<ViewAgencyAccountDto> FindAccounts(int agencyId);
        Task CreateAccount(int agencyId, CreateAgencyAccountDto dto);
        List<GetListAgencyFondsDto> FindFonds(int agencyId);

        List<string> FindActiveUserIds(int agencyId);
    }
}
