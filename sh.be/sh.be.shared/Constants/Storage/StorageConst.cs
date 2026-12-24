namespace sh.be.shared.Constants.Storage
{
    public static class StorageConst
    {
        // Thư mục file nhúng (EmbeddedResource) của sh.be.infrastructure.external
        public const string EMBEDDED_FILES_NAMESPACE = "sh.be.infrastructure.external.Storage.Files";
        public const string SIGNING_SAMPLE_FILE_NAME = "signing-sample.pdf";
        // Số lượt HEAD tối đa khi kiểm object còn không: MinIO sau Cloudflare trả 403 cho HEAD đầu tiên trên object mới (.xlsx, .zip, .pdf…)
        public const int EXISTS_HEAD_ATTEMPTS = 2;
        // MinIO sau Cloudflare chặn thân request > 100 MB: object lớn hơn một phần thì tải lên nhiều phần, mỗi phần cỡ này
        public const int MULTIPART_PART_SIZE_BYTES = 50 * 1024 * 1024;
        // Số phần gửi cùng lúc: mỗi phần giữ một bộ đệm cỡ trên trong RAM
        public const int MULTIPART_PARALLEL_PARTS = 4;
        public const int TEMP_FILE_BUFFER_BYTES = 81920;
        // Đọc / ghi object lỗi đường truyền (Cloudflare 5xx, luồng đứt giữa chừng) thì thử lại, giãn cách tăng dần theo lượt
        public const int TRANSFER_ATTEMPTS = 3;
        public const int TRANSFER_RETRY_DELAY_MS = 2000;
        // Kiểu Content-Disposition của link ký sẵn: tải về hoặc mở xem trong trình duyệt
        public const string DISPOSITION_ATTACHMENT = "attachment";
        public const string DISPOSITION_INLINE = "inline";
    }
}
