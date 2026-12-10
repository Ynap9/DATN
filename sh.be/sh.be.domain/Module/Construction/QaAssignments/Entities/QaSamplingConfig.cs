using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Construction.QaAssignments.Entities
{
    [Table(nameof(QaSamplingConfig), Schema = DbSchemas.Construction)]
    [Index(nameof(ProjectId), IsUnique = true, Name = UniqueProjectIndexName)]
    public class QaSamplingConfig : ISoftDeleted
    {
        public const string UniqueProjectIndexName = $"IX_{nameof(QaSamplingConfig)}_{nameof(ProjectId)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProjectId { get; private set; }
        public bool IsEnabled { get; private set; }
        [Precision(5, 2)]
        public decimal SamplePercent { get; private set; }
        [Precision(5, 2)]
        public decimal ThresholdPercent { get; private set; }
        [MaxLength(QaAssignmentConst.STRATEGY_CODE_MAX_LENGTH)]
        public string StrategyCode { get; private set; } = String.Empty;
        [MaxLength(QaAssignmentConst.STRATEGY_PARAMS_MAX_LENGTH)]
        public string? StrategyParamsJson { get; private set; }
        public bool StopEarlyOnReject { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private QaSamplingConfig()
        {
        }

        public static QaSamplingConfig Default(int projectId)
        {
            return new QaSamplingConfig
            {
                ProjectId = projectId,
                IsEnabled = false,
                SamplePercent = QaAssignmentConst.DEFAULT_SAMPLE_PERCENT,
                ThresholdPercent = QaAssignmentConst.DEFAULT_THRESHOLD_PERCENT,
                StrategyCode = QaAssignmentConst.DEFAULT_STRATEGY,
                StopEarlyOnReject = QaAssignmentConst.DEFAULT_STOP_EARLY,
            };
        }

        // Dòng cấu hình mới mang chiến lược mặc định; chiến lược và dừng sớm không đặt qua API (thuật toán nâng cao dùng sau)
        public static QaSamplingConfig Create(int projectId, bool isEnabled, decimal samplePercent, decimal thresholdPercent, string? createdBy,
            DateTime createdDate)
        {
            var config = Default(projectId);
            config.CreatedBy = createdBy;
            config.CreatedDate = createdDate;
            config.SetValues(isEnabled, samplePercent, thresholdPercent);
            return config;
        }

        public void Update(bool isEnabled, decimal samplePercent, decimal thresholdPercent, string? modifiedBy, DateTime modifiedDate)
        {
            SetValues(isEnabled, samplePercent, thresholdPercent);
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        private void SetValues(bool isEnabled, decimal samplePercent, decimal thresholdPercent)
        {
            EnsureValidPercent(samplePercent, QaAssignmentConst.SAMPLE_PERCENT_MIN, QaAssignmentConst.SAMPLE_PERCENT_MAX, "Phần trăm mẫu");
            EnsureValidPercent(thresholdPercent, QaAssignmentConst.THRESHOLD_MIN, QaAssignmentConst.THRESHOLD_MAX, "Ngưỡng sai");
            IsEnabled = isEnabled;
            SamplePercent = samplePercent;
            ThresholdPercent = thresholdPercent;
        }

        // Ngưỡng 0% làm phiếu nào cũng trượt nên chặn từ 1%; tối đa 2 chữ số thập phân cho khớp decimal(5,2)
        private static void EnsureValidPercent(decimal value, decimal min, decimal max, string name)
        {
            if (value < min || value > max || decimal.Round(value, 2) != value)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"{name} phải từ {min} đến {max}, tối đa 2 chữ số thập phân");
            }
        }
    }
}
