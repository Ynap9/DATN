namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListCostUserProjectDto
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = String.Empty;
        public int Status { get; set; }
        public int DocumentTypeId { get; set; }
        public string DocumentTypeName { get; set; } = String.Empty;
        public int HeldDocuments { get; set; }
        public int DoneCount { get; set; }
        public int Quantity { get; set; }
        public decimal? ActualAmount { get; set; }
        public decimal? CompanyAmount { get; set; }
    }
}
