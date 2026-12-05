namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class DashboardManagedMemberDto
    {
        public string UserId { get; set; } = String.Empty;
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
    }
}
