using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Ai.Budgets.Entities
{
    // Sổ ghi mỗi lượt gửi văn bản đi đọc OCR, chỉ thêm, không sửa, không xoá
    [Table(nameof(AiUsageLog), Schema = DbSchemas.Ai)]
    [Index(nameof(ProjectId), Name = $"IX_{nameof(AiUsageLog)}_{nameof(ProjectId)}")]
    public class AiUsageLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; private set; }
        public int ProjectId { get; private set; }
        public int DocumentTypeId { get; private set; }
        public int SubmissionId { get; private set; }
        public int AiModelId { get; private set; }
        [MaxLength(AiUsageConst.SOURCE_MAX_LENGTH)]
        public string Source { get; private set; } = String.Empty;
        public int InputTokens { get; private set; }
        public int OutputTokens { get; private set; }
        public int Calls { get; private set; }
        public int ElapsedMs { get; private set; }
        public bool IsSuccess { get; private set; }
        [MaxLength(AiUsageConst.ERROR_CODE_MAX_LENGTH)]
        public string? ErrorCode { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime CreatedDate { get; private set; }

        private AiUsageLog()
        {
        }

        public static AiUsageLog Create(int projectId, int documentTypeId, int submissionId, int aiModelId, string source, int inputTokens, int outputTokens,
            int calls, int elapsedMs, bool isSuccess, string? errorCode, string? createdBy, DateTime createdDate)
        {
            return new AiUsageLog
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                SubmissionId = submissionId,
                AiModelId = aiModelId,
                Source = source,
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                Calls = calls,
                ElapsedMs = elapsedMs,
                IsSuccess = isSuccess,
                ErrorCode = errorCode?.Length > AiUsageConst.ERROR_CODE_MAX_LENGTH ? errorCode[..AiUsageConst.ERROR_CODE_MAX_LENGTH] : errorCode,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }
    }
}
