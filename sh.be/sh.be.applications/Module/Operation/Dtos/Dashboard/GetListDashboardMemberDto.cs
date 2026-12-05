namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardMemberDto
    {
        public string UserId { get; set; } = String.Empty;
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public int CheckedCount { get; set; }
        public int HoldingNotChecked { get; set; }
    }
}
