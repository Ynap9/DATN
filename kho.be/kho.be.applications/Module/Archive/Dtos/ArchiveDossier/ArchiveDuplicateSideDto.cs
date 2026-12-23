namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    // Một bên của màn so trùng: mục lục hồ sơ và danh sách văn bản đủ (không phân trang)
    public class ArchiveDuplicateSideDto
    {
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string FondsCode { get; set; } = String.Empty;
        // Mức công bố của bên này: tiếp nhận thay thế thì hồ sơ mới về Ẩn, FE nhắc đề xuất công bố lại
        public int PublishLevel { get; set; }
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
        // Cùng tệp với văn bản cùng số thứ tự bên kia, tính cả phiên bản trước khi ký lại / gia hạn dấu thời gian
        public bool IsSameFile { get; set; }
        // Bên kia thiếu văn bản này hoặc khác trích yếu / ngày / số trang / tệp
        public bool IsDifferent { get; set; }
    }
}
