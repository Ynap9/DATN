namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListCostUserDto
    {
        public string UserId { get; set; } = String.Empty;
        public string UserName { get; set; } = String.Empty;
        public string? FullName { get; set; }
        public string Role { get; set; } = String.Empty;
        public int ProjectCount { get; set; }
        public int HeldDocuments { get; set; }
        public int DoneCount { get; set; }
        public int NotDoneDocuments { get; set; }
        public decimal ActualAmount { get; set; }
        public decimal? CompanyAmount { get; set; }
        public decimal? Difference { get; set; }
    }
}
