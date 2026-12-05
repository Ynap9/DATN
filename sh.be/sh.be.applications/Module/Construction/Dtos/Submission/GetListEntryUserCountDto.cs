namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class GetListEntryUserCountDto
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public int DocumentCount { get; set; }
        public int WorkingDays { get; set; }
    }
}
