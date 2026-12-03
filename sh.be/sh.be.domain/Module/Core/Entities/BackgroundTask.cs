using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Core.Entities
{
    [Table(nameof(BackgroundTask), Schema = DbSchemas.Core)]
    [Index(nameof(CreatedByUserId), nameof(RequestId), IsUnique = true, Name = UniqueRequestIndexName)]
    [Index(nameof(ExclusiveKey), IsUnique = true, Name = UniqueExclusiveKeyIndexName)]
    public class BackgroundTask
    {
        public const string UniqueRequestIndexName = "IX_BackgroundTask_CreatedByUserId_RequestId";
        public const string UniqueExclusiveKeyIndexName = "IX_BackgroundTask_ExclusiveKey";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        [MaxLength(50)]
        public string Kind { get; private set; } = String.Empty;
        public int Status { get; private set; }
        public int? ProjectId { get; private set; }
        public int? DocumentTypeId { get; private set; }
        [MaxLength(450)]
        public string CreatedByUserId { get; private set; } = String.Empty;
        public Guid RequestId { get; private set; }
        [MaxLength(100)]
        public string? HangfireJobId { get; private set; }
        public int Attempt { get; private set; }
        public int MaxAttempts { get; private set; }
        public int Progress { get; private set; }
        [MaxLength(BackgroundTaskConst.PROGRESS_TEXT_MAX_LENGTH)]
        public string? ProgressText { get; private set; }
        public string ParametersJson { get; private set; } = String.Empty;
        public string? ResultJson { get; private set; }
        [MaxLength(2000)]
        public string? ErrorMessage { get; private set; }
        public string? ErrorDetail { get; private set; }
        [MaxLength(200)]
        public string? ExclusiveKey { get; private set; }
        public DateTime CreatedDate { get; private set; }
        public DateTime? StartedDate { get; private set; }
        public DateTime? FinishedDate { get; private set; }
        public DateTime? HeartbeatDate { get; private set; }

        private BackgroundTask()
        {
        }

        public static BackgroundTask Create(string kind, int? projectId, int? documentTypeId, string createdByUserId, Guid requestId,
            int maxAttempts, string parametersJson, string? exclusiveKey, DateTime createdDate)
        {
            return new BackgroundTask
            {
                Kind = kind,
                Status = BackgroundTaskConst.STATUS_WAITING,
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                CreatedByUserId = createdByUserId,
                RequestId = requestId,
                MaxAttempts = maxAttempts,
                ParametersJson = parametersJson,
                ExclusiveKey = exclusiveKey,
                CreatedDate = createdDate,
            };
        }

        public bool IsFinished()
        {
            return Status is BackgroundTaskConst.STATUS_SUCCEEDED or BackgroundTaskConst.STATUS_FAILED;
        }

        public void AssignHangfireJob(string hangfireJobId)
        {
            HangfireJobId = hangfireJobId;
        }

        public void Start(DateTime startedDate)
        {
            Status = BackgroundTaskConst.STATUS_RUNNING;
            StartedDate ??= startedDate;
            HeartbeatDate = startedDate;
        }

        public void ReportProgress(int percent, string? text, DateTime reportedDate)
        {
            Progress = Math.Clamp(percent, 0, BackgroundTaskConst.PROGRESS_DONE);
            ProgressText = text?.Length > BackgroundTaskConst.PROGRESS_TEXT_MAX_LENGTH ? text[..BackgroundTaskConst.PROGRESS_TEXT_MAX_LENGTH] : text;
            HeartbeatDate = reportedDate;
        }

        public bool CanRetry()
        {
            return Attempt < MaxAttempts;
        }

        // Lỗi tạm thời: chờ chạy lại theo mốc của lần thử thứ Attempt, vẫn giữ khoá độc quyền để cặp không bị tác vụ khác chen vào
        public TimeSpan ScheduleRetry(string errorDetail)
        {
            Attempt++;
            Status = BackgroundTaskConst.STATUS_RETRYING;
            ErrorDetail = errorDetail;
            return TimeSpan.FromSeconds(BackgroundTaskConst.RETRY_DELAY_SECONDS[Math.Min(Attempt, BackgroundTaskConst.RETRY_DELAY_SECONDS.Length) - 1]);
        }

        public void Succeed(string? resultJson, DateTime finishedDate)
        {
            Status = BackgroundTaskConst.STATUS_SUCCEEDED;
            Progress = BackgroundTaskConst.PROGRESS_DONE;
            ResultJson = resultJson;
            ErrorMessage = null;
            ErrorDetail = null;
            ExclusiveKey = null;
            FinishedDate = finishedDate;
            HeartbeatDate = finishedDate;
        }

        public void Fail(string errorMessage, string? errorDetail, DateTime finishedDate)
        {
            Status = BackgroundTaskConst.STATUS_FAILED;
            ErrorMessage = errorMessage;
            ErrorDetail = errorDetail;
            ExclusiveKey = null;
            FinishedDate = finishedDate;
        }
    }
}
