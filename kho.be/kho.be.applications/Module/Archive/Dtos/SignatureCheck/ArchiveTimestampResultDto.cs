namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class ArchiveTimestampResultDto
    {
        public int DoneCount { get; set; }
        public int ErrorCount { get; set; }
        // Vài lỗi đầu để người dùng biết văn bản nào chưa gia hạn được
        public List<string> Errors { get; set; } = [];
    }
}
