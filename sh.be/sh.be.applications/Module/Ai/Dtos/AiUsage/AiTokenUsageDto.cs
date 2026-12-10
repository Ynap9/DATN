namespace sh.be.applications.Module.Ai.Dtos.AiUsage
{
    public class AiTokenUsageDto
    {
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public int Calls { get; set; }
        // Số dòng sổ = số lượt gửi văn bản đi đọc
        public int ReadCount { get; set; }
        // Chỉ ngày có lượt gọi
        public List<AiTokenDayDto> Days { get; set; } = new();
        public List<AiTokenModelDto> Models { get; set; } = new();
    }
}
