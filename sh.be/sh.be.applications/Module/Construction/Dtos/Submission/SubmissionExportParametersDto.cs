using System.Text.Json;

namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    // Tham số tác vụ nền SUBMISSION_EXPORT_EXCEL / SUBMISSION_EXPORT_SHEET (ParametersJson)
    public class SubmissionExportParametersDto
    {
        // Người giữ văn bản được xuất, tính lúc tạo tác vụ như số "Sẽ xuất"; null là xuất đủ
        public string? RestrictedUserId { get; set; }
        // Excel: tên file tải về; Sheet: tên tab
        public string FileName { get; set; } = String.Empty;
        // Chỉ Excel: khoá file trên MinIO, sinh một lần lúc tạo tác vụ
        public string? ObjectKey { get; set; }
        // DTO xuất route gửi lên, kiểu theo Kind
        public JsonElement Request { get; set; }
    }
}
