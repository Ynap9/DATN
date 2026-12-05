using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Db;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Construction.Projects.Entities
{
    [Table(nameof(ProjectDocumentTypeDocumentField), Schema = DbSchemas.Construction)]
    [Index(nameof(DocumentFieldId), Name = $"IX_{nameof(ProjectDocumentTypeDocumentField)}_{nameof(DocumentFieldId)}")]
    public class ProjectDocumentTypeDocumentField : ISoftDeleted
    {
        public int ProjectId { get; private set; }
        public int DocumentTypeId { get; private set; }
        public int DocumentFieldId { get; private set; }
        public string FieldImport { get; private set; } = String.Empty;
        public int OrderFieldImport { get; private set; }
        public bool IsChargeable { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private ProjectDocumentTypeDocumentField()
        {
        }

        public static ProjectDocumentTypeDocumentField Create(int projectId, int documentTypeId, int documentFieldId, string fieldImport,
            int orderFieldImport, bool isChargeable, string? createdBy, DateTime? createdDate)
        {
            return new ProjectDocumentTypeDocumentField
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                DocumentFieldId = documentFieldId,
                FieldImport = fieldImport,
                OrderFieldImport = orderFieldImport,
                IsChargeable = isChargeable,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        // Đổi cột import của trường trong dự án; trả false khi tên cột và thứ tự cột đều không đổi (tên cột so đúng chữ)
        public bool UpdateFieldImport(string fieldImport, int orderFieldImport, string? modifiedBy, DateTime modifiedDate)
        {
            if (FieldImport == fieldImport && OrderFieldImport == orderFieldImport)
            {
                return false;
            }

            FieldImport = fieldImport;
            OrderFieldImport = orderFieldImport;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
            return true;
        }

        // Đổi cờ Tính tiền của trường trong dự án; trả false khi cờ không đổi
        public bool ChangeChargeable(bool isChargeable, string? modifiedBy, DateTime modifiedDate)
        {
            if (IsChargeable == isChargeable)
            {
                return false;
            }

            IsChargeable = isChargeable;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
            return true;
        }

        public void Delete(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }

        // Khôi phục cấu hình khi gắn lại loại văn bản, cờ Tính tiền lấy theo trường hiện tại
        public void Restore(bool isChargeable, string? restoredBy, DateTime restoredDate)
        {
            Deleted = false;
            DeletedDate = null;
            DeletedBy = null;
            IsChargeable = isChargeable;
            ModifiedBy = restoredBy;
            ModifiedDate = restoredDate;
        }
    }
}
