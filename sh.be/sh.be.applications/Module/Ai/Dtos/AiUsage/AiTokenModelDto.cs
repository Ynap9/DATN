namespace sh.be.applications.Module.Ai.Dtos.AiUsage
{
    public class AiTokenModelDto
    {
        public int AiModelId { get; set; }
        // null khi không còn dòng model (dữ liệu hỏng); tên đã xoá mềm vẫn trả
        public string? ModelName { get; set; }
        public string? ProviderName { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public int Calls { get; set; }
        public int ReadCount { get; set; }
    }
}
