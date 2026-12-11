namespace kho.be.shared.HttpRequest.BaseRequest
{
    public static class PagingParameter
    {
        // pageSize = -1 lấy hết, không phân trang
        public const int DefaultPageSize = -1;
    }

    public static class PagingExtension
    {
        public static IQueryable<T> Paging<T>(this IQueryable<T> query, BaseRequestPagingDto input)
        {
            if (input.PageSize != PagingParameter.DefaultPageSize)
            {
                query = query.Skip(input.GetSkip()).Take(input.PageSize);
            }
            return query;
        }
    }
}
