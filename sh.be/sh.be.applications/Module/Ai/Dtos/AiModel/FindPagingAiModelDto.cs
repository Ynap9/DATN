using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Ai.Dtos.AiModel
{
    public class FindPagingAiModelDto : BaseRequestPagingDto
    {
        public int? ProviderId { get; set; }
        public bool? IsActive { get; set; }
        public string? Capability { get; set; }
    }
}
