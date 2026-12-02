using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Core.Entities
{
    // Mỗi người nhận một dòng thông báo; không xoá mềm (job dọn xoá cứng sau 30 ngày)
    [Table(nameof(UserNotification), Schema = DbSchemas.Core)]
    [Index(nameof(UserId), nameof(IsRead), nameof(CreatedDate))]
    public class UserNotification
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        [MaxLength(450)]
        public string UserId { get; private set; } = String.Empty;
        [MaxLength(NotificationConst.TYPE_MAX_LENGTH)]
        public string Type { get; private set; } = String.Empty;
        [MaxLength(NotificationConst.TITLE_MAX_LENGTH)]
        public string Title { get; private set; } = String.Empty;
        [MaxLength(NotificationConst.BODY_MAX_LENGTH)]
        public string Body { get; private set; } = String.Empty;
        public int? ProjectId { get; private set; }
        public int? DocumentTypeId { get; private set; }
        public int? BackgroundTaskId { get; private set; }
        public string? PayloadJson { get; private set; }
        // Số tin đã gom vào dòng này
        public int GroupCount { get; private set; }
        public bool IsRead { get; private set; }
        public DateTime? ReadDate { get; private set; }
        public DateTime CreatedDate { get; private set; }

        private UserNotification()
        {
        }

        public static UserNotification Create(string userId, string type, string title, string body, int? projectId, int? documentTypeId,
            int? backgroundTaskId, string? payloadJson, DateTime createdDate)
        {
            return new UserNotification
            {
                UserId = userId,
                Type = type,
                Title = Truncate(title, NotificationConst.TITLE_MAX_LENGTH),
                Body = Truncate(body, NotificationConst.BODY_MAX_LENGTH),
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                BackgroundTaskId = backgroundTaskId,
                PayloadJson = payloadJson,
                GroupCount = 1,
                CreatedDate = createdDate,
            };
        }

        // Gom thêm một tin vào dòng chưa đọc: dựng lại câu, đẩy lên đầu danh sách bằng CreatedDate mới
        public void Regroup(string title, string body, string? payloadJson, DateTime createdDate)
        {
            GroupCount++;
            Title = Truncate(title, NotificationConst.TITLE_MAX_LENGTH);
            Body = Truncate(body, NotificationConst.BODY_MAX_LENGTH);
            PayloadJson = payloadJson;
            CreatedDate = createdDate;
        }

        // Đánh dấu đã đọc; dòng đã đọc giữ nguyên ReadDate cũ
        public void MarkRead(DateTime readDate)
        {
            if (IsRead)
            {
                return;
            }
            IsRead = true;
            ReadDate = readDate;
        }

        private static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }
    }
}
