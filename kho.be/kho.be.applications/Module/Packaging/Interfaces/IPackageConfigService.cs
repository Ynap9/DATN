using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Packaging.Dtos.PackageConfig;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Packaging.Interfaces
{
    public interface IPackageConfigService
    {
        List<GetListPackageTypeDropDownDto> GetPackageTypeDropDown();
        PagingResult<GetListPackageSchemaFieldDto> FindFieldPaging(FindPagingPackageSchemaFieldDto dto);
        ExportFileDto ExportExcelTemplate(ExportPackageExcelTemplateDto dto);
        List<ExcelSheetTemplateDto> GetTemplateSheets(int packageType, IReadOnlyCollection<int> metadataTypes);
        PackageVerifyConfig GetVerifyConfig(int packageType, List<int> metadataTypes);
    }
}
