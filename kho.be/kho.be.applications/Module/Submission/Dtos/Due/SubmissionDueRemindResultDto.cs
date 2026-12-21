using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Due
{
    // Kết quả một lần job nhắc
    public class SubmissionDueRemindResultDto
    {
        public int AgencyCount { get; set; }
        public int NotifiedUserCount { get; set; }
        public int MailSentCount { get; set; }
    }
}
