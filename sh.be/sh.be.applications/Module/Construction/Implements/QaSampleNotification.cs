using sh.be.applications.Module.Construction.Dtos.QaAssignment;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Construction.Implements
{
    // Yêu cầu thông báo của phiếu chấm mẫu; phát sau khi commit
    public static class QaSampleNotification
    {
        // Báo QA của phiếu: phiếu nhập liệu sẵn sàng bốc mẫu (vòng đầu hoặc vòng sau)
        public static NotifyRequestDto Ready(SampleReadyDto ready, string? actorUserId)
        {
            return new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_QA_SAMPLE_READY,
                ProjectId = ready.ProjectId,
                DocumentTypeId = ready.DocumentTypeId,
                UserIds = [ready.QaUserId],
                RecipientRole = RoleConstants.ROLE_QA,
                ActorUserId = actorUserId,
                ExcludeActor = true,
                EntryUserName = ready.EntryUserName,
                DocumentCount = ready.DocumentCount,
                IsNextRound = ready.IsNextRound,
            };
        }

        // Báo người nhập (câu nghiệp vụ) và khi trượt thêm Leader của cặp (câu quản lý kèm tên người nhập); trượt gửi kèm Id các mẫu sai
        public static NotifyRequestDto Concluded(int projectId, int documentTypeId, string entryUserId, string? entryUserName, bool isPassed,
            int documentCount, int sampleSize, List<int> failedSubmissionIds, string? actorUserId)
        {
            return new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_QA_SAMPLE_CONCLUDED,
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                UserIds = [entryUserId],
                MemberRoles = isPassed ? [] : [RoleConstants.ROLE_LEADER],
                ActorUserId = actorUserId,
                ExcludeActor = true,
                EntryUserName = entryUserName,
                IsPassed = isPassed,
                DocumentCount = documentCount,
                SampleSize = sampleSize,
                FailedCount = failedSubmissionIds.Count,
                SubmissionIds = failedSubmissionIds,
            };
        }
    }
}
