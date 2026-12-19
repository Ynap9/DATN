namespace kho.be.applications.Module.Usage.Dtos.PublishRequest
{
    public class CreatePublishRequestResultDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        // Người duyệt hạ mức: đề xuất tự duyệt ngay
        public bool AutoApproved { get; set; }
        public int AppliedCount { get; set; }
        public int SkippedCount { get; set; }
    }
}
