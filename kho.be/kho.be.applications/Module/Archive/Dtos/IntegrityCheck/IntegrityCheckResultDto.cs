namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    // Kết quả đợt kiểm ghi vào ResultJson của tác vụ nền
    public class IntegrityCheckResultDto
    {
        public int RunId { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int ErrorCount { get; set; }
    }
}
