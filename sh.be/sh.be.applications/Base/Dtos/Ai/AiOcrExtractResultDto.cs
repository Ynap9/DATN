namespace sh.be.applications.Base.Dtos.Ai
{
    public class AiOcrExtractResultDto
    {
        public bool Ok { get; set; }
        public Dictionary<string, string> Values { get; set; } = [];
        public List<string> Missing { get; set; } = [];
        public int PageCount { get; set; }
        public List<int> PagesSent { get; set; } = [];
        public AiOcrTokensDto Tokens { get; set; } = new();
        public int ElapsedMs { get; set; }
        public int Attempts { get; set; }
        public string? RawText { get; set; }
        public string? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
        public bool Retryable { get; set; }
        public List<string> Warnings { get; set; } = [];
    }

    public class AiOcrTokensDto
    {
        public int Input { get; set; }
        public int Output { get; set; }
    }
}
