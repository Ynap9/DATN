namespace kho.be.shared.Constants.Storage
{
    public static class StorageConst
    {
        // Thư mục trong bucket kho: gói nộp vào, gói lưu trữ, gói khai thác, bản sao lưu
        public const string PREFIX_SIP = "sip/";
        public const string PREFIX_AIP = "aip/";
        public const string PREFIX_DIP = "dip/";
        public const string PREFIX_BACKUP = "backup/";

        // Số lượt HEAD tối đa khi kiểm object còn không: MinIO sau Cloudflare trả 403 cho HEAD đầu tiên trên object mới
        public const int EXISTS_HEAD_ATTEMPTS = 2;
        // Kiểu Content-Disposition của link ký sẵn: tải về hoặc mở xem trong trình duyệt
        public const string DISPOSITION_ATTACHMENT = "attachment";
        public const string DISPOSITION_INLINE = "inline";
    }
}
