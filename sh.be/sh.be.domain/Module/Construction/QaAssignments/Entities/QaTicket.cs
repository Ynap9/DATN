using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Construction.QaAssignments.Entities
{
    [Table(nameof(QaTicket), Schema = DbSchemas.Construction)]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), nameof(QaUserId), Name = $"IX_{nameof(QaTicket)}_{nameof(ProjectId)}_{nameof(DocumentTypeId)}_{nameof(QaUserId)}")]
    [Index(nameof(Status), Name = $"IX_{nameof(QaTicket)}_{nameof(Status)}")]
    [Index(nameof(DataTicketId), Name = $"IX_{nameof(QaTicket)}_{nameof(DataTicketId)}")]
    public class QaTicket : ISoftDeleted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProjectId { get; private set; }
        public int DocumentTypeId { get; private set; }
        [MaxLength(450)]
        public string QaUserId { get; private set; } = String.Empty;
        [MaxLength(QaAssignmentConst.MODE_MAX_LENGTH)]
        public string Mode { get; private set; } = QaAssignmentConst.MODE_FULL;
        public int DocumentCount { get; private set; }
        public int SampleSize { get; private set; }
        // Phiếu nhập liệu (operation.AssignmentTicket) mà phiếu chấm mẫu này chấm; không khoá ngoại vì khác module
        public int? DataTicketId { get; private set; }
        // Phần trăm mẫu của cấu hình lúc tạo phiếu; SampleSize là số mẫu thật của vòng hiện tại
        [Precision(5, 2)]
        public decimal SamplePercent { get; private set; }
        public int MaxFailed { get; private set; }
        [Precision(5, 2)]
        public decimal ThresholdPercent { get; private set; }
        [MaxLength(QaAssignmentConst.STRATEGY_CODE_MAX_LENGTH)]
        public string StrategyCode { get; private set; } = String.Empty;
        [MaxLength(QaAssignmentConst.STRATEGY_PARAMS_MAX_LENGTH)]
        public string? StrategyParamsJson { get; private set; }
        public int Seed { get; private set; }
        public bool StopEarlyOnReject { get; private set; }
        public int Round { get; private set; }
        public DateTime RoundStartedDate { get; private set; }
        public int RejectedCount { get; private set; }
        [MaxLength(QaAssignmentConst.TICKET_STATUS_MAX_LENGTH)]
        public string Status { get; private set; } = QaAssignmentConst.TICKET_STATUS_ACTIVE;
        public int ReviewedCount { get; private set; }
        public int FailedCount { get; private set; }
        public DateTime? ConcludedDate { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private QaTicket()
        {
        }

        public static QaTicket Create(int projectId, int documentTypeId, string qaUserId, string mode, int documentCount, int sampleSize, int maxFailed,
            decimal thresholdPercent, string strategyCode, string? strategyParamsJson, int seed, bool stopEarlyOnReject, string? createdBy,
            DateTime createdDate, int? dataTicketId = null, decimal samplePercent = 0)
        {
            return new QaTicket
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                QaUserId = qaUserId,
                Mode = mode,
                DocumentCount = documentCount,
                SampleSize = sampleSize,
                DataTicketId = dataTicketId,
                SamplePercent = samplePercent,
                MaxFailed = maxFailed,
                ThresholdPercent = thresholdPercent,
                StrategyCode = strategyCode,
                StrategyParamsJson = strategyParamsJson,
                Seed = seed,
                StopEarlyOnReject = stopEarlyOnReject,
                Round = 1,
                RoundStartedDate = createdDate,
                Status = QaAssignmentConst.TICKET_STATUS_ACTIVE,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        public static QaTicket CreateFull(int projectId, int documentTypeId, string qaUserId, int documentCount, string? createdBy, DateTime createdDate)
        {
            return new QaTicket
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                QaUserId = qaUserId,
                Mode = QaAssignmentConst.MODE_FULL,
                DocumentCount = documentCount,
                Round = 1,
                RoundStartedDate = createdDate,
                Status = QaAssignmentConst.TICKET_STATUS_ACTIVE,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        public List<SubmissionUser> AssignSubmissions(IEnumerable<QaCandidate> candidates, string? createdBy, DateTime createdDate)
        {
            return candidates
                .Select(candidate => SubmissionUser.Create(candidate.SubmissionId, ProjectId, DocumentTypeId, RoleConstants.ROLE_QA, QaUserId, Id,
                    createdBy, createdDate))
                .ToList();
        }

        public void AddDocuments(int count, string? modifiedBy, DateTime modifiedDate)
        {
            if (Status != QaAssignmentConst.TICKET_STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            DocumentCount += count;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public bool IsAssignedTo(string userId)
        {
            return QaUserId == userId;
        }

        // Phiếu chưa xong: chờ bốc mẫu, đang chấm, đang bị trả
        public bool IsOpen()
        {
            return QaAssignmentConst.OPEN_SAMPLE_STATUSES.Contains(Status);
        }

        public bool IsSample()
        {
            return Mode == QaAssignmentConst.MODE_SAMPLE;
        }

        // Ngưỡng số mẫu sai làm trượt (sai bằng ngưỡng là trượt)
        public int FailThreshold => MaxFailed + 1;

        public bool IsActiveFull()
        {
            return Mode == QaAssignmentConst.MODE_FULL && Status == QaAssignmentConst.TICKET_STATUS_ACTIVE;
        }

        public void EnsureReviewableBy(string userId, int submissionStatusQa)
        {
            if (Status == QaAssignmentConst.TICKET_STATUS_CANCELLED || !IsAssignedTo(userId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaNotAssignee);
            }
            if (Status == QaAssignmentConst.TICKET_STATUS_REJECTED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSubmissionLocked);
            }
            if (Status == QaAssignmentConst.TICKET_STATUS_PASSED && submissionStatusQa != SubmissionConst.QA_NOT_REVIEWED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaNotAssignee);
            }
        }

        public void Pass(string? modifiedBy, DateTime concludedDate)
        {
            if (Status != QaAssignmentConst.TICKET_STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            Status = QaAssignmentConst.TICKET_STATUS_PASSED;
            ConcludedDate = concludedDate;
            ModifiedBy = modifiedBy;
            ModifiedDate = concludedDate;
        }

        // Phiếu chấm mẫu chờ bốc mẫu của một phiếu nhập liệu đã kiểm xong hết
        public static QaTicket CreateSampleWaiting(int projectId, int documentTypeId, string qaUserId, int dataTicketId, int documentCount,
            string? createdBy, DateTime createdDate)
        {
            return new QaTicket
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                QaUserId = qaUserId,
                Mode = QaAssignmentConst.MODE_SAMPLE,
                DataTicketId = dataTicketId,
                DocumentCount = documentCount,
                Round = 0,
                RoundStartedDate = createdDate,
                Status = QaAssignmentConst.TICKET_STATUS_WAITING,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        // Bắt đầu một vòng chấm: từ chờ bốc mẫu (vòng 1) hoặc sau khi bị trả cả phiếu và người nhập rà lại xong (vòng sau)
        public void StartRound(int documentCount, int sampleSize, int maxFailed, decimal samplePercent, decimal thresholdPercent, string strategyCode,
            int seed, bool stopEarlyOnReject, string? modifiedBy, DateTime startedDate)
        {
            if (!IsSample() || Status is not (QaAssignmentConst.TICKET_STATUS_WAITING or QaAssignmentConst.TICKET_STATUS_REJECTED))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            DocumentCount = documentCount;
            SampleSize = sampleSize;
            MaxFailed = maxFailed;
            SamplePercent = samplePercent;
            ThresholdPercent = thresholdPercent;
            StrategyCode = strategyCode;
            Seed = seed;
            StopEarlyOnReject = stopEarlyOnReject;
            Round++;
            RoundStartedDate = startedDate;
            ReviewedCount = 0;
            FailedCount = 0;
            ConcludedDate = null;
            Status = QaAssignmentConst.TICKET_STATUS_ACTIVE;
            ModifiedBy = modifiedBy;
            ModifiedDate = startedDate;
        }

        // Số mẫu đã có lượt chấm đầu và số mẫu sai ở lượt đầu của vòng hiện tại
        public void RecordFirstReviews(int reviewedCount, int failedCount, string? modifiedBy, DateTime modifiedDate)
        {
            ReviewedCount = reviewedCount;
            FailedCount = failedCount;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        // Kết quả chốt của phiếu chấm mẫu đang chấm: trượt ngay khi số sai chạm ngưỡng (dừng sớm), đạt / trượt khi mọi mẫu đã có lượt đầu, còn lại null
        public string? Evaluate()
        {
            if (!IsSample() || Status != QaAssignmentConst.TICKET_STATUS_ACTIVE)
            {
                return null;
            }
            if (StopEarlyOnReject && FailedCount >= FailThreshold)
            {
                return QaAssignmentConst.TICKET_STATUS_REJECTED;
            }
            if (ReviewedCount < SampleSize)
            {
                return null;
            }
            return FailedCount <= MaxFailed ? QaAssignmentConst.TICKET_STATUS_PASSED : QaAssignmentConst.TICKET_STATUS_REJECTED;
        }

        // Trả cả phiếu: chờ người nhập rà lại rồi bốc vòng sau
        public void Reject(string? modifiedBy, DateTime concludedDate)
        {
            if (Status != QaAssignmentConst.TICKET_STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            Status = QaAssignmentConst.TICKET_STATUS_REJECTED;
            RejectedCount++;
            ConcludedDate = concludedDate;
            ModifiedBy = modifiedBy;
            ModifiedDate = concludedDate;
        }

        // Phiếu chờ bốc mẫu đổi sang QA mới được phân cho người nhập; trả false khi đã đúng QA đó
        public bool ChangeWaitingQa(string qaUserId, string? modifiedBy, DateTime modifiedDate)
        {
            if (Status != QaAssignmentConst.TICKET_STATUS_WAITING)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            if (QaUserId == qaUserId)
            {
                return false;
            }
            QaUserId = qaUserId;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
            return true;
        }

        // Văn bản rời phiếu (về pool / bị thu hồi)
        public void DecreaseDocuments(int count, string? modifiedBy, DateTime modifiedDate)
        {
            DocumentCount = Math.Max(0, DocumentCount - count);
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void Cancel(string? modifiedBy, DateTime modifiedDate)
        {
            if (!IsOpen())
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            Status = QaAssignmentConst.TICKET_STATUS_CANCELLED;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }
    }
}
