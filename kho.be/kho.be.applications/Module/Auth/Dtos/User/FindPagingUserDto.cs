using Microsoft.AspNetCore.Mvc;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Auth.Dtos.User
{
    public class FindPagingUserDto: BaseRequestPagingDto
    {
        [FromQuery(Name = "roleId")]
        public int? RoleId { get; set; }
    }
}
