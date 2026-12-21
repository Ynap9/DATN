namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class StartArchiveTimestampDto
    {
        // Bấm lại cùng RequestId (lỗi mạng) trả lại tác vụ cũ
        public Guid RequestId { get; set; }
        public List<int> DocumentIds { get; set; } = [];
    }
}
