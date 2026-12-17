namespace kho.be.applications.Module.Archive.Dtos.PreservationEvent
{
    public class ViewPreservationEventDto
    {
        public long Id { get; set; }
        public DateTime EventDate { get; set; }
        public string EventType { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int ObjectType { get; set; }
        public int ObjectId { get; set; }
        public string ObjectLabel { get; set; } = String.Empty;
        public string AgentName { get; set; } = String.Empty;
        public string? Detail { get; set; }
        public int Outcome { get; set; }
    }
}
