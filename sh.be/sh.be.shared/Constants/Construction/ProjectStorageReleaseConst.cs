namespace sh.be.shared.Constants.Construction
{
    // Giải phóng kho: xoá PDF gốc trên MinIO của văn bản đã ký ở dự án Đã xong, giữ bản ký làm bản duy nhất, xong thì dự án chuyển Lưu trữ
    public static class ProjectStorageReleaseConst
    {
        // Mỗi dự án chỉ một tác vụ giải phóng chạy
        public const string EXCLUSIVE_KEY_FORMAT = "PROJECT_STORAGE_RELEASE:{0}";
        // Báo tiến độ sau mỗi ngần này link
        public const int BATCH_SIZE = 100;
        public const string PROGRESS_FORMAT = "Đã giải phóng {0}/{1} file · bỏ qua {2}";

        // Phân loại một link (nhiều văn bản cùng link = 1 file) khi giải phóng
        public const int LINK_RELEASABLE = 1;
        public const int LINK_RELEASED = 2;
        public const int LINK_EXTERNAL = 3;
        public const int LINK_SHARED = 4;
        public const int LINK_UNSIGNED = 5;

        public const string ADMIN_ONLY_MESSAGE = "Chỉ Admin được giải phóng kho";
        public const string SOURCE_RELEASED_MESSAGE = "File gốc đã giải phóng, giữ bản ký cũ";
        public const string ARCHIVED_SAMPLE_MESSAGE = "Dự án đã lưu trữ, không bốc / chấm mẫu được";
        public const string ARCHIVED_STATUS_CHANGE_MESSAGE = "Dự án đã lưu trữ, không đổi trạng thái được";
        public const string ARCHIVED_STATUS_NAME = "Lưu trữ";
    }
}
