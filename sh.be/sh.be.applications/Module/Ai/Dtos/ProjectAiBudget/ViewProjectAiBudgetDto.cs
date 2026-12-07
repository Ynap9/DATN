namespace sh.be.applications.Module.Ai.Dtos.ProjectAiBudget
{
    public class ViewProjectAiBudgetDto
    {
        public int ProjectId { get; set; }
        public long? TokenLimit { get; set; }
        public long UsedTokens { get; set; }
        public int ReadCount { get; set; }
        public int FailedCount { get; set; }
        public long AverageTokens { get; set; }
        public bool IsExhausted { get; set; }
    }
}
