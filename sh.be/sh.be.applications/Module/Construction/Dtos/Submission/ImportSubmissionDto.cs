namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ImportSubmissionDto
    {
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public string FileColumnImport { get; set; } = String.Empty;
        public string LinkColumnImport { get; set; } = String.Empty;
        public string ProfileRange { get; set; } = String.Empty;
        public string Box { get; set; } = String.Empty;
        public string PageCountColumn { get; set; } = String.Empty;
        public int StartColumn { get; set; } = 1;
        // Chỉ import chạy nền dùng: gửi lại cùng mã trả đúng tác vụ cũ, không gửi thì máy chủ tự sinh
        public Guid? RequestId { get; set; }
    }
}
