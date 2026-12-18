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
                NotificationConst.TYPE_PUBLISH_REQUEST_CREATED => (NotificationConst.TITLE_PUBLISH_REQUEST_CREATED, new[] { text.Body }),
                NotificationConst.TYPE_PUBLISH_REQUEST_DECIDED => (NotificationConst.TITLE_PUBLISH_REQUEST_DECIDED, new[] { text.Body }),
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
