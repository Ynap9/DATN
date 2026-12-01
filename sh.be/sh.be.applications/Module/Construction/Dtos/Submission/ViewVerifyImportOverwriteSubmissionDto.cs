namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ViewVerifyImportOverwriteSubmissionDto
    {
        public int TotalOverWriteCount { get; set; }
        public int TotalSkippedChecked { get; set; }
        public int ReQaCount { get; set; }
        public int UnmatchedRowCount { get; set; }
        public int SheetRowCount { get; set; }
        public List<OutOfEnumFieldDto> OutOfEnum { get; set; } = new();
    }
}
