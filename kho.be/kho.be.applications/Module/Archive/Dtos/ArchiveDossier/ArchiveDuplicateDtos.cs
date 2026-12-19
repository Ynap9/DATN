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

    // Một bên của màn so trùng: mục lục hồ sơ và danh sách văn bản đủ (không phân trang)
    public class ArchiveDuplicateSideDto
    {
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string FondsCode { get; set; } = String.Empty;
        public int? AccessionNo { get; set; }
        public DateTime? AccessionDate { get; set; }
        public int DocumentCount { get; set; }
        public int TotalPage { get; set; }
        public List<ArchiveDuplicateDocumentDto> Documents { get; set; } = new();
    }

    public class ArchiveDuplicateDocumentDto
    {
        public int Id { get; set; }
        public int OrderNo { get; set; }
        // Đuôi docId ".1" để hai bên so theo cùng số thứ tự
        public string DocIdSuffix { get; set; } = String.Empty;
        public string DocId { get; set; } = String.Empty;
        public string? Subject { get; set; }
        public string? IssuedDate { get; set; }
        public string? NumberOfPage { get; set; }
        public string Sha256 { get; set; } = String.Empty;
        // Bên kia thiếu văn bản này hoặc khác trích yếu / ngày / số trang / SHA-256
        public bool IsDifferent { get; set; }
    }

    public class DecideArchiveDuplicateDto
    {
        // ArchiveConst.DUPLICATE_DECISION_*
        public int Decision { get; set; }
        public string Reason { get; set; } = String.Empty;
    }
}
