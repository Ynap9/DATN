using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Db;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Operation.Assignments.Entities
{
    // Dự án chấm mẫu: mỗi người nhập của cặp (dự án, loại văn bản) có đúng một QA chấm; một QA nhận nhiều người nhập
    [Table(nameof(QaReviewerAssignment), Schema = DbSchemas.Operation)]
    [Index(nameof(ProjectId), nameof(DocumentTypeId), nameof(QaUserId), Name = $"IX_{nameof(QaReviewerAssignment)}_{nameof(ProjectId)}_{nameof(DocumentTypeId)}_{nameof(QaUserId)}")]
    public class QaReviewerAssignment : ISoftDeleted
    {
        public const string UniqueDataUserIndexName = $"IX_{nameof(QaReviewerAssignment)}_{nameof(ProjectId)}_{nameof(DocumentTypeId)}_{nameof(DataUserId)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int ProjectId { get; private set; }
        public int DocumentTypeId { get; private set; }
        [MaxLength(450)]
        public string DataUserId { get; private set; } = String.Empty;
        [MaxLength(450)]
        public string QaUserId { get; private set; } = String.Empty;
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private QaReviewerAssignment()
        {
        }

        public static QaReviewerAssignment Create(int projectId, int documentTypeId, string dataUserId, string qaUserId, string? createdBy, DateTime createdDate)
        {
            return new QaReviewerAssignment
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                DataUserId = dataUserId,
                QaUserId = qaUserId,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        // Trả true khi QA thực sự đổi (phân lại đúng QA cũ thì không ghi gì)
        public bool ChangeQa(string qaUserId, string? modifiedBy, DateTime modifiedDate)
        {
            if (QaUserId == qaUserId)
            {
                return false;
            }
            QaUserId = qaUserId;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
            return true;
        }

        public void Remove(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }
    }
}
