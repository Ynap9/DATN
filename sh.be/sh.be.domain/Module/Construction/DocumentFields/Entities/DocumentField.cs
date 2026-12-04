using Microsoft.EntityFrameworkCore;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sh.be.domain.Module.Construction.DocumentFields.Entities
{
    [Table(nameof(DocumentField), Schema = DbSchemas.Construction)]
    [Index(nameof(DocumentTypeId), nameof(Field), Name = $"IX_{nameof(DocumentField)}_{nameof(DocumentTypeId)}_{nameof(Field)}")]
    [Index(nameof(DocumentTypeId), nameof(OrderTableView), Name = $"IX_{nameof(DocumentField)}_{nameof(DocumentTypeId)}_{nameof(OrderTableView)}")]
    public class DocumentField : ISoftDeleted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; private set; }
        public int DocumentTypeId { get; private set; }
        public string Name { get; private set; } = String.Empty;
        public string Field { get; private set; } = String.Empty;
        public string FieldType { get; private set; } = "string";
        public int? EnumId { get; private set; }
        public string? FieldImport { get; private set; }
        public bool IsShow { get; private set; }
        public int OrderTableView { get; private set; }
        public int OrderListView { get; private set; }
        public bool IsShowTableView { get; private set; }
        public bool IsShowListView { get; private set; }
        public int? Width { get; private set; }
        public bool IsChargeable { get; private set; }
        public string? FieldNameOcr { get; private set; }
        public bool IsFieldOcr { get; private set; }
        public string? CreatedBy { get; private set; }
        public DateTime? CreatedDate { get; private set; }
        public string? ModifiedBy { get; private set; }
        public DateTime? ModifiedDate { get; private set; }
        public DateTime? DeletedDate { get; private set; }
        public bool Deleted { get; private set; }
        public string? DeletedBy { get; private set; }

        private DocumentField()
        {
        }

        public static DocumentField Create(int documentTypeId, string name, string field, string fieldType, int? enumId, string? fieldImport, bool isShow,
            bool isChargeable, string? fieldNameOcr, bool isFieldOcr, int order,
            string? createdBy, DateTime? createdDate)
        {
            EnsureValidNameAndField(name, field);
            return new DocumentField
            {
                DocumentTypeId = documentTypeId,
                Name = name,
                Field = field,
                FieldType = fieldType,
                EnumId = enumId,
                FieldImport = fieldImport,
                IsShow = isShow,
                OrderTableView = order,
                OrderListView = order,
                IsShowTableView = true,
                IsShowListView = true,
                IsChargeable = isChargeable,
                FieldNameOcr = fieldNameOcr,
                IsFieldOcr = isFieldOcr,
                CreatedBy = createdBy,
                CreatedDate = createdDate,
            };
        }

        public void Update(string name, string field, string fieldType, int? enumId, string? fieldImport, bool isShow,
            bool isShowTableView, bool isShowListView, int? width,
            bool isChargeable, string? fieldNameOcr, bool isFieldOcr, string? modifiedBy, DateTime modifiedDate)
        {
            EnsureValidNameAndField(name, field);
            Name = name;
            Field = field;
            FieldType = fieldType;
            EnumId = enumId;
            FieldImport = fieldImport;
            IsShow = isShow;
            IsShowTableView = isShowTableView;
            IsShowListView = isShowListView;
            Width = width;
            IsChargeable = isChargeable;
            FieldNameOcr = fieldNameOcr;
            IsFieldOcr = isFieldOcr;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void UpdateSetting(bool isShow, bool isChargeable, bool isFieldOcr, string? fieldNameOcr,
            string? modifiedBy, DateTime modifiedDate)
        {
            IsShow = isShow;
            IsChargeable = isChargeable;
            IsFieldOcr = isFieldOcr;
            if (isFieldOcr)
            {
                FieldNameOcr = fieldNameOcr;
            }
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void ChangeOrderTableView(int order, string? modifiedBy, DateTime modifiedDate)
        {
            OrderTableView = order;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void ChangeOrderListView(int order, string? modifiedBy, DateTime modifiedDate)
        {
            OrderListView = order;
            ModifiedBy = modifiedBy;
            ModifiedDate = modifiedDate;
        }

        public void Delete(string? deletedBy, DateTime deletedDate)
        {
            Deleted = true;
            DeletedDate = deletedDate;
            DeletedBy = deletedBy;
        }

        // Tên / mã chỉ có khoảng trắng coi như rỗng, kiểm tên trước; giá trị hợp lệ giữ nguyên, không cắt khoảng trắng
        private static void EnsureValidNameAndField(string name, string field)
        {
            if (String.IsNullOrWhiteSpace(name))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, DocumentFieldConst.NAME_REQUIRED_MESSAGE);
            }
            if (String.IsNullOrWhiteSpace(field))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, DocumentFieldConst.FIELD_REQUIRED_MESSAGE);
            }
        }
    }
}
