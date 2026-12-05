using System.Text.Json.Serialization;

namespace sh.be.applications.Module.Ai.Dtos.AiModel
{
    public class GetListAiModelDto
    {
        public int Id { get; set; }
        public int ProviderId { get; set; }
        public string? ProviderName { get; set; }
        public string? ProviderProtocol { get; set; }
        public string Code { get; set; } = String.Empty;
        public string DisplayName { get; set; } = String.Empty;
        public string RemoteModelName { get; set; } = String.Empty;
        public List<string> Capabilities { get; set; } = new();
        [JsonIgnore]
        public string CapabilitiesText { get; set; } = String.Empty;
        public int MaxOutputTokens { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
}
