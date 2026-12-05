namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardProjectDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public bool IsQaEnabled { get; set; }
    }
}
