namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class BulkAssignmentPreviewDto : BulkAssignmentSummaryDto
    {
        public List<BulkAssignmentPersonDto> Persons { get; set; } = new();
        public int UnassignedDocuments { get; set; }
        public int SkippedSameAsEntry { get; set; }
        public bool CanSave { get; set; }
        public List<string> BlockReasons { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public string PreviewToken { get; set; } = String.Empty;
    }
}
