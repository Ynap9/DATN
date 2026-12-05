namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListCostProjectDto
    {
        public int ProjectId { get; set; }
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public bool IsQaEnabled { get; set; }
        public int DataMembers { get; set; }
        public int QaMembers { get; set; }
        public int TotalDocuments { get; set; }
        public int CheckedDocuments { get; set; }
        public decimal CheckedPercent { get; set; }
        public int? QaPassedDocuments { get; set; }
        public decimal? ActualAmount { get; set; }
        public decimal? CompanyAmount { get; set; }
        public decimal? Difference { get; set; }
    }
}
