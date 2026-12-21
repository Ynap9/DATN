using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    public class SaveMinutesInputDto
    {
        public Dictionary<string, string?> Values { get; set; } = new();
    }
}
