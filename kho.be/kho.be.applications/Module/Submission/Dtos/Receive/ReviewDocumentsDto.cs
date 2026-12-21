using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    public class ReviewDocumentDto
    {
        public int DocumentId { get; set; }
        // REVIEW_RESULT_*
        public int Result { get; set; }
        public string? Reason { get; set; }
    }

    public class ReviewDocumentsDto
    {
        public List<ReviewDocumentDto> Items { get; set; } = new();
    }
}
