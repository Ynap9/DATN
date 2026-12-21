using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.domain.Module.Disposal.Entities;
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
        void Retain(int itemId, RetainDisposalItemDto dto);
        void RetainByAppraisal(DisposalListItem item, string opinion);
        Dictionary<int, List<DisposalWarningDto>> FindWarnings(List<DisposalListItem> listItems);
        List<GetListDisposalListItemDto> FindItemViews(List<DisposalListItem> listItems);
        ExportFileDto ExportList(ExportDisposalListDto dto);
    }
}
