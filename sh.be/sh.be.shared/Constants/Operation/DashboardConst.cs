using sh.be.shared.Constants.Construction;

namespace sh.be.shared.Constants.Operation
{
    public static class DashboardConst
    {
        public const int TOP_LIMIT = 5;
        public const string ROLE_MISMATCH_MESSAGE = "Trang chủ này không dành cho vai trò của bạn";
        // Tên thay thế khi sổ token trỏ tới model không còn dòng
        public const string UNKNOWN_AI_MODEL_NAME_FORMAT = "Model #{0}";

        // Tiền công chỉ cộng dự án Đang triển khai / Đang nghiệm thu / Đã xong / Lưu trữ; dự án Hết hạn không tính tiền
        public static readonly IReadOnlyList<int> COST_PROJECT_STATUSES = [ProjectConst.DOING, ProjectConst.ACCEPTING, ProjectConst.DONE, ProjectConst.ARCHIVED];
        public const int COST_MAX_PAGE_SIZE = 200;
        public const string COST_PAGE_SIZE_MESSAGE = "pageSize phải từ 1 đến 200";
        public const string COST_STATUS_MESSAGE = "statuses chỉ gồm Đang triển khai, Đang nghiệm thu, Đã xong, Hết hạn, Lưu trữ";
        public const string COST_ROLE_MESSAGE = "role phải là Data hoặc QA";
    }
}
