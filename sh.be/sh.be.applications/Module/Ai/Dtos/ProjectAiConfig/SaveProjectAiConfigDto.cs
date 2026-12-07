namespace sh.be.applications.Module.Ai.Dtos.ProjectAiConfig
{
    public class SaveProjectAiConfigDto
    {
        public string AiMode { get; set; } = String.Empty;
        public int PrimaryModelId { get; set; }
        public int? FallbackModelId { get; set; }
        public int? PromptTemplateId { get; set; }
        public string? ParamsOverrideJson { get; set; }
        public string? ExtraInstruction { get; set; }
        public string? PageRuleJson { get; set; }
        public int? ParallelLimit { get; set; }
    }
}
