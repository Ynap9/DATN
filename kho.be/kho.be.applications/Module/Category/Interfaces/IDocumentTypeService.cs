using kho.be.applications.Module.Category.Dtos.DocumentType;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Category.Interfaces
{
    public interface IDocumentTypeService
    {
        PagingResult<GetListDocumentTypeDto> FindPaging(FindPagingDocumentTypeDto dto);
        FindDocumentTypeByIdDto FindById(int id);
        List<ViewDocumentFieldDto> FindFields(int documentTypeId);
        List<ViewCommonFieldDto> FindCommonFields();
        void UpdateFields(int id, List<UpdateDocumentFieldDto> dtos);
        void CreateInternalField(int id, CreateInternalFieldDto dto);
        void UpdateInternalField(int fieldId, UpdateInternalFieldDto dto);
        void DeleteInternalField(int fieldId);
        void CopyFrom(int targetId, int sourceId);
    }
}
