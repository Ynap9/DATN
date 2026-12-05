namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListCostProjectRowDto
    {
        public int DocumentTypeId { get; set; }
        public string DocumentTypeName { get; set; } = String.Empty;
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public string? Role { get; set; }
        public bool IsRemoved { get; set; }
        public int DocumentCount { get; set; }
        public int Quantity { get; set; }
        public decimal? ActualAmount { get; set; }
        public decimal? CompanyAmount { get; set; }
    }
}
