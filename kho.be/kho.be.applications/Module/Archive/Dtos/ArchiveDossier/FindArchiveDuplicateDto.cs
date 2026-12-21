namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class FindArchiveDuplicateDto
    {
        public ArchiveDuplicateSideDto New { get; set; } = new();
        public ArchiveDuplicateSideDto? Old { get; set; }
        // So tệp theo SHA-256 từng cặp văn bản cùng số thứ tự: Giống hết / Giống một phần / Khác hẳn; null khi hồ sơ cũ không còn
        public int? CompareResult { get; set; }
        public string? CompareResultName { get; set; }
        // RECORDSTATUS của gói chứa hồ sơ mới (NEW khi gói không khai)
        public string RecordStatus { get; set; } = String.Empty;
        // Lựa chọn gợi ý chọn sẵn; null khi hồ sơ cũ không còn hoặc hồ sơ mới đã quyết
        public int? SuggestedDecision { get; set; }
        // Mã hồ sơ mới nếu chọn Thêm phụ tố, tính lúc xem; lúc quyết tính lại
        public string? SuffixFileCode { get; set; }
        // Còn chờ quyết: hồ sơ nạp gói Chờ xử lý trùng, hoặc hồ sơ thu nộp Chờ duyệt chưa ghi lựa chọn
        public bool Undecided { get; set; }
    }
}
