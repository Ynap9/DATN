namespace kho.be.applications.Base.Dtos.Health
{
    public class SystemHealthComponentDto
    {
        public string Name { get; set; } = String.Empty;
        public string Status { get; set; } = String.Empty;
        public long DurationMs { get; set; }
        public string? Description { get; set; }
    }
}
