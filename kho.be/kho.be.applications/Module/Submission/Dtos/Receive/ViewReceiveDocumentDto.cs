using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Một văn bản của hồ sơ Chờ duyệt với kết quả đánh giá
    public class ViewReceiveDocumentDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? Subject { get; set; }
        public string? NumberOfPage { get; set; }
        public List<string> Warnings { get; set; } = new();
        public int? Result { get; set; }
        public string? Reason { get; set; }
    }
}
