namespace kho.be.shared.HttpRequest.BaseRequest
{
    public class PagingResult<T>
    {
        public IEnumerable<T> Items { get; set; } = [];
        public int TotalItems { get; set; }
        public object? CustomData { get; set; }
    }
}
