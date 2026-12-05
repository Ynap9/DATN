namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardEntryUserDto
    {
        public string UserId { get; set; } = String.Empty;
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public int DocumentCount { get; set; }
    }
}
