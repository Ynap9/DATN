using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Core.Implements
{
    // Dựng tiêu đề / nội dung thông báo theo vai trò người nhận: Leader / Admin (isManager) thêm thông tin vận hành,
    // Data / QA chỉ câu nghiệp vụ, không số liệu kỹ thuật
    public static class NotificationTextBuilder
    {
        // Tiêu đề và nội dung của một Type cho một người nhận
        public static (string Title, string Body) Build(string type, bool isManager, NotificationTextDto text)
        {
            return type switch
            {
                NotificationConst.TYPE_IMPORT_DONE => isManager
                    ? (NotificationConst.TITLE_IMPORT_DONE_MANAGER,
                        JoinSentences(text.PairName, text.ActorName != null ? String.Format(NotificationConst.BODY_ACTOR_FORMAT, text.ActorName) : null))
                    : (NotificationConst.TITLE_IMPORT_DONE_STAFF, JoinSentences(text.PairName, NotificationConst.BODY_CONTINUE_ENTRY)),
                NotificationConst.TYPE_IMPORT_FAILED => isManager
                    ? (NotificationConst.TITLE_IMPORT_FAILED_MANAGER,
                        JoinSentences(text.PairName, String.Format(NotificationConst.BODY_IMPORT_FAILED_FORMAT, text.ErrorMessage)))
                    : (NotificationConst.TITLE_IMPORT_FAILED_STAFF, JoinSentences(text.PairName, NotificationConst.BODY_CONTINUE_ENTRY)),
                // Chỉ người tạo (Leader / Admin) và Admin nhận nên không tách câu theo vai trò
                NotificationConst.TYPE_EXPORT_DONE => (NotificationConst.TITLE_EXPORT_DONE, JoinSentences(text.PairName, NotificationConst.BODY_EXPORT_DONE)),
                NotificationConst.TYPE_EXPORT_FAILED => (NotificationConst.TITLE_EXPORT_FAILED, JoinSentences(text.PairName, text.ErrorMessage)),
                NotificationConst.TYPE_QA_RETURNED => (String.Format(NotificationConst.TITLE_QA_RETURNED_FORMAT, text.SubmissionCount), text.PairName),
                NotificationConst.TYPE_QA_RETURNED_DAILY => (NotificationConst.TITLE_QA_RETURNED_DAILY,
                    String.Format(NotificationConst.BODY_QA_RETURNED_DAILY_FORMAT, text.ProjectCounts.Sum(p => p.SubmissionCount), text.ProjectCounts.Count,
                        String.Join(NotificationConst.LIST_SEPARATOR, text.ProjectCounts.Select(p => String.Format(NotificationConst.PROJECT_COUNT_FORMAT, p.ProjectName, p.SubmissionCount))))),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
            };
        }

        // Nối các câu không rỗng
        private static string JoinSentences(params string?[] sentences)
        {
            return String.Join(NotificationConst.SENTENCE_SEPARATOR, sentences.Where(s => !String.IsNullOrEmpty(s)));
        }
    }
}
