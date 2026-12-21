using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Văn bản phê duyệt cơ quan nộp xem ở chi tiết đăng ký: chỉ văn bản lưu trữ đã ký
    public class ViewAgencyMinutesDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool NeedAgencySign { get; set; }
        public bool HasAgencySignedFile { get; set; }
    }
}
