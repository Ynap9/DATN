namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssignmentResultDto
    {
        public string Role { get; set; } = String.Empty;
        public int AssignedDocuments { get; set; }
        public int UnassignedDocuments { get; set; }
        public List<int> AssignmentTicketIds { get; set; } = new();
        public List<int> QaTicketIds { get; set; } = new();
        public List<BulkAssignedPersonDto> Persons { get; set; } = new();
    }
}
