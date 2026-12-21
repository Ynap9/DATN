using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Due
{
    public class FindPagingSubmissionDueDto : BaseRequestPagingDto
    {
        // Quá hạn / Đến hạn / Đã có đăng ký / Chưa đến hạn (SubmissionDueConst); trống là tất cả
        public int? Status { get; set; }
    }

    // Một cơ quan nộp: năm tài liệu cần nộp tiếp, hạn nộp vào lưu trữ lịch sử, trạng thái
    public class ViewSubmissionDueDto
    {
        public int AgencyId { get; set; }
        public string AgencyCode { get; set; } = String.Empty;
        public string AgencyName { get; set; } = String.Empty;
        public string? Email { get; set; }
        // Năm tài liệu lớn nhất đã đăng ký nộp; null khi cơ quan chưa có đăng ký nào
        public int? LastArchiveYear { get; set; }
        public string? LastRegistrationCode { get; set; }
        public int DueYear { get; set; }
        public DateTime Deadline { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? LastDueRemindedDate { get; set; }
    }

    // Kết quả một lần job nhắc
    public class SubmissionDueRemindResultDto
    {
        public int AgencyCount { get; set; }
        public int NotifiedUserCount { get; set; }
        public int MailSentCount { get; set; }
    }
}
