using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Đánh Không đạt cả hồ sơ (Failed) hoặc bỏ đánh giá cả hồ sơ
    public class ReviewDossierDto
    {
        public bool Failed { get; set; }
        public string? Reason { get; set; }
    }
}
