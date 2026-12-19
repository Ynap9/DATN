using kho.be.applications.Module.Category.Dtos.FormTemplate;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Category.Interfaces
{
    public interface IFormTemplateService
    {
        PagingResult<GetListFormTemplateDto> FindPaging(FindPagingFormTemplateDto dto);
        FindFormTemplateByCodeDto FindByCode(string code);
        void UpdateTexts(string code, UpdateFormTemplateTextsDto dto);
        byte[] Preview(string code, PreviewFormTemplateDto dto);
        byte[] Render(string code, IReadOnlyDictionary<string, object?> data);
        byte[] RenderDocx(string code, IReadOnlyDictionary<string, object?> data);
    }
}
