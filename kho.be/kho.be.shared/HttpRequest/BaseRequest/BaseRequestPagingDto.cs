using Microsoft.AspNetCore.Mvc;

namespace kho.be.shared.HttpRequest.BaseRequest
{
    public class BaseRequestPagingDto
    {
        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; }

        [FromQuery(Name = "pageNumber")]
        public int PageNumber { get; set; }

        private string? _keyword;
        [FromQuery(Name = "keyword")]
        public string? Keyword
        {
            get => _keyword;
            set => _keyword = value?.Trim();
        }

        public int GetSkip()
        {
            var skip = (PageNumber - 1) * PageSize;
            return skip < 0 ? 0 : skip;
        }
    }
}
