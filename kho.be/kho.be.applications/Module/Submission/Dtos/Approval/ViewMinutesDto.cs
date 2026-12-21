using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Một văn bản phê duyệt: trạng thái ký và các ô nhập tay (giá trị đã lưu, chưa lưu thì giá trị gợi ý)
    public class ViewMinutesDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public bool HasFile { get; set; }
        public bool HasSignedFile { get; set; }
        public bool HasAgencySignedFile { get; set; }
        // Biên bản giao nhận / trả lại: cơ quan nộp ký lại sau lưu trữ (TT05 Đ25.5)
        public bool NeedAgencySign { get; set; }
        // Lô ký gần nhất đã tạo cho văn bản (mở màn Ký số theo lô)
        public int? SigningBatchId { get; set; }
        public string? SignedByName { get; set; }
        public DateTime? SignedDate { get; set; }
        public string? AgencySignedByName { get; set; }
        public DateTime? AgencySignedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public List<MinutesInputFieldDto> Fields { get; set; } = new();
    }

    public class MinutesInputFieldDto
    {
        public string Key { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public bool Required { get; set; }
        public string? Value { get; set; }
        // Chưa lưu: Value là giá trị hệ thống gợi ý
        public bool IsSaved { get; set; }
    }
}
