using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Phần viên chức nhập của biên bản sao lưu (PL VII mẫu 03) và đề xuất khắc phục khi Không đạt (TT05 Đ30.3d)
    public class UpdateBackupRunReportDto
    {
        public string? Location { get; set; }
        public string? ProposedFix { get; set; }
        public string? Result { get; set; }
    }
}
