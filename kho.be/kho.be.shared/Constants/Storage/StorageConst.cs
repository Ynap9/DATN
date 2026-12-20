namespace kho.be.shared.Constants.Storage
{
    public static class StorageConst
    {

        public const string EMBEDDED_FILES_NAMESPACE = "kho.be.infrastructure.external.Storage.Files";
        public const string SIGNING_SAMPLE_FILE_NAME = "signing-sample.pdf";

        // Số lượt HEAD tối đa khi kiểm object còn không: MinIO sau Cloudflare trả 403 cho HEAD đầu tiên trên object mới
        public const int EXISTS_HEAD_ATTEMPTS = 2;
        // Kiểu Content-Disposition của link ký sẵn: tải về hoặc mở xem trong trình duyệt
        public const string DISPOSITION_ATTACHMENT = "attachment";
        public const string DISPOSITION_INLINE = "inline";

        // Chép tệp qua tệp tạm giữa hai bộ (sao lưu / phục hồi)
        public const int COPY_BUFFER_BYTES = 1024 * 1024;
        // Tệp lớn hơn ngưỡng tải từng phần: Cloudflare trước MinIO chặn yêu cầu trên 100 MB
        public const long MULTIPART_THRESHOLD_BYTES = 64L * 1024 * 1024;
        public const int MULTIPART_PART_BYTES = 16 * 1024 * 1024;
        // Số lần gửi một object / một phần khi máy chủ trả lỗi 5xx (Cloudflare trả 520 chập chờn, SDK không tự thử lại mã này)
        public const int PUT_ATTEMPTS = 3;
        public const int PUT_RETRY_DELAY_MILLISECONDS = 2000;
        public const string DEFAULT_CONTENT_TYPE = "application/octet-stream";
        private static readonly IReadOnlyDictionary<string, string> CONTENT_TYPES = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".zip"] = "application/zip",
            [".xml"] = "application/xml",
            [".json"] = "application/json",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
        };

        // Content type theo đuôi tệp (object chép giữa hai bộ không mang theo content type gốc)
        public static string ContentTypeOf(string objectKey) => CONTENT_TYPES.GetValueOrDefault(Path.GetExtension(objectKey), DEFAULT_CONTENT_TYPE);
    }
}
