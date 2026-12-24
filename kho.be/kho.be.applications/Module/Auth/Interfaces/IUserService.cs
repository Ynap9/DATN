using kho.be.applications.Module.Auth.Dtos.User;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Auth.Interfaces
{
    public interface IUserService
    {
        ViewMeDto GetMe();
        PagingResult<ViewUserDto> FindPaging(FindPagingUserDto dto);
        Task<string> Create(CreateUserDto dto, bool removeWhenMailFails = false);
        Task Update(UpdateUserDto dto);
        Task Delete(string userId);
        Task ChangePassword(ChangePasswordDto dto);
        Task UpdateRoleUser(UpdateRoleUserDto dto);
        List<string> GetRoleNames(string userId);
    }
}
