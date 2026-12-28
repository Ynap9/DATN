using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Usage.Dtos.SearchKeyword;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface ISearchKeywordService
    {
        void Add(string? keyword, int searchTab, int pageNumber, int resultCount);
        List<string> FindPopular(string keyword);
        PagingResult<ViewSearchKeywordDto> FindPaging(FindPagingSearchKeywordDto dto);
        List<SearchKeywordUserDto> FindUsers();
        ExportFileDto Export(FindPagingSearchKeywordDto dto);
        void PurgeExpired();
    }
}
