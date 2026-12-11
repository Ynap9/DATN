using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Construction.Projects.Entities
{
    [Table(nameof(Project), Schema = DbSchemas.Construction)]
    [Index(nameof(Name), Name = $"IX_{nameof(Project)}_{nameof(Name)}")]
    public class Project : ISoftDeleted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public string Name { get; private set; } = String.Empty;
        public bool Deleted { get; private set; }
        public DateTime? StartedAt { get; private set; }
        public DateTime? EndedAt { get; private set; }
        public int Status { get; private set; }
        public string UrlGoogleSheetSync { get; private set; } = String.Empty;
        public string GoogleSheetName { get; private set; } = String.Empty;
        public bool IsQaEnabled { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public string? DeletedBy { get; private set; }
        public DateTime? DeletedDate { get; private set; }

        private Project()
        {
        }

        public static Project Create(string name, DateTime? startedAt, DateTime? endedAt, bool isQaEnabled, string? createdBy, DateTime? createdDate)
        {
            EnsureValidPeriod(startedAt, endedAt);

            return new Project
            {
                Name = name,
                StartedAt = startedAt,
                EndedAt = endedAt,
                Status = ProjectConst.DOING,
                GoogleSheetName = name,
                IsQaEnabled = isQaEnabled,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        public void LinkGoogleSheet(string urlGoogleSheetSync)
        {
            UrlGoogleSheetSync = urlGoogleSheetSync;
        }

        public bool HasGoogleSheet()
        {
            return !string.IsNullOrEmpty(UrlGoogleSheetSync);
        }

        public void Update(string name, DateTime? startedAt, DateTime? endedAt, int status, string? modifiedBy, DateTime modifiedDate)
        {
            EnsureValidStatus(status);
            EnsureValidPeriod(startedAt, endedAt);
            // Lưu trữ chỉ đặt khi giải phóng kho (PDF gốc đã xoá) và không mở lại; giữ nguyên Lưu trữ thì vẫn sửa tên / ngày
            if (status != Status && status == ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectArchivedManual);
            }
            if (status != Status && Status == ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid, ProjectStorageReleaseConst.ARCHIVED_STATUS_CHANGE_MESSAGE);
            }
            // Vào / ra nghiệm thu và vào / ra Xong chỉ qua chức năng nghiệm thu để luôn kiểm điều kiện và ghi audit nghiệm thu
            if (status != Status && (Status == ProjectConst.ACCEPTING || Status == ProjectConst.DONE || status == ProjectConst.ACCEPTING || status == ProjectConst.DONE))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid, "Dùng chức năng nghiệm thu");
            }
            if (Status == ProjectConst.DOING && status == ProjectConst.EXPIRED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid,
                    "Trạng thái Hết hạn do hệ thống đặt khi qua ngày kết thúc, không chọn tay");
            }

            // Như 5sdb: Hết hạn ↔ Đang triển khai do ngày kết thúc quyết định; gia hạn = dời ngày kết thúc từ hôm nay trở đi (cùng mốc với Expire)
            var newStatus = status;
            if (Status == ProjectConst.EXPIRED)
            {
                var isEndedAtNotPassed = !endedAt.HasValue || endedAt.Value.Date >= modifiedDate.Date;
                if (!isEndedAtNotPassed && status == ProjectConst.DOING)
                {
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid,
                        "Ngày kết thúc đã qua. Dời ngày kết thúc từ hôm nay trở đi để gia hạn dự án");
                }
                newStatus = isEndedAtNotPassed ? ProjectConst.DOING : ProjectConst.EXPIRED;
            }

            Name = name;
            StartedAt = startedAt;
            EndedAt = endedAt;
            Status = newStatus;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        // Gia hạn = lần sửa đưa dự án từ Hết hạn về Đang triển khai (Task 78.1)
        public bool IsExtendedFrom(int oldStatus)
        {
            return oldStatus == ProjectConst.EXPIRED && Status == ProjectConst.DOING;
        }

        public void Delete(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }

        public bool Expire(DateTime today, string expiredBy, DateTime expiredDate)
        {
            // Dự án đang nghiệm thu quá hạn không tự chuyển Hết hạn, Admin tự chuyển (Task 74)
            if (Status != ProjectConst.DOING || !EndedAt.HasValue || EndedAt.Value.Date >= today.Date)
            {
                return false;
            }

            Status = ProjectConst.EXPIRED;
            ModifiedBy = expiredBy;
            ModifiedDate = expiredDate;
            return true;
        }

        public void StartAcceptance(string? modifiedBy, DateTime modifiedDate)
        {
            TransitionStatus(ProjectConst.ACCEPTANCE_START_STATUSES, ProjectConst.ACCEPTING, modifiedBy, modifiedDate);
        }

        public void FinishAcceptance(string? modifiedBy, DateTime modifiedDate)
        {
            TransitionStatus([ProjectConst.ACCEPTING], ProjectConst.DONE, modifiedBy, modifiedDate);
        }

        public void ReopenFromAcceptance(string? modifiedBy, DateTime modifiedDate)
        {
            TransitionStatus([ProjectConst.ACCEPTING], ProjectConst.DOING, modifiedBy, modifiedDate);
        }

        // Giải phóng kho xong mọi file thì dự án Đã xong chuyển Lưu trữ
        public void Archive(string? modifiedBy, DateTime modifiedDate)
        {
            TransitionStatus([ProjectConst.DONE], ProjectConst.ARCHIVED, modifiedBy, modifiedDate);
        }

        // Admin chuyển dự án đang nghiệm thu đã quá ngày kết thúc sang Hết hạn; PUT project vẫn không cho chọn tay Hết hạn
        public void ExpireAccepting(DateTime today, string? modifiedBy, DateTime modifiedDate)
        {
            if (Status != ProjectConst.ACCEPTING)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid, "Chỉ chuyển Hết hạn khi dự án đang nghiệm thu");
            }
            if (!EndedAt.HasValue || EndedAt.Value.Date >= today.Date)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid, "Dự án chưa quá ngày kết thúc");
            }

            Status = ProjectConst.EXPIRED;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        // OCR cả dự án ghi vào dữ liệu văn bản: Đang nghiệm thu / Đã xong đã chốt số liệu nên không cho chạy; Lưu trữ chỉ Admin
        public void EnsureAiOcrRunnable(bool isAdmin)
        {
            EnsureArchivedAdmin(isAdmin);
            if (Status == ProjectConst.ACCEPTING)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectAccepting, AiOcrConst.PROJECT_ACCEPTING_MESSAGE);
            }
            if (Status == ProjectConst.DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectDone, AiOcrConst.PROJECT_DONE_MESSAGE);
            }
        }

        public void EnsureImportable(bool isAdmin)
        {
            EnsureArchivedAdmin(isAdmin);
            if (Status == ProjectConst.ACCEPTING)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectAccepting);
            }
            if (Status == ProjectConst.DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectDone);
            }
            if (Status == ProjectConst.EXPIRED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectExpired);
            }
        }

        // Đang nghiệm thu / đã xong thì số liệu nghiệm thu đã chốt theo danh sách metadata hiện tại, không cho thêm / gỡ
        public void EnsureDocumentTypesChangeable(List<int> removedDocumentTypeIds, List<int> addedDocumentTypeIds, bool isAdmin)
        {
            if (removedDocumentTypeIds.Count == 0 && addedDocumentTypeIds.Count == 0)
            {
                return;
            }
            EnsureArchivedAdmin(isAdmin);
            if (Status == ProjectConst.ACCEPTING)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectAccepting, "Dự án đang nghiệm thu, không đổi được metadata");
            }
            if (Status == ProjectConst.DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectDone, "Dự án đã hoàn thành, không đổi được metadata");
            }
        }

        public void EnsureEditable(bool isSuperAdmin, bool isAdmin)
        {
            EnsureArchivedAdmin(isAdmin);
            if (Status == ProjectConst.DONE && !isSuperAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectDoneNotEditable);
            }
            if (Status == ProjectConst.EXPIRED && !isSuperAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectExpired);
            }
        }

        // Bốc / chấm mẫu chỉ khi dự án Đang triển khai, áp cả SuperAdmin; dự án mở lại thì làm tiếp
        public void EnsureSampleReviewable()
        {
            if (Status == ProjectConst.DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectDoneNotEditable);
            }
            if (Status == ProjectConst.EXPIRED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectExpired);
            }
            if (Status == ProjectConst.ACCEPTING)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectAccepting);
            }
            if (Status == ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectArchivedNotEditable, ProjectStorageReleaseConst.ARCHIVED_SAMPLE_MESSAGE);
            }
        }

        public void EnsureAcceptanceReportable()
        {
            if (Status != ProjectConst.ACCEPTING && Status != ProjectConst.DONE && Status != ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ xuất biên bản khi dự án đang nghiệm thu, đã xong hoặc lưu trữ");
            }
        }

        // Chỉ giải phóng kho dự án Đã xong: số liệu đã chốt, không còn ai sửa văn bản
        public void EnsureStorageReleasable()
        {
            if (Status != ProjectConst.DONE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotReleasable);
            }
        }

        // Dự án Lưu trữ: Admin / SuperAdmin như SuperAdmin ở mọi kiểm trạng thái, người khác bị chặn như Đã xong
        private void EnsureArchivedAdmin(bool isAdmin)
        {
            if (Status == ProjectConst.ARCHIVED && !isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectArchivedNotEditable);
            }
        }

        // Chỉ dự án đang nghiệm thu hoặc đã xong mới đưa vào lô ký số
        public void EnsureSignable()
        {
            if (!ProjectConst.SIGNABLE_STATUSES.Contains(Status))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorProjectNotSignable);
            }
        }

        public void EnsureQaEnabled()
        {
            if (!IsQaEnabled)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectQaDisabled);
            }
        }

        public List<ProjectDocumentType> AssignDocumentTypes(IEnumerable<int> documentTypeIds, string? assignedBy, DateTime? assignedDate)
        {
            return documentTypeIds
                .Select(documentTypeId => ProjectDocumentType.Create(Id, documentTypeId, assignedBy, assignedDate))
                .ToList();
        }

        private void TransitionStatus(IReadOnlyList<int> fromStatuses, int toStatus, string? modifiedBy, DateTime modifiedDate)
        {
            if (!fromStatuses.Contains(Status))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectStatusTransitionInvalid);
            }

            Status = toStatus;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        private static void EnsureValidStatus(int status)
        {
            if (!ProjectConst.STATUSES.Contains(status))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Trạng thái dự án không hợp lệ");
            }
        }

        private static void EnsureValidPeriod(DateTime? startedAt, DateTime? endedAt)
        {
            if (startedAt > endedAt)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Ngày bắt đầu không được sau ngày kết thúc");
            }
        }
    }
}
