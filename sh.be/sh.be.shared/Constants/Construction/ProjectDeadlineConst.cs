namespace sh.be.shared.Constants.Construction
{
    public static class ProjectDeadlineConst
    {
        public const int NOTIFICATION_WARNING = 1;
        public const int NOTIFICATION_EXPIRED = 2;
        // Dự án đang nghiệm thu đã quá ngày kết thúc: job chỉ báo mail, không đổi trạng thái
        public const int NOTIFICATION_ACCEPTING_OVERDUE = 3;
        // Thông báo trong ứng dụng cho dự án đang nghiệm thu quá hạn chỉ phát ở ngày đầu quá hạn
        public const int ACCEPTING_OVERDUE_MILESTONE_DAYS_LEFT = -1;

        public static readonly IReadOnlyList<int> NOTIFICATION_TYPES = [NOTIFICATION_WARNING, NOTIFICATION_EXPIRED, NOTIFICATION_ACCEPTING_OVERDUE];

        // Mail lỗi thử lại mỗi ngày một lần, quá số lần này thì thôi: địa chỉ sai hoặc hộp gửi bị chặn mà gửi mãi thì bị tính là spam
        public const int MAX_MAIL_ATTEMPTS = 3;

        public const string RECURRING_JOB_ID = "project-deadline-check";
        public const string LOCK_NAME = "project-deadline-check";
    }
}
