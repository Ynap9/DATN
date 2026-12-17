using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    // Trường TT05 chỉ giữ phần hiển thị; kiểu / độ dài / bắt buộc / nhóm mã đọc từ PackageSchemaField. DataType, MaxLength chỉ có ở trường nội bộ
    [Table(nameof(DocumentField), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(DocumentField)}")]
    [Index(nameof(DocumentTypeId), nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class DocumentField : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(DocumentField)}_{nameof(DocumentTypeId)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int DocumentTypeId { get; set; }
        [MaxLength(DocumentTypeConst.FIELD_CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(DocumentTypeConst.FIELD_LABEL_MAX_LENGTH)]
        public string Label { get; set; } = String.Empty;
        public int Source { get; set; }
        public int? DataType { get; set; }
        public int? MaxLength { get; set; }
        public bool AllowEdit { get; set; }
        public bool ShowOnTable { get; set; }
        public bool Searchable { get; set; }
        public int SortOrder { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        [MaxLength(450)]
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
