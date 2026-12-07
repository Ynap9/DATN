namespace sh.be.applications.Module.Ai.Dtos.ProjectAiBudget
{
    public class ProjectAiUsageDto
    {
        public long UsedTokens { get; set; }
        public int ReadCount { get; set; }
        public int FailedCount { get; set; }
        // Số lượt đọc có tốn token, làm mẫu số cho trung bình
        public int TokenReadCount { get; set; }
    }
}
