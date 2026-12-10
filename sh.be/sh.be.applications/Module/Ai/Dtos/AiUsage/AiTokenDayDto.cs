namespace sh.be.applications.Module.Ai.Dtos.AiUsage
{
    public class AiTokenDayDto
    {
        public DateTime Date { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public int Calls { get; set; }
    }
}
