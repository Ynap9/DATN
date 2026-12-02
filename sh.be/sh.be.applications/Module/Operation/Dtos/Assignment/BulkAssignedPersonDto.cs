namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssignedPersonDto
    {
        public string UserId { get; set; } = String.Empty;
        public string? FullName { get; set; }
        public int Documents { get; set; }
        public int? AssignmentTicketId { get; set; }
        public List<int> QaTicketIds { get; set; } = new();
    }
}
