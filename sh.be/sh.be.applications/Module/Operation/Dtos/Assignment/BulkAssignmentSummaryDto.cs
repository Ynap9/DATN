namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssignmentSummaryDto
    {
        public string Role { get; set; } = String.Empty;
        public int AvailableDocuments { get; set; }
        public int AvailableBoxes { get; set; }
        public int AvailableProfiles { get; set; }
        public int InPoolDocuments { get; set; }
        public bool CanUseBox { get; set; }
        public bool CanUseProfile { get; set; }
    }
}
