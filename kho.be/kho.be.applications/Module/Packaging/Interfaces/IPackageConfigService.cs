using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Packaging.Dtos.PackageConfig;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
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
        Dictionary<(string Group, string Code), string> FindCodeNames(List<string> codeGroups);
        string? FindCodeName(Dictionary<(string Group, string Code), string> codeNames, string? codeGroup, string? code);
        Dictionary<string, string> BuildDossierElementValues(ArchiveDossier dossier);
        PackageFieldValidationResult ValidateFields(int packageType, IEnumerable<PackageSchemaField> fields, Func<string, string> getValue, Dictionary<string, HashSet<string>> codesByGroup, string? packageCode);
        string[] GetDateFormats(int packageType, string elementName);
    }
}
