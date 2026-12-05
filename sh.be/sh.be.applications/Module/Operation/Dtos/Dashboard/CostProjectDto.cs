namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class CostProjectDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public bool IsQaEnabled { get; set; }
        public DateTime? EndedAt { get; set; }
        public int TotalDocuments { get; set; }
        public int CheckedDocuments { get; set; }
        public int QaPassedDocuments { get; set; }
    }
}
