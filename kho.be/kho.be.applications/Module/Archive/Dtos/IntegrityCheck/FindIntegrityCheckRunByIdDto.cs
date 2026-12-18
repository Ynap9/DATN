namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class FindIntegrityCheckRunByIdDto : GetListIntegrityCheckRunDto
    {
        public int PlanId { get; set; }
        public string? Proposal { get; set; }
        // Số lỗi chưa xử lý, để màn biết đợt còn lỗi cần khắc phục
        public int PendingErrorCount { get; set; }
    }
}
