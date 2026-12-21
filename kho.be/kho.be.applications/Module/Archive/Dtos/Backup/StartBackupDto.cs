using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // "Sao lưu ngay" của viên chức: chỉ loại Gia tăng / Đầy đủ hằng tháng
    public class StartBackupDto
    {
        public int Kind { get; set; }
        public Guid RequestId { get; set; }
    }
}
