using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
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
                NotificationConst.TYPE_IMPORT_STARTED => isManager
                    ? (NotificationConst.TITLE_IMPORT_STARTED_MANAGER,
                        JoinSentences(text.PairName, text.ActorName != null ? String.Format(NotificationConst.BODY_ACTOR_FORMAT, text.ActorName) : null))
                    : (NotificationConst.TITLE_IMPORT_STARTED_STAFF, JoinSentences(text.PairName, NotificationConst.BODY_IMPORT_STARTED_STAFF)),
                NotificationConst.TYPE_IMPORT_DONE => isManager
                    ? (NotificationConst.TITLE_IMPORT_DONE_MANAGER,
                        JoinSentences(text.PairName, text.ActorName != null ? String.Format(NotificationConst.BODY_ACTOR_FORMAT, text.ActorName) : null))
                    : (NotificationConst.TITLE_IMPORT_DONE_STAFF, JoinSentences(text.PairName, NotificationConst.BODY_CONTINUE_ENTRY)),
                NotificationConst.TYPE_IMPORT_FAILED => isManager
                    ? (NotificationConst.TITLE_IMPORT_FAILED_MANAGER,
                        JoinSentences(text.PairName, String.Format(NotificationConst.BODY_IMPORT_FAILED_FORMAT, text.ErrorMessage)))
                    : (NotificationConst.TITLE_ENTRY_REOPENED_STAFF, JoinSentences(text.PairName, NotificationConst.BODY_CONTINUE_ENTRY)),
                // Chỉ người tạo (Leader / Admin) và Admin nhận nên không tách câu theo vai trò
                NotificationConst.TYPE_EXPORT_DONE => (NotificationConst.TITLE_EXPORT_DONE, JoinSentences(text.PairName, NotificationConst.BODY_EXPORT_DONE)),
                NotificationConst.TYPE_EXPORT_FAILED => (NotificationConst.TITLE_EXPORT_FAILED, JoinSentences(text.PairName, text.ErrorMessage)),
                // Chỉ người chạy (Admin) và Admin nhận nên không tách câu theo vai trò
                NotificationConst.TYPE_AI_OCR_DONE => (NotificationConst.TITLE_AI_OCR_DONE, JoinSentences(text.PairName, NotificationConst.BODY_AI_OCR_DONE)),
                NotificationConst.TYPE_AI_OCR_FAILED => (NotificationConst.TITLE_AI_OCR_FAILED, JoinSentences(text.PairName, text.ErrorMessage)),
                // Chỉ Admin dùng đóng gói, phiên không gắn dự án nên không có tên cặp
                NotificationConst.TYPE_PACKAGE_VERIFY_DONE => (NotificationConst.TITLE_PACKAGE_VERIFY_DONE, NotificationConst.BODY_PACKAGE_DONE),
                NotificationConst.TYPE_PACKAGE_VERIFY_FAILED => (NotificationConst.TITLE_PACKAGE_VERIFY_FAILED, JoinSentences(text.ErrorMessage)),
                NotificationConst.TYPE_PACKAGE_BUILD_DONE => (NotificationConst.TITLE_PACKAGE_BUILD_DONE, NotificationConst.BODY_PACKAGE_DONE),
                NotificationConst.TYPE_PACKAGE_BUILD_FAILED => (NotificationConst.TITLE_PACKAGE_BUILD_FAILED, JoinSentences(text.ErrorMessage)),
                // Chỉ Admin chạy giải phóng kho nên không tách câu theo vai trò; số file nằm ở kết quả tác vụ
                NotificationConst.TYPE_PROJECT_STORAGE_RELEASE_DONE => (NotificationConst.TITLE_PROJECT_STORAGE_RELEASE_DONE,
                    JoinSentences(text.PairName, NotificationConst.BODY_PROJECT_STORAGE_RELEASE_DONE)),
                NotificationConst.TYPE_PROJECT_STORAGE_RELEASE_FAILED => (NotificationConst.TITLE_PROJECT_STORAGE_RELEASE_FAILED, JoinSentences(text.PairName, text.ErrorMessage)),
                NotificationConst.TYPE_QA_RETURNED => (String.Format(NotificationConst.TITLE_QA_RETURNED_FORMAT, text.SubmissionCount), text.PairName),
                NotificationConst.TYPE_QA_RETURNED_DAILY => (NotificationConst.TITLE_QA_RETURNED_DAILY,
                    String.Format(NotificationConst.BODY_QA_RETURNED_DAILY_FORMAT, text.ProjectCounts.Sum(p => p.SubmissionCount), text.ProjectCounts.Count,
                        String.Join(NotificationConst.LIST_SEPARATOR, text.ProjectCounts.Select(p => String.Format(NotificationConst.PROJECT_COUNT_FORMAT, p.ProjectName, p.SubmissionCount))))),
                // Chỉ Leader và Admin nhận nên không tách câu theo vai trò
                NotificationConst.TYPE_PROJECT_DEADLINE => text.DeadlineType switch
                {
                    ProjectDeadlineConst.NOTIFICATION_WARNING => (NotificationConst.TITLE_DEADLINE_WARNING,
                        JoinSentences(text.PairName, String.Format(NotificationConst.BODY_DEADLINE_WARNING_FORMAT, text.DaysLeft, text.EndedAt))),
                    ProjectDeadlineConst.NOTIFICATION_EXPIRED => (NotificationConst.TITLE_DEADLINE_EXPIRED,
                        JoinSentences(text.PairName, String.Format(NotificationConst.BODY_DEADLINE_ENDED_FORMAT, text.EndedAt))),
                    ProjectDeadlineConst.NOTIFICATION_ACCEPTING_OVERDUE => (NotificationConst.TITLE_DEADLINE_ACCEPTING_OVERDUE,
                        JoinSentences(text.PairName, String.Format(NotificationConst.BODY_DEADLINE_ENDED_FORMAT, text.EndedAt))),
                    _ => throw new ArgumentOutOfRangeException(nameof(text), text.DeadlineType, null),
                },
                // QA được giao phụ trách nút chưa có văn bản đã kiểm thì không có số văn bản
                NotificationConst.TYPE_TICKET_ASSIGNED => (text.MemberRole == RoleConstants.ROLE_QA && text.SubmissionCount == 0
                    ? NotificationConst.TITLE_TICKET_ASSIGNED_QA_OWNERSHIP
                    : FormatByRole(text, NotificationConst.TITLE_TICKET_ASSIGNED_DATA_FORMAT, NotificationConst.TITLE_TICKET_ASSIGNED_QA_FORMAT), text.PairName),
                NotificationConst.TYPE_TICKET_REVOKED => (FormatByRole(text, NotificationConst.TITLE_TICKET_REVOKED_DATA_FORMAT,
                    NotificationConst.TITLE_TICKET_REVOKED_QA_FORMAT), text.PairName),
                NotificationConst.TYPE_TICKET_TRANSFERRED => (FormatByRole(text, NotificationConst.TITLE_TICKET_TRANSFERRED_DATA_FORMAT,
                    NotificationConst.TITLE_TICKET_TRANSFERRED_QA_FORMAT), text.PairName),
                // Chỉ Leader và Admin nhận nên không tách câu theo vai trò
                NotificationConst.TYPE_ACCEPTANCE_STARTED => (NotificationConst.TITLE_ACCEPTANCE_STARTED_MANAGER,
                    JoinSentences(text.PairName, PerformerSentence(text))),
                NotificationConst.TYPE_ACCEPTANCE_REOPENED => (NotificationConst.TITLE_ACCEPTANCE_REOPENED_MANAGER,
                    JoinSentences(text.PairName, PerformerSentence(text))),
                NotificationConst.TYPE_ACCEPTANCE_DONE => (NotificationConst.TITLE_ACCEPTANCE_DONE,
                    JoinSentences(text.PairName, PerformerSentence(text))),
                NotificationConst.TYPE_MEMBER_ADDED => (text.MemberRole switch
                {
                    RoleConstants.ROLE_LEADER => NotificationConst.TITLE_MEMBER_ADDED_LEADER,
                    RoleConstants.ROLE_QA => NotificationConst.TITLE_MEMBER_ADDED_QA,
                    _ => NotificationConst.TITLE_MEMBER_ADDED_DATA,
                }, text.PairName),
                NotificationConst.TYPE_MEMBER_REMOVED => (NotificationConst.TITLE_MEMBER_REMOVED, text.PairName),
                // Chỉ QA của phiếu nhận
                NotificationConst.TYPE_QA_SAMPLE_READY => (text.IsNextRound ? NotificationConst.TITLE_QA_SAMPLE_NEXT_ROUND : NotificationConst.TITLE_QA_SAMPLE_READY,
                    JoinSentences(text.PairName, String.Format(NotificationConst.BODY_QA_SAMPLE_READY_FORMAT, text.EntryUserName, text.DocumentCount))),
                // Người nhập nhận câu nghiệp vụ; Leader / Admin thêm tên người nhập
                NotificationConst.TYPE_QA_SAMPLE_CONCLUDED => (text.IsPassed ? NotificationConst.TITLE_QA_SAMPLE_PASSED : NotificationConst.TITLE_QA_SAMPLE_REJECTED,
                    JoinSentences(text.PairName,
                        text.IsPassed
                            ? String.Format(NotificationConst.BODY_QA_SAMPLE_PASSED_FORMAT, text.DocumentCount)
                            : String.Format(NotificationConst.BODY_QA_SAMPLE_REJECTED_FORMAT, text.FailedCount, text.SampleSize, text.DocumentCount),
                        isManager ? String.Format(NotificationConst.BODY_ENTRY_USER_FORMAT, text.EntryUserName) : null)),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
            };
        }

        // Câu đếm văn bản theo vai trò người nhận trong cặp: QA một câu, còn lại câu Data
        private static string FormatByRole(NotificationTextDto text, string dataFormat, string qaFormat)
        {
            return String.Format(text.MemberRole == RoleConstants.ROLE_QA ? qaFormat : dataFormat, text.SubmissionCount);
        }

        // Dự án tự vào nghiệm thu không gửi người thực hiện nên ghi "Tự động"
        private static string PerformerSentence(NotificationTextDto text)
        {
            return text.ActorName != null ? String.Format(NotificationConst.BODY_PERFORMER_FORMAT, text.ActorName) : NotificationConst.BODY_AUTOMATIC;
        }

        // Nối các câu không rỗng
        private static string JoinSentences(params string?[] sentences)
        {
            return String.Join(NotificationConst.SENTENCE_SEPARATOR, sentences.Where(s => !String.IsNullOrEmpty(s)));
        }
    }
}
