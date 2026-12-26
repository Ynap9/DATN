using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Packaging.Entities
{
    [Table(nameof(PackageSession), Schema = DbSchemas.DongGoi)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PackageSession)}")]
    public class PackageSession : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int PackageType { get; set; }
        [MaxLength(20)]
        public string MetadataTypes { get; set; } = String.Empty;
        [MaxLength(500)]
        public string? RootFolderName { get; set; }
        [MaxLength(PackageSessionConst.STATUS_MAX_LENGTH)]
        public string Status { get; set; } = String.Empty;
        public int TotalDocument { get; set; }
        public int DoneDocument { get; set; }
        public int ErrorDocument { get; set; }
        public int WarningDocument { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        [MaxLength(2000)]
        public string? FailReason { get; set; }
        public string? MatchReport { get; set; }
        public DateTime ExpiredDate { get; set; }
        [MaxLength(PackageSessionConst.STATUS_MAX_LENGTH)]
        public string? BuildStatus { get; set; }
        public int BuildTotal { get; set; }
        public int BuildDone { get; set; }
        [MaxLength(2000)]
        public string? BuildFailReason { get; set; }
        [MaxLength(50)]
        public string? FondsCode { get; set; }
        [MaxLength(256)]
        public string? BuiltBy { get; set; }
        [MaxLength(PackageBuildConst.ARCHIVE_MAX_LENGTH)]
        public string? ArchiveCode { get; set; }
        [MaxLength(PackageBuildConst.ARCHIVE_MAX_LENGTH)]
        public string? ArchiveName { get; set; }
        // Mã đăng ký yêu cầu nộp của lần nộp, ghi vào gói SIP
        [MaxLength(PackageBuildConst.REGISTRATION_CODE_MAX_LENGTH)]
        public string? RegistrationCode { get; set; }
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
