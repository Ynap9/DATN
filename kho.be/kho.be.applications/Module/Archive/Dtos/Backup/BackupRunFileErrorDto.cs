using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Một tệp lỗi của lượt Không đạt: thiếu hoặc lệch dung lượng trên bộ thứ hai
    public class BackupRunFileErrorDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public long PrimarySize { get; set; }
        public long? SecondarySize { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
    }
}
