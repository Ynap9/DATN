namespace kho.be.shared.Constants.Archive
{
    public static class FileLinkConst
    {
        // Tệp có ở từ chừng này hồ sơ Đang lưu cùng phông trở lên mới coi là tệp thuộc nhiều hồ sơ
        public const int MIN_SHARED_DOSSIER_COUNT = 2;
        public const int REASON_MAX_LENGTH = ArchiveConst.DECISION_NOTE_MAX_LENGTH;

        public const string EVENT_SET_ORIGINAL_FORMAT = "Đặt hồ sơ gốc {0} cho tệp {1} · {2}";
        public const string EVENT_REMOVE_ORIGINAL_FORMAT = "Gỡ hồ sơ gốc {0} · hồ sơ chuyển Xem xét hủy";
        public const string REMOVE_REASON_DISPOSAL = "Hồ sơ gốc chuyển Xem xét hủy";
        public const string EVENT_REMOVE_DESTROYED_FORMAT = "Gỡ hồ sơ gốc {0} · bản gốc đã huỷ";
        public const string REMOVE_REASON_DESTROYED = "Bản gốc đã huỷ theo quyết định";
        public const string AUDIT_SET_ORIGINAL_FORMAT = "Đặt hồ sơ gốc {0} cho tệp {1}";
    }
}
