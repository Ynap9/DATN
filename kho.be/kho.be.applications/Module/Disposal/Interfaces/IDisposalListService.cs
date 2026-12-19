using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Interfaces
{
    public interface IDisposalListService
    {
        void AddForDuplicate(int oldDossierId, int newDossierId);
        Task<DisposalScanResultDto> ScanExpired();
        PagingResult<GetListDisposalListItemDto> FindListPaging(FindPagingDisposalListDto dto);
        List<int> FindListYears();
        void UpdateNote(int itemId, UpdateDisposalNoteDto dto);
        DisposalExtendFormDto FindExtendForm(int itemId);
        void ExtendItem(int itemId, ExtendDisposalItemDto dto);
        ExportFileDto ExportList(ExportDisposalListDto dto);
    }
}
