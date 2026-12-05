namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostUserDto
    {
        public string UserId { get; set; } = String.Empty;
        public string UserName { get; set; } = String.Empty;
        public string? FullName { get; set; }
        public string Role { get; set; } = String.Empty;
        public List<GetListCostUserProjectDto> Items { get; set; } = new();
        public ViewCostUserTotalDto Summary { get; set; } = new();
    }
}
