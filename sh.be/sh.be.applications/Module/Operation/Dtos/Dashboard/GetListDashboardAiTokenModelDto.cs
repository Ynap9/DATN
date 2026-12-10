namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardAiTokenModelDto
    {
        public int AiModelId { get; set; }
        public string ModelName { get; set; } = String.Empty;
        public string? ProviderName { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public int Calls { get; set; }
        public int ReadCount { get; set; }
    }
}
