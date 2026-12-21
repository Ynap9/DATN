using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Phục hồi cơ sở dữ liệu làm bằng SQL Server ngoài hệ thống: ghi ngày, kết quả (người là tài khoản ghi)
    public class RecordDatabaseRestoreDto
    {
        public DateTime RestoredDate { get; set; }
        public string? Result { get; set; }
    }
}
