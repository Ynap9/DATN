using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.DigitalSignature.Dtos.Template;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    public interface ITemplateService
    {
        PagingResult<GetListTemplateDto> FindPaging(FindPagingTemplateDto dto);
        FindTemplateByIdDto FindById(int id);
        ExportFileDto GetSampleFile();
        FindTemplateByIdDto Create(CreateTemplateDto dto);
        void Update(int id, UpdateTemplateDto dto);
        Task<FindTemplateByIdDto> UpdateConfig(int id, UpdateConfigTemplateDto dto);
        Task Delete(int id);
    }
}
