namespace sh.be.applications.Module.Ai.Dtos.AiModel
{
    public class UpdateAiModelDto
    {
        public string DisplayName { get; set; } = String.Empty;
        public string RemoteModelName { get; set; } = String.Empty;
        public List<string>? Capabilities { get; set; }
        public int MaxOutputTokens { get; set; }
        public string? DefaultParamsJson { get; set; }
        public string? RequestTemplateJson { get; set; }
        public string? ResponseMappingJson { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
