namespace sh.be.shared.Constants.Construction
{
    public static class ProjectConst
    {
        public const int DOING = 2;
        public const int ACCEPTING = 3;
        public const int DONE = 4;
        public const int EXPIRED = 5;
        // Lưu trữ: dự án Đã xong đã giải phóng PDF gốc của văn bản đã ký; chỉ Admin thao tác, không mở lại
        public const int ARCHIVED = 6;

        public static readonly IReadOnlyList<int> STATUSES = [DOING, ACCEPTING, DONE, EXPIRED, ARCHIVED];
        public static readonly IReadOnlyList<int> DEADLINE_STATUSES = [DOING, ACCEPTING, EXPIRED];
        // Dự án nhận trường mới của metadata; Đang nghiệm thu / Đã xong đã chốt nên bỏ qua (Task 74.7)
        public static readonly IReadOnlyList<int> NEW_FIELD_STATUSES = [DOING, EXPIRED];
        public static readonly IReadOnlyList<int> ACCEPTANCE_START_STATUSES = [DOING];
        public static readonly IReadOnlyList<int> SIGNABLE_STATUSES = [ACCEPTING, DONE];
        // Dự án còn sửa thành viên được (thêm / gỡ, đổi vai trò người dùng thì gỡ dòng ở đây); Đã xong / Hết hạn giữ nguyên
        public static readonly IReadOnlyList<int> MEMBER_OPEN_STATUSES = [DOING, ACCEPTING];

        public const int DEFAULT_DEADLINE_WARNING_DAYS = 3;

        public const int ACCEPTANCE_REASON_MIN = 10;
        public const int ACCEPTANCE_REASON_MAX = 1000;
    }
}
