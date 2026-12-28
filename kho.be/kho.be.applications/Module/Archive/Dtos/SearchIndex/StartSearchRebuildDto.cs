namespace kho.be.applications.Module.Archive.Dtos.SearchIndex
{
    public class StartSearchRebuildDto
    {
        // Bấm lại cùng RequestId (lỗi mạng) trả lại lượt cũ
        public Guid RequestId { get; set; }
    }
}
