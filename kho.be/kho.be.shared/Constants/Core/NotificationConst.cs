namespace kho.be.shared.Constants.Core
{
    public static class NotificationConst
    {
        public const string TYPE_BACKGROUND_TASK_DONE = "BACKGROUND_TASK_DONE";
        public const string TYPE_BACKGROUND_TASK_FAILED = "BACKGROUND_TASK_FAILED";
        public const string TYPE_ARCHIVE_DUPLICATE_PENDING = "ARCHIVE_DUPLICATE_PENDING";
        public const string TYPE_ARCHIVE_DISPOSAL_REVIEW = "ARCHIVE_DISPOSAL_REVIEW";
        public const string TYPE_ARCHIVE_AIP_FAILED = "ARCHIVE_AIP_FAILED";
        public const string TYPE_HOLIDAY_GENERATED = "HOLIDAY_GENERATED";
        public const string TYPE_INTEGRITY_CHECK_ERRORS = "INTEGRITY_CHECK_ERRORS";
        public const string TYPE_PUBLISH_REQUEST_CREATED = "PUBLISH_REQUEST_CREATED";
        public const string TYPE_PUBLISH_REQUEST_DECIDED = "PUBLISH_REQUEST_DECIDED";
        public const string TYPE_SUBMISSION_REGISTRATION_SUBMITTED = "SUBMISSION_REGISTRATION_SUBMITTED";
        public const string TYPE_SUBMISSION_REGISTRATION_RETURNED = "SUBMISSION_REGISTRATION_RETURNED";
        public const string TYPE_SUBMISSION_REGISTRATION_AGREED = "SUBMISSION_REGISTRATION_AGREED";
        public const string TYPE_SUBMISSION_REGISTRATION_REJECTED = "SUBMISSION_REGISTRATION_REJECTED";
        public const string TYPE_SUBMISSION_PACKAGE_CHECKED = "SUBMISSION_PACKAGE_CHECKED";
        public const string TYPE_SUBMISSION_READY_TO_RECEIVE = "SUBMISSION_READY_TO_RECEIVE";
        public const string TYPE_SUBMISSION_RECEIVED = "SUBMISSION_RECEIVED";
        public const string TYPE_SUBMISSION_SUBMITTED_FOR_APPROVAL = "SUBMISSION_SUBMITTED_FOR_APPROVAL";
        public const string TYPE_SUBMISSION_APPROVED = "SUBMISSION_APPROVED";
        public const string TYPE_SUBMISSION_SENT_BACK = "SUBMISSION_SENT_BACK";
        public const string TYPE_SUBMISSION_REPORTED = "SUBMISSION_REPORTED";
        public const string TYPE_SUBMISSION_DUE_REMINDED = "SUBMISSION_DUE_REMINDED";
        public const string TYPE_SUBMISSION_DUE_SUMMARY = "SUBMISSION_DUE_SUMMARY";
        public const string TYPE_BACKUP_NOT_PASSED = "BACKUP_NOT_PASSED";
        public const string TYPE_BACKUP_FAILED = "BACKUP_FAILED";
        public const string TYPE_SIGNATURE_CHECK_WARNING = "SIGNATURE_CHECK_WARNING";
        public const string TYPE_DISPOSAL_LIST_SCANNED = "DISPOSAL_LIST_SCANNED";
        public const string TYPE_DISPOSAL_PROPOSAL_SUBMITTED = "DISPOSAL_PROPOSAL_SUBMITTED";
        public const string TYPE_READER_REGISTERED = "READER_REGISTERED";
        public const string TYPE_USAGE_REQUEST_SUBMITTED = "USAGE_REQUEST_SUBMITTED";
        public const string TYPE_USAGE_REQUEST_STATE_SUBMITTED = "USAGE_REQUEST_STATE_SUBMITTED";
        public const string TYPE_USAGE_REQUEST_STATE_REVIEWED = "USAGE_REQUEST_STATE_REVIEWED";
        public const string TYPE_USAGE_REQUEST_BATCH_SUBMITTED = "USAGE_REQUEST_BATCH_SUBMITTED";
        public const string TYPE_USAGE_REQUEST_BATCH_RETURNED = "USAGE_REQUEST_BATCH_RETURNED";
        public const string TYPE_USAGE_REQUEST_STATUS = "USAGE_REQUEST_STATUS";
        public const string TYPE_USAGE_REQUEST_RESULT = "USAGE_REQUEST_RESULT";
        public const string TYPE_USAGE_COPY_READY = "USAGE_COPY_READY";

        public const int TYPE_MAX_LENGTH = 50;
        public const int TITLE_MAX_LENGTH = 200;
        public const int BODY_MAX_LENGTH = 1000;

        // Thông báo giữ lại ngần này ngày (đã đọc hay chưa) rồi job dọn xoá
        public const int RETENTION_DAYS = 30;

        public const string SENTENCE_SEPARATOR = ". ";
        public const string TITLE_BACKGROUND_TASK_DONE = "Tác vụ nền xong";
        public const string TITLE_BACKGROUND_TASK_FAILED = "Tác vụ nền không thành công";
        public const string BODY_ACTOR_FORMAT = "Người chạy: {0}";
        public const string TITLE_ARCHIVE_DUPLICATE_PENDING = "Có hồ sơ chờ xử lý trùng";
        public const string TITLE_ARCHIVE_DISPOSAL_REVIEW = "Có hồ sơ chuyển Xem xét hủy";
        public const string TITLE_ARCHIVE_AIP_FAILED = "Dựng gói AIP không thành công";
        public const string BODY_ARCHIVE_DUPLICATE_PENDING_FORMAT = "Hồ sơ {0} trùng mã với hồ sơ đang lưu";
        public const string BODY_ARCHIVE_DISPOSAL_REVIEW_FORMAT = "Hồ sơ {0} chuyển Xem xét hủy do trùng lặp";
        public const string BODY_ARCHIVE_AIP_FAILED_FORMAT = "Hồ sơ {0}";
        public const string TITLE_HOLIDAY_GENERATED = "Đã tự sinh lịch nghỉ năm sau";
        public const string TITLE_SUBMISSION_REGISTRATION_SUBMITTED = "Có đăng ký nộp chờ xác nhận";
        public const string TITLE_SUBMISSION_REGISTRATION_RETURNED = "Đăng ký nộp bị trả lại để sửa mục lục";
        public const string TITLE_SUBMISSION_REGISTRATION_AGREED = "Đăng ký nộp được đồng ý";
        public const string TITLE_SUBMISSION_REGISTRATION_REJECTED = "Đăng ký nộp bị từ chối";
        public const string BODY_SUBMISSION_REGISTRATION_SUBMITTED_FORMAT = "Đăng ký {0} của {1}";
        public const string BODY_SUBMISSION_REGISTRATION_FORMAT = "Đăng ký {0}";
        public const string TITLE_SUBMISSION_PACKAGE_CHECKED = "Đã kiểm xong gói nộp";
        public const string TITLE_SUBMISSION_READY_TO_RECEIVE = "Có đăng ký nộp chờ tiếp nhận";
        public const string BODY_SUBMISSION_READY_TO_RECEIVE_FORMAT = "Đăng ký {0} của {1} đã nộp đủ mục lục";
        public const string TITLE_SUBMISSION_RECEIVED = "Hồ sơ nộp đã được tiếp nhận";
        public const string BODY_SUBMISSION_RECEIVED_FORMAT = "Kho đã tiếp nhận đăng ký {0}, đang xử lý nghiệp vụ";
        public const string TITLE_SUBMISSION_SUBMITTED_FOR_APPROVAL = "Có hồ sơ thu nộp trình phê duyệt";
        public const string TITLE_DISPOSAL_LIST_SCANNED = "Có tài liệu hết thời hạn lưu trữ vào danh mục";
        public const string TITLE_DISPOSAL_PROPOSAL_SUBMITTED = "Có đề nghị huỷ tài liệu chờ thẩm định";
        public const string BODY_SUBMISSION_SUBMITTED_FOR_APPROVAL_FORMAT = "Đăng ký {0} của {1} đã xử lý nghiệp vụ, chờ phê duyệt";
        public const string TITLE_SUBMISSION_APPROVED = "Hồ sơ thu nộp đã được phê duyệt";
        public const string BODY_SUBMISSION_APPROVED_FORMAT = "Đăng ký {0} đã được phê duyệt: {1}";
        public const string BODY_SUBMISSION_APPROVED_RESULT_FORMAT = "{0} hồ sơ vào kho, {1} hồ sơ không đạt";
        public const string TITLE_SUBMISSION_SENT_BACK = "Hồ sơ thu nộp bị trả về xử lý tiếp";
        public const string BODY_SUBMISSION_SENT_BACK_FORMAT = "Đăng ký {0} bị trả về: {1}";
        public const string TITLE_SUBMISSION_REPORTED = "Báo cáo kết quả thu nộp";
        public const string BODY_SUBMISSION_REPORTED_FORMAT = "Kho lưu trữ gửi báo cáo kết quả thu nộp đăng ký {0}: {1}";
        public const string TITLE_SUBMISSION_DUE_REMINDED = "Nhắc hạn nộp tài liệu vào lưu trữ lịch sử";
        public const string BODY_SUBMISSION_DUE_REMINDED_FORMAT = "{0}: {1}";
        public const string TITLE_SUBMISSION_DUE_SUMMARY = "Cơ quan đến hạn nộp tài liệu";
        public const string BODY_SUBMISSION_DUE_SUMMARY_FORMAT = "{0} cơ quan sắp / quá hạn nộp vào lưu trữ lịch sử: {1}";
        public const string TITLE_BACKUP_NOT_PASSED = "Lượt sao lưu không đạt";
        public const string TITLE_BACKUP_FAILED = "Lượt sao lưu lỗi";
        public const string TITLE_SIGNATURE_CHECK_WARNING = "Chữ ký số cần xử lý";
        public const string BODY_HOLIDAY_GENERATED = "Đối chiếu thông báo lịch nghỉ của Bộ Nội vụ, sửa ngày lệch rồi bấm Xác nhận";
        public const string TITLE_INTEGRITY_CHECK_ERRORS = "Đợt kiểm tra tài liệu có lỗi";
        public const string TITLE_PUBLISH_REQUEST_CREATED = "Có đề xuất công bố chờ duyệt";
        public const string TITLE_PUBLISH_REQUEST_DECIDED = "Đề xuất công bố đã được xử lý";
        public const string TITLE_READER_REGISTERED = "Có độc giả đăng ký chờ duyệt";
        public const string BODY_READER_REGISTERED_FORMAT = "Độc giả {0}, hạn duyệt {1}";
        public const string TITLE_USAGE_REQUEST_SUBMITTED = "Có phiếu yêu cầu đọc / sao chờ xét";
        public const string TITLE_USAGE_REQUEST_STATE_SUBMITTED = "Có tài liệu tiếp cận có điều kiện trình cho ý kiến";
        public const string TITLE_USAGE_REQUEST_STATE_REVIEWED = "Cơ quan QLNN đã cho ý kiến phiếu yêu cầu";
        public const string TITLE_USAGE_REQUEST_BATCH_SUBMITTED = "Có phiếu yêu cầu trình duyệt";
        public const string TITLE_USAGE_REQUEST_BATCH_RETURNED = "Lãnh đạo trả lại phiếu yêu cầu";
        public const string TITLE_USAGE_REQUEST_STATUS = "Phiếu yêu cầu của bạn đổi trạng thái";
        public const string TITLE_USAGE_REQUEST_RESULT = "Có kết quả phiếu yêu cầu";
        public const string TITLE_USAGE_COPY_READY = "Bản sao đã sẵn sàng";
        public const string BODY_USAGE_REQUEST_FORMAT = "Phiếu {0}";
    }
}
