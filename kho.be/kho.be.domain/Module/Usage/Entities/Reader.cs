using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Hồ sơ độc giả tự đăng ký (TT05 Đ35.2, TT06 PL V), duyệt xong gắn tài khoản vai trò Độc giả
    [Table(nameof(Reader), Schema = DbSchemas.SuDung)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Reader)}")]
    [Index(nameof(UserId), IsUnique = false, Name = $"IX_{nameof(Reader)}_{nameof(UserId)}")]
    public class Reader : ISoftDelted
    {
        public const string UniqueActiveIdentityIndexName = $"IX_{nameof(Reader)}_{nameof(IdentityNo)}_Active";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(450)]
        public string? UserId { get; set; }
        [MaxLength(ReaderConst.FULL_NAME_MAX_LENGTH)]
        public string FullName { get; set; } = String.Empty;
        [Column(TypeName = "date")]
        public DateTime? BirthDate { get; set; }
        public bool IsVietnamese { get; set; }
        [MaxLength(ReaderConst.NATIONALITY_NAME_MAX_LENGTH)]
        public string NationalityName { get; set; } = String.Empty;
        [MaxLength(ReaderConst.IDENTITY_NO_MAX_LENGTH)]
        public string IdentityNo { get; set; } = String.Empty;
        [MaxLength(ReaderConst.EMAIL_MAX_LENGTH)]
        public string Email { get; set; } = String.Empty;
        [MaxLength(ReaderConst.PHONE_MAX_LENGTH)]
        public string? PhoneNumber { get; set; }
        [MaxLength(ReaderConst.ADDRESS_MAX_LENGTH)]
        public string? Address { get; set; }
        [MaxLength(ReaderConst.ORGANIZATION_MAX_LENGTH)]
        public string? Organization { get; set; }
        [MaxLength(ReaderConst.PRIORITY_NOTE_MAX_LENGTH)]
        public string? PriorityNote { get; set; }
        [MaxLength(ReaderConst.RESEARCH_TOPIC_MAX_LENGTH)]
        public string? ResearchTopic { get; set; }
        [MaxLength(ReaderConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        [MaxLength(500)]
        public string? AttachmentObjectKey { get; set; }
        [MaxLength(ReaderConst.FILE_NAME_MAX_LENGTH)]
        public string? AttachmentFileName { get; set; }
        public int Nationality { get; set; }
        public int OrganizationScope { get; set; }
        public int Status { get; set; }
        public DateTime Deadline { get; set; }
        [MaxLength(450)]
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedDate { get; set; }
        [MaxLength(ReaderConst.REJECT_REASON_MAX_LENGTH)]
        public string? RejectReason { get; set; }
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
