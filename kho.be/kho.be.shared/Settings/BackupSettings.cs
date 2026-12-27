namespace kho.be.shared.Settings
{
    // Sao lưu sang bộ thứ hai (TT05 Đ30): khoá của bucket thứ hai đặt trong user-secrets, không ghi vào appsettings commit
    public class BackupSettings
    {
        public BackupSecondarySettings Secondary { get; set; } = new();
        // Dòng sổ phương tiện của bucket thứ hai (Mã phương tiện lưu trữ in vào nhật ký / biên bản)
        public int? StorageMediumId { get; set; }
        // Thư mục SQL Server ghi tệp .bak và API đọc lại được; trống thì lượt sao lưu Lỗi
        public string? DatabaseBackupPath { get; set; }
        // SQL Server ở máy khác API: đọc tệp .bak qua kết nối SQL (tài khoản cần quyền ADMINISTER BULK OPERATIONS), tệp dưới 2 GB
        public bool ReadDatabaseBackupViaSql { get; set; }
        // Chỉ chép object dưới prefix này của bucket chính (dev giới hạn để thử); trống là cả bucket
        public string? SourcePrefix { get; set; }
    }

    public class BackupSecondarySettings
    {
        // host[:port] hoặc URL đầy đủ
        public string Endpoint { get; set; } = String.Empty;
        public string AccessKey { get; set; } = String.Empty;
        public string SecretKey { get; set; } = String.Empty;
        public string Bucket { get; set; } = String.Empty;
        public bool UseSsl { get; set; } = true;
        public string Region { get; set; } = "us-east-1";
    }
}
