using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class FindCostProjectsDto : BaseRequestPagingDto
    {
        public List<int>? Statuses { get; set; }
    }
}
