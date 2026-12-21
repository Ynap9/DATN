using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.shared.Constants.Core;

namespace kho.be.applications.Module.Core.Implements
{
    // Dựng tiêu đề / nội dung thông báo theo Type; Type chưa có mẫu thì dùng câu nơi phát tự đặt
    public static class NotificationTextBuilder
    {
        public static (string Title, string Body) Build(string type, NotificationTextDto text)
        {
            var (title, sentences) = type switch
            {
                NotificationConst.TYPE_BACKGROUND_TASK_DONE => (NotificationConst.TITLE_BACKGROUND_TASK_DONE,
                    new[] { text.SubjectName, ActorSentence(text) }),
                NotificationConst.TYPE_BACKGROUND_TASK_FAILED => (NotificationConst.TITLE_BACKGROUND_TASK_FAILED,
                    new[] { text.SubjectName, text.ErrorMessage, ActorSentence(text) }),
                NotificationConst.TYPE_ARCHIVE_DUPLICATE_PENDING => (NotificationConst.TITLE_ARCHIVE_DUPLICATE_PENDING,
                    new[] { String.Format(NotificationConst.BODY_ARCHIVE_DUPLICATE_PENDING_FORMAT, text.SubjectName) }),
                NotificationConst.TYPE_ARCHIVE_DISPOSAL_REVIEW => (NotificationConst.TITLE_ARCHIVE_DISPOSAL_REVIEW,
                    new[] { String.Format(NotificationConst.BODY_ARCHIVE_DISPOSAL_REVIEW_FORMAT, text.SubjectName), ActorSentence(text) }),
                NotificationConst.TYPE_ARCHIVE_AIP_FAILED => (NotificationConst.TITLE_ARCHIVE_AIP_FAILED,
                    new[] { String.Format(NotificationConst.BODY_ARCHIVE_AIP_FAILED_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_HOLIDAY_GENERATED => (NotificationConst.TITLE_HOLIDAY_GENERATED,
                    new[] { text.SubjectName, NotificationConst.BODY_HOLIDAY_GENERATED }),
                NotificationConst.TYPE_INTEGRITY_CHECK_ERRORS => (NotificationConst.TITLE_INTEGRITY_CHECK_ERRORS, new[] { text.Body }),
                NotificationConst.TYPE_BACKUP_NOT_PASSED => (NotificationConst.TITLE_BACKUP_NOT_PASSED, new[] { text.Body }),
                NotificationConst.TYPE_BACKUP_FAILED => (NotificationConst.TITLE_BACKUP_FAILED, new[] { text.Body }),
                NotificationConst.TYPE_SIGNATURE_CHECK_WARNING => (NotificationConst.TITLE_SIGNATURE_CHECK_WARNING, new[] { text.Body }),
                NotificationConst.TYPE_PUBLISH_REQUEST_CREATED => (NotificationConst.TITLE_PUBLISH_REQUEST_CREATED, new[] { text.Body }),
                NotificationConst.TYPE_PUBLISH_REQUEST_DECIDED => (NotificationConst.TITLE_PUBLISH_REQUEST_DECIDED, new[] { text.Body }),
                // SubjectName: mã đăng ký; ErrorMessage: tên cơ quan (khi gửi) hoặc ghi chú / lý do của kho
                NotificationConst.TYPE_SUBMISSION_REGISTRATION_SUBMITTED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_SUBMITTED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_SUBMITTED_FORMAT, text.SubjectName, text.ErrorMessage) }),
                NotificationConst.TYPE_SUBMISSION_REGISTRATION_RETURNED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_RETURNED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_SUBMISSION_REGISTRATION_AGREED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_AGREED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_SUBMISSION_REGISTRATION_REJECTED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_REJECTED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, text.SubjectName), text.ErrorMessage }),
                // SubjectName: mã đăng ký; ErrorMessage: kết quả kiểm (số gói hợp lệ / lỗi, đối chiếu mục lục)
                NotificationConst.TYPE_SUBMISSION_PACKAGE_CHECKED => (NotificationConst.TITLE_SUBMISSION_PACKAGE_CHECKED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, text.SubjectName), text.ErrorMessage }),
                // SubjectName: mã đăng ký; ErrorMessage: tên cơ quan nộp
                NotificationConst.TYPE_SUBMISSION_READY_TO_RECEIVE => (NotificationConst.TITLE_SUBMISSION_READY_TO_RECEIVE,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_READY_TO_RECEIVE_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: mã đăng ký
                NotificationConst.TYPE_SUBMISSION_RECEIVED => (NotificationConst.TITLE_SUBMISSION_RECEIVED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_RECEIVED_FORMAT, text.SubjectName) }),
                // SubjectName: mã đăng ký; ErrorMessage: tên cơ quan nộp
                NotificationConst.TYPE_SUBMISSION_SUBMITTED_FOR_APPROVAL => (NotificationConst.TITLE_SUBMISSION_SUBMITTED_FOR_APPROVAL,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_SUBMITTED_FOR_APPROVAL_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: mã đăng ký; ErrorMessage: số hồ sơ vào kho / không đạt
                NotificationConst.TYPE_SUBMISSION_APPROVED => (NotificationConst.TITLE_SUBMISSION_APPROVED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_APPROVED_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: mã đăng ký; ErrorMessage: lý do trả về
                NotificationConst.TYPE_SUBMISSION_SENT_BACK => (NotificationConst.TITLE_SUBMISSION_SENT_BACK,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_SENT_BACK_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: mã đăng ký; ErrorMessage: cơ quan nộp, quyết định, số hồ sơ vào kho / không đạt
                NotificationConst.TYPE_SUBMISSION_REPORTED => (NotificationConst.TITLE_SUBMISSION_REPORTED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_REPORTED_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: tên cơ quan; ErrorMessage: năm tài liệu, hạn, trạng thái hạn
                NotificationConst.TYPE_SUBMISSION_DUE_REMINDED => (NotificationConst.TITLE_SUBMISSION_DUE_REMINDED,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_DUE_REMINDED_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: số cơ quan; ErrorMessage: tên các cơ quan
                NotificationConst.TYPE_SUBMISSION_DUE_SUMMARY => (NotificationConst.TITLE_SUBMISSION_DUE_SUMMARY,
                    new[] { String.Format(NotificationConst.BODY_SUBMISSION_DUE_SUMMARY_FORMAT, text.SubjectName, text.ErrorMessage) }),
                NotificationConst.TYPE_DISPOSAL_LIST_SCANNED => (NotificationConst.TITLE_DISPOSAL_LIST_SCANNED, new[] { text.Body }),
                NotificationConst.TYPE_DISPOSAL_PROPOSAL_SUBMITTED => (NotificationConst.TITLE_DISPOSAL_PROPOSAL_SUBMITTED, new[] { text.Body }),
                // SubjectName: họ tên độc giả; ErrorMessage: hạn duyệt
                NotificationConst.TYPE_READER_REGISTERED => (NotificationConst.TITLE_READER_REGISTERED,
                    new[] { String.Format(NotificationConst.BODY_READER_REGISTERED_FORMAT, text.SubjectName, text.ErrorMessage) }),
                // SubjectName: mã phiếu; ErrorMessage: trạng thái / kết quả / lý do
                NotificationConst.TYPE_USAGE_REQUEST_SUBMITTED => (NotificationConst.TITLE_USAGE_REQUEST_SUBMITTED,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_REQUEST_STATE_SUBMITTED => (NotificationConst.TITLE_USAGE_REQUEST_STATE_SUBMITTED,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_REQUEST_STATE_REVIEWED => (NotificationConst.TITLE_USAGE_REQUEST_STATE_REVIEWED,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_REQUEST_BATCH_SUBMITTED => (NotificationConst.TITLE_USAGE_REQUEST_BATCH_SUBMITTED,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_REQUEST_BATCH_RETURNED => (NotificationConst.TITLE_USAGE_REQUEST_BATCH_RETURNED,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_REQUEST_STATUS => (NotificationConst.TITLE_USAGE_REQUEST_STATUS,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_REQUEST_RESULT => (NotificationConst.TITLE_USAGE_REQUEST_RESULT,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                NotificationConst.TYPE_USAGE_COPY_READY => (NotificationConst.TITLE_USAGE_COPY_READY,
                    new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, text.SubjectName), text.ErrorMessage }),
                _ => (text.Title ?? type, new[] { text.Body }),
            };
            var body = String.Join(NotificationConst.SENTENCE_SEPARATOR, sentences.Where(s => !String.IsNullOrWhiteSpace(s)));
            return (Truncate(title, NotificationConst.TITLE_MAX_LENGTH), Truncate(body, NotificationConst.BODY_MAX_LENGTH));
        }

        private static string? ActorSentence(NotificationTextDto text)
        {
            return text.ActorName != null ? String.Format(NotificationConst.BODY_ACTOR_FORMAT, text.ActorName) : null;
        }

        private static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }
    }
}
