namespace sh.be.applications.Module.Ai.Dtos.AiModel
{
    public class FindAiModelByIdDto : GetListAiModelDto
    {
        public string DefaultParamsJson { get; set; } = String.Empty;
        public string? RequestTemplateJson { get; set; }
        public string? ResponseMappingJson { get; set; }
        public string? CreatedBy { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}
