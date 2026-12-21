using kho.be.applications.Module.Submission.Dtos.Registration;

namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    // Kết quả gửi báo cáo: số người nhận chuông, số mail gửi được
    public class ViewSubmissionReportDto
    {
        public DateTime ReportedDate { get; set; }
        public int RecipientCount { get; set; }
        public int MailSentCount { get; set; }
    }
}
