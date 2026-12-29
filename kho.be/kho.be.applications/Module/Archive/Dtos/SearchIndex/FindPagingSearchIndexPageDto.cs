using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SearchIndex
{
    // Từ khoá khớp mã hồ sơ hoặc mã văn bản
    public class FindPagingSearchIndexPageDto : BaseRequestPagingDto
    {
        // SearchIndexConst.TEXT_SOURCE_*
        [FromQuery(Name = "source")]
        public int? Source { get; set; }
    }
}
