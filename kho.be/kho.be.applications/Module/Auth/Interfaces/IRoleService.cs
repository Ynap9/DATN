using kho.be.applications.Module.Auth.Dtos.Role;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Auth.Interfaces
{
    public interface IRoleService
    {
        List<GetListRoleDropDownDto> GetRoleDropDown();
        FindRoleByIdDto FindById(int id);
        PagingResult<GetListRoleDto> FindPaging(FindPagingRoleDto dto);
        List<GetRolePermissionTreeDto> GetPermissionTree(int roleId);
        void UpdatePermission(UpdateRolePermissionDto dto);
        void Create(CreateRoleDto dto);
        void Delete(int id);
        void Update(int id, UpdateRoleDto dto);
    }
}
