using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Db;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Core.Entities
{
    // Job dọn xoá cứng tác vụ cũ nên không có trường xoá mềm
    [Table(nameof(BackgroundTask), Schema = DbSchemas.Core)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(BackgroundTask)}")]
    [Index(nameof(CreatedByUserId), nameof(RequestId), IsUnique = true, Name = UniqueRequestIndexName)]
    [Index(nameof(ExclusiveKey), IsUnique = true, Name = UniqueExclusiveKeyIndexName)]
    public class BackgroundTask
    {
        public const string UniqueRequestIndexName = "IX_BackgroundTask_CreatedByUserId_RequestId";
        public const string UniqueExclusiveKeyIndexName = "IX_BackgroundTask_ExclusiveKey";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(BackgroundTaskConst.KIND_MAX_LENGTH)]
        public string Kind { get; set; } = String.Empty;
        public int Status { get; set; }
        // Đối tượng nghiệp vụ kho tác vụ gắn vào (vd. loại "SIP" + mã gói), để lọc và dựng thông báo
        [MaxLength(BackgroundTaskConst.REF_TYPE_MAX_LENGTH)]
        public string? RefType { get; set; }
        [MaxLength(BackgroundTaskConst.REF_ID_MAX_LENGTH)]
        public string? RefId { get; set; }
        [MaxLength(450)]
        public string CreatedByUserId { get; set; } = String.Empty;
        // Mã FE sinh cho mỗi lần bấm; bấm lặp cùng mã trả lại tác vụ cũ thay vì tạo mới
        public Guid RequestId { get; set; }
        [MaxLength(100)]
        public string? HangfireJobId { get; set; }
        public int Attempt { get; set; }
        public int MaxAttempts { get; set; }
        public int Progress { get; set; }
        [MaxLength(BackgroundTaskConst.PROGRESS_TEXT_MAX_LENGTH)]
        public string? ProgressText { get; set; }
        public string ParametersJson { get; set; } = String.Empty;
        public string? ResultJson { get; set; }
        [MaxLength(BackgroundTaskConst.ERROR_MESSAGE_MAX_LENGTH)]
        public string? ErrorMessage { get; set; }
        public string? ErrorDetail { get; set; }
        // Khoá chặn hai tác vụ cùng đối tượng chạy song song; xoá về null khi tác vụ xong / lỗi
        [MaxLength(BackgroundTaskConst.EXCLUSIVE_KEY_MAX_LENGTH)]
        public string? ExclusiveKey { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        public DateTime? HeartbeatDate { get; set; }
    }
}
