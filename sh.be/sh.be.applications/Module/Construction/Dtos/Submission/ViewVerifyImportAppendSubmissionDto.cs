namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ViewVerifyImportAppendSubmissionDto
    {
        public int TotalDataFields { get; set; }
        public int TotalAppendRowCount { get; set; }
        public int TotalPageCount { get; set; }
        public int TotalFieldCount { get; set; }
        public int TotalSubmission { get; set; }
        public int TotalSubmissionGoogleSheet { get; set; }
        public int FileNameOnlyMatchCount { get; set; }
        public List<OutOfEnumFieldDto> OutOfEnum { get; set; } = new();
    }
}
