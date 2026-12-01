namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ViewVerifyImportBlankSubmissionDto
    {
        public int TotalBlankCount { get; set; }
        public int TotalFieldCount { get; set; }
        public int ReQaCount { get; set; }
        public int UnmatchedRowCount { get; set; }
        public int SheetRowCount { get; set; }
        public List<OutOfEnumFieldDto> OutOfEnum { get; set; } = new();
    }
}
