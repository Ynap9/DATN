using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Category.Dtos.FormTemplate
{
    public class FindPagingFormTemplateDto : BaseRequestPagingDto
    {
        public int? Source { get; set; }
        public string? Module { get; set; }
    }
}
