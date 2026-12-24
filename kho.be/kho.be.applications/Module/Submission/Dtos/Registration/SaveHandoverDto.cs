namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Phần viên chức nhập của Biên bản thu nộp khi nộp trực tiếp (TT05 Đ22.2đ); lưu nguyên vào HandoverJson
    public class SaveHandoverDto
    {
        public string? SymbolNo { get; set; }
        public string? PlaceName { get; set; }
        public DateTime? HandoverTime { get; set; }
        public int? DeviceCount { get; set; }
        public string? DeviceDescription { get; set; }
        public string? DeliveredBy { get; set; }
        public string? ReceivedBy { get; set; }
        public string? Note { get; set; }
    }
}
