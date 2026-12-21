using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    public class CreateMinutesSigningBatchDto
    {
        public List<int> MinutesIds { get; set; } = new();
        public int TemplateId { get; set; }
    }
}
