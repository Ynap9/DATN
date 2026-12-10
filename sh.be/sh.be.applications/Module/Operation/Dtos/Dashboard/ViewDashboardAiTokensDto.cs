namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    // Token gọi AI trong kỳ trên mọi dự án, chỉ token, không quy ra tiền
    public class ViewDashboardAiTokensDto
    {
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public long TotalTokens { get; set; }
        public int Calls { get; set; }
        public int ReadCount { get; set; }
        public List<GetListDashboardAiTokenDayDto> Days { get; set; } = new();
        public List<GetListDashboardAiTokenModelDto> Models { get; set; } = new();
    }
}
