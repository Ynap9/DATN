namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    // Một tệp đưa vào ZIP hồ sơ quá trình: object key trên kho tệp (hoặc hàm dựng lại tệp không lưu), dòng hiển thị và đường dẫn trong ZIP
    public class SubmissionProcessFileDto
    {
        public SubmissionProcessFileDto(string? objectKey, ProcessDossierFileDto view, Func<byte[]>? build = null)
        {
            ObjectKey = objectKey;
            View = view;
            Build = build;
        }

        public string? ObjectKey { get; }
        public ProcessDossierFileDto View { get; }
        public Func<byte[]>? Build { get; }
        public string? EntryName { get; set; }
    }
}
