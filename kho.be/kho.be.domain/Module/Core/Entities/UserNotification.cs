using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Db;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Core.Entities
{
    // Job dọn xoá cứng thông báo cũ nên không có trường xoá mềm
    [Table(nameof(UserNotification), Schema = DbSchemas.Core)]
    [Index(nameof(UserId), nameof(IsRead), nameof(CreatedDate))]
    public class UserNotification
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(450)]
        public string UserId { get; set; } = String.Empty;
        [MaxLength(NotificationConst.TYPE_MAX_LENGTH)]
        public string Type { get; set; } = String.Empty;
        [MaxLength(NotificationConst.TITLE_MAX_LENGTH)]
        public string Title { get; set; } = String.Empty;
        [MaxLength(NotificationConst.BODY_MAX_LENGTH)]
        public string Body { get; set; } = String.Empty;
        [MaxLength(BackgroundTaskConst.REF_TYPE_MAX_LENGTH)]
        public string? RefType { get; set; }
        [MaxLength(BackgroundTaskConst.REF_ID_MAX_LENGTH)]
        public string? RefId { get; set; }
        public int? BackgroundTaskId { get; set; }
        public string? PayloadJson { get; set; }
        public int GroupCount { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadDate { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
