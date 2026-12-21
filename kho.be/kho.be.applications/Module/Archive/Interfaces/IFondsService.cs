using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Archive.Dtos.Fonds;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IFondsService
    {
        PagingResult<GetListFondsDto> FindPaging(FindPagingFondsDto dto);
        FindFondsByIdDto FindById(int id);
        List<GetListFondsForImportDto> FindOpenForImport();
        List<ViewFondsLanguageDto> FindLanguages();
        int Create(CreateFondsDto dto);
        void Update(int id, UpdateFondsDto dto);
        void Close(int id, CloseFondsDto dto);
        void UpdateClassificationType(int id, UpdateClassificationTypeDto dto);
        List<ViewFondsGroupDto> FindGroupTree(int fondsId);
        void CreateGroup(int fondsId, CreateFondsGroupDto dto);
        void UpdateGroup(int groupId, UpdateFondsGroupDto dto);
        void DeleteGroup(int groupId);
        void MoveGroup(int groupId, MoveFondsGroupDto dto);
        List<int> FindGroupWithDescendantIds(int groupId);
        List<ArchiveDossierGroupPathDto> FindGroupPath(int fondsId, int groupId);
    }
}
