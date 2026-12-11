namespace kho.be.applications.Base.Dtos.Health
{
    public class SystemHealthDto
    {
        public string Status { get; set; } = String.Empty;
        public DateTimeOffset CheckedAt { get; set; }
        public long TotalDurationMs { get; set; }
        public List<SystemHealthComponentDto> Components { get; set; } = [];
    }
}
