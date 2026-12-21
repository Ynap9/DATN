using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Due
{
    public class FindPagingSubmissionDueDto : BaseRequestPagingDto
    {
        // Quá hạn / Đến hạn / Đã có đăng ký / Chưa đến hạn (SubmissionDueConst); trống là tất cả
        public int? Status { get; set; }
    }
}
