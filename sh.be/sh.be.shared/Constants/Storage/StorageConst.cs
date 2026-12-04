namespace sh.be.shared.Constants.Storage
{
    public static class StorageConst
    {
        // Thư mục file nhúng (EmbeddedResource) của sh.be.infrastructure.external
        public const string EMBEDDED_FILES_NAMESPACE = "sh.be.infrastructure.external.Storage.Files";
        public const string SIGNING_SAMPLE_FILE_NAME = "signing-sample.pdf";
        // Số lượt HEAD tối đa khi kiểm object còn không: MinIO sau Cloudflare trả 403 cho HEAD đầu tiên trên object mới (.xlsx, .zip, .pdf…)
        public const int EXISTS_HEAD_ATTEMPTS = 2;
        // Kiểu Content-Disposition của link ký sẵn: tải về hoặc mở xem trong trình duyệt
        public const string DISPOSITION_ATTACHMENT = "attachment";
        public const string DISPOSITION_INLINE = "inline";
    }
}
