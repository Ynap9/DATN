namespace kho.be.applications.Module.Archive.Dtos.IntegrityCheck
{
    public class GetListFondsCheckStatusDto
    {
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        // Hồ sơ thuộc diện kiểm (Đang lưu, Xem xét hủy)
        public int DossierCount { get; set; }
        // Ngày kết thúc của đợt Hoàn thành mới nhất có phông
        public DateTime? LastCheckedDate { get; set; }
        public bool IsOverdue { get; set; }
    }
}
