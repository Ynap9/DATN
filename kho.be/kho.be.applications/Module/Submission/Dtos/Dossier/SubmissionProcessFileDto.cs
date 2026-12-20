namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    // Một tệp đưa vào ZIP hồ sơ quá trình: object key trên kho tệp, dòng hiển thị và đường dẫn trong ZIP
    public class SubmissionProcessFileDto
    {
        public SubmissionProcessFileDto(string? objectKey, ProcessDossierFileDto view)
        {
            ObjectKey = objectKey;
            View = view;
        }

        public string? ObjectKey { get; }
        public ProcessDossierFileDto View { get; }
        public string? EntryName { get; set; }
    }
}
