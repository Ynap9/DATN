using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Phục hồi tệp: chọn hồ sơ, trống là mọi tệp của lượt (kể cả các lượt nền của lượt Gia tăng)
    public class RestoreBackupFilesDto
    {
        public int RunId { get; set; }
        public List<int>? DossierIds { get; set; }
        public Guid RequestId { get; set; }
    }
}
