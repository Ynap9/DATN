namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostProjectDto
    {
        public int ProjectId { get; set; }
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public bool IsQaEnabled { get; set; }
        public List<GetListCostProjectRowDto> Items { get; set; } = new();
        public ViewCostTotalDto Summary { get; set; } = new();
    }
}
