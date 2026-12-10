using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace sh.be.domain.Module.Construction.Submissions.Entities
{
    [Table(nameof(Submission), Schema = DbSchemas.Construction)]
    [Index(nameof(FileName), Name = $"IX_{nameof(Submission)}_{nameof(FileName)}")]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), nameof(StatusCheck), Name = "IX_Submission_ProjectId_DocumentTypeId_StatusCheck")]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), nameof(StatusQa), Name = "IX_Submission_ProjectId_DocumentTypeId_StatusQa")]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), nameof(Box), nameof(ProfileRange),
        Name = $"IX_{nameof(Submission)}_{nameof(ProjectId)}_{nameof(DocumentTypeId)}_{nameof(Box)}_{nameof(ProfileRange)}")]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), nameof(FileName), nameof(ProfileRange), nameof(Box), IsUnique = true,
        Name = UniqueKeyIndexName)]
    public class Submission : ISoftDeleted
    {
        public const string UniqueKeyIndexName = $"IX_{nameof(Submission)}_{nameof(ProjectId)}_{nameof(DocumentTypeId)}_{nameof(FileName)}_{nameof(ProfileRange)}_{nameof(Box)}";
        private static readonly JsonSerializerOptions ChangedDatasJsonOptions = new(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProjectId { get; private set; }
        public int DocumentTypeId { get; private set; }
        [MaxLength(500)]
        public string Name { get; private set; } = String.Empty;
        [MaxLength(255)]
        public string FileName { get; private set; } = String.Empty;
        [MaxLength(1000)]
        public string FileUrlGoogleDrive { get; private set; } = String.Empty;
        [MaxLength(1000)]
        public string FileUrlGstore { get; private set; } = String.Empty;
        [MaxLength(1000)]
        public string FileUrlS3Object { get; private set; } = String.Empty;
        [MaxLength(100)]
        public string ProfileRange { get; private set; } = String.Empty;
        [MaxLength(100)]
        public string Box { get; private set; } = String.Empty;
        public int StatusCheck { get; private set; } = SubmissionConst.NOT_CHECKED;
        public int StatusQa { get; private set; } = SubmissionConst.QA_NOT_REVIEWED;
        [MaxLength(1000)]
        public string? QaReason { get; private set; }
        [MaxLength(450)]
        public string? QaBy { get; private set; }
        public DateTime? QaDate { get; private set; }
        public int? PageCount { get; private set; }
        [MaxLength(1000)]
        public string? SignedObjectKey { get; private set; }
        public DateTime? SignedDate { get; private set; }
        public int? SigningBatchId { get; private set; }
        // Lúc giải phóng kho xoá PDF gốc trên MinIO; khác null thì bản ký (SignedObjectKey) là bản duy nhất còn lại
        public DateTime? SourceReleasedDate { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private Submission()
        {
        }

        public static Submission Create(int projectId, int documentTypeId, string fileName, string profileRange, string box, string fileUrl,
            string? createdBy, DateTime createdDate, int? pageCount = null)
        {
            var trimmedFileName = fileName.Trim();
            var trimmedFileUrl = fileUrl.Trim();

            var submission = new Submission
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                Name = trimmedFileName,
                FileName = trimmedFileName,
                ProfileRange = profileRange.Trim(),
                Box = box.Trim(),
                FileUrlGoogleDrive = trimmedFileUrl,
                FileUrlGstore = trimmedFileUrl,
                FileUrlS3Object = trimmedFileUrl,
                StatusCheck = SubmissionConst.NOT_CHECKED,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
            if (pageCount.HasValue)
            {
                submission.SetPageCount(pageCount.Value);
            }

            return submission;
        }

        public SubmissionData CreateData(int documentFieldId, string data, int indexRow, string indexGoogleSheet,
            string? createdBy, DateTime createdDate)
        {
            return SubmissionData.Create(Id, ProjectId, DocumentTypeId, documentFieldId, data, indexRow, indexGoogleSheet,
                createdBy, createdDate);
        }

        public bool IsChecked()
        {
            return StatusCheck == SubmissionConst.CHECKED;
        }

        // Số trang của văn bản: null = chưa có số trang, có số thì từ 1 đến PAGE_COUNT_MAX
        public void SetPageCount(int pageCount)
        {
            if (pageCount < 1 || pageCount > SubmissionConst.PAGE_COUNT_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Số trang phải từ 1 đến {SubmissionConst.PAGE_COUNT_MAX}");
            }
            PageCount = pageCount;
        }

        // Dự án đang nghiệm thu thì sửa văn bản đã QA đạt giữ kết quả QA đạt, không về Chờ QA (Task 74.5)
        // Dự án chấm mẫu thì sửa văn bản đã QA đạt cũng giữ Đạt (câu log tái kiểm tra thường)
        public SubmissionLog Check(string checkedBy, string userName, string? note, List<SubmissionDataChange> changes, DateTime checkedDate, bool isProjectAccepting,
            bool isQaSamplingProject = false)
        {
            var trimmedNote = note?.Trim();
            if (trimmedNote?.Length > SubmissionConst.CHECK_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Ghi chú tối đa {SubmissionConst.CHECK_NOTE_MAX_LENGTH} ký tự");
            }

            var changedDataCount = changes.Count;
            var oldStatus = StatusCheck;
            var isEditedAfterQa = oldStatus == SubmissionConst.CHECKED && StatusQa != SubmissionConst.QA_NOT_REVIEWED && changedDataCount > 0;
            var keepsQaPassedBySampling = isEditedAfterQa && isQaSamplingProject && StatusQa == SubmissionConst.QA_PASSED;
            var keepsQaPassed = isEditedAfterQa && isProjectAccepting && StatusQa == SubmissionConst.QA_PASSED && !keepsQaPassedBySampling;
            var needsQaAgain = isEditedAfterQa && !keepsQaPassed && !keepsQaPassedBySampling;
            var description = oldStatus switch
            {
                SubmissionConst.CHECKED when keepsQaPassed => $"Người dùng: {userName} đã tái kiểm tra hồ sơ, sửa {changedDataCount} trường khi dự án đang nghiệm thu, giữ kết quả QA đạt.",
                SubmissionConst.CHECKED when needsQaAgain => $"Người dùng: {userName} đã tái kiểm tra hồ sơ, sửa {changedDataCount} trường sau QA — cần QA lại.",
                SubmissionConst.CHECKED => $"Người dùng: {userName} đã tái kiểm tra hồ sơ.",
                SubmissionConst.RETURNED => $"Người dùng: {userName} đã kiểm tra lại hồ sơ bị trả lại.",
                _ => $"Người dùng: {userName} đã kiểm tra hồ sơ.",
            };

            if (oldStatus == SubmissionConst.RETURNED || needsQaAgain)
            {
                StatusQa = SubmissionConst.QA_NOT_REVIEWED;
                QaReason = null;
            }
            StatusCheck = SubmissionConst.CHECKED;
            ModifiedBy = checkedBy;
            ModifiedDate = checkedDate;

            return SubmissionLog.Create(Id, ProjectId, DocumentTypeId, checkedBy, oldStatus, StatusCheck, description,
                String.IsNullOrEmpty(trimmedNote) ? null : trimmedNote, changedDataCount, JsonSerializer.Serialize(changes, ChangedDatasJsonOptions),
                checkedBy, checkedDate);
        }

        // Văn bản ngoài mẫu tự đạt khi phiếu chấm mẫu đạt: QA của phiếu là người đạt, log đánh dấu tự đạt
        public SubmissionQaLog AutoPassQa(string qaUserId, string description, string? createdBy, DateTime passedDate)
        {
            var oldStatusQa = StatusQa;
            StatusQa = SubmissionConst.QA_PASSED;
            QaReason = null;
            QaBy = qaUserId;
            QaDate = passedDate;
            ModifiedDate = passedDate;
            return SubmissionQaLog.Create(Id, ProjectId, DocumentTypeId, qaUserId, oldStatusQa, StatusQa, StatusCheck, StatusCheck,
                null, description, createdBy, passedDate, true);
        }

        // Phiếu chấm mẫu trượt: văn bản về Trả lại; mẫu sai giữ kết quả và lý do riêng, văn bản khác về Chưa QA với lý do chung của phiếu
        public void ReturnBySampleTicket(string reason, string? modifiedBy, DateTime modifiedDate)
        {
            StatusCheck = SubmissionConst.RETURNED;
            if (StatusQa != SubmissionConst.QA_FAILED)
            {
                StatusQa = SubmissionConst.QA_NOT_REVIEWED;
                QaReason = reason;
            }
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        // Import đổi ô của văn bản đã QA: về Chờ QA như sửa tay, vẫn giữ trạng thái đã kiểm và không ghi SubmissionLog (Task 77.1)
        public void ResetQaAfterImport(string? modifiedBy, DateTime modifiedDate)
        {
            StatusQa = SubmissionConst.QA_NOT_REVIEWED;
            QaReason = null;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public SubmissionQaLog ReviewQa(int result, string? reason, IReadOnlyCollection<int> wrongDocumentFieldIds,
            IReadOnlyCollection<int> configuredDocumentFieldIds, string reviewedBy, string userName, DateTime reviewedDate)
        {
            if (!SubmissionConst.QA_RESULTS.Contains(result))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Kết quả QA chỉ nhận 1 (Đạt) hoặc 2 (Không đạt)");
            }
            if (StatusCheck != SubmissionConst.CHECKED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotCheckedForQa);
            }

            var trimmedReason = reason?.Trim();
            if (String.IsNullOrEmpty(trimmedReason))
            {
                trimmedReason = null;
            }
            if (result == SubmissionConst.QA_FAILED && trimmedReason == null)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaReasonRequired);
            }
            if (trimmedReason?.Length > SubmissionConst.QA_REASON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Lý do tối đa {SubmissionConst.QA_REASON_MAX_LENGTH} ký tự");
            }
            if (result == SubmissionConst.QA_FAILED)
            {
                if (wrongDocumentFieldIds.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaWrongFieldRequired);
                }
                if (wrongDocumentFieldIds.Distinct().Count() != wrongDocumentFieldIds.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionDataDuplicateField);
                }
                if (wrongDocumentFieldIds.Any(documentFieldId => !configuredDocumentFieldIds.Contains(documentFieldId)))
                {
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentFieldNotInProject);
                }
            }

            var oldStatusQa = StatusQa;
            var oldStatusCheck = StatusCheck;
            string description;
            if (result == SubmissionConst.QA_PASSED)
            {
                StatusQa = SubmissionConst.QA_PASSED;
                QaReason = null;
                description = $"Người dùng: {userName} đánh giá hồ sơ ĐẠT.";
            }
            else
            {
                StatusQa = SubmissionConst.QA_FAILED;
                QaReason = trimmedReason;
                StatusCheck = SubmissionConst.RETURNED;
                description = $"Người dùng: {userName} đánh giá hồ sơ KHÔNG ĐẠT và trả lại.";
            }

            QaBy = reviewedBy;
            QaDate = reviewedDate;
            ModifiedBy = reviewedBy;
            ModifiedDate = reviewedDate;

            return SubmissionQaLog.Create(Id, ProjectId, DocumentTypeId, reviewedBy, oldStatusQa, StatusQa, oldStatusCheck, StatusCheck,
                QaReason, description, reviewedBy, reviewedDate);
        }

        public string GetSignedObjectKey()
        {
            if (string.IsNullOrWhiteSpace(SignedObjectKey))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotSigned);
            }
            return SignedObjectKey;
        }

        public void EnsureBelongsTo(int projectId, int documentTypeId)
        {
            if (ProjectId != projectId || DocumentTypeId != documentTypeId)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotInDocumentType);
            }
        }

        public void Delete(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }
    }
}
