using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class FindCostUsersDto : BaseRequestPagingDto
    {
        public string? Role { get; set; }
        public int? ProjectId { get; set; }
    }
}
