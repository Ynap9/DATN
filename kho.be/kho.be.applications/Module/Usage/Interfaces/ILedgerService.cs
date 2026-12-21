using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Usage.Dtos.Ledger;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface ILedgerService
    {
        PagingResult<ReaderLedgerDto> FindReaderLedger(FindPagingLedgerDto dto);
        PagingResult<RequestLedgerDto> FindReadRequestLedger(FindPagingLedgerDto dto);
        PagingResult<RequestLedgerDto> FindCopyRequestLedger(FindPagingLedgerDto dto);
        PagingResult<AuthLedgerDto> FindAuthLedger(FindPagingLedgerDto dto);
        ExportFileDto Export(ExportLedgerDto dto);
    }
}
