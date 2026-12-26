using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(ArchiveDossier), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(ArchiveDossier)}")]
    [Index(nameof(FondsId), nameof(GroupId), IsUnique = false, Name = $"IX_{nameof(ArchiveDossier)}_{nameof(FondsId)}_{nameof(GroupId)}")]
    [Index(nameof(FileCode), IsUnique = false, Name = $"IX_{nameof(ArchiveDossier)}_{nameof(FileCode)}")]
    [Index(nameof(AccessionId), IsUnique = false, Name = $"IX_{nameof(ArchiveDossier)}_{nameof(AccessionId)}")]
    [Index(nameof(AccessionPackageId), IsUnique = false, Name = $"IX_{nameof(ArchiveDossier)}_{nameof(AccessionPackageId)}")]
    public class ArchiveDossier : ISoftDelted
    {
        // Một mã hồ sơ chỉ có một hồ sơ Đang lưu; hồ sơ chờ trùng / xem xét hủy cùng mã không bị chặn
        public const string UniqueActiveFileCodeIndexName = $"IX_{nameof(ArchiveDossier)}_{nameof(FileCode)}_Active";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int FondsId { get; set; }
        public int GroupId { get; set; }
        public int AccessionId { get; set; }
        // ZIP đã mang hồ sơ vào: một ZIP thu nộp có thể chứa nhiều hồ sơ nên không đủ với AccessionPackage.DossierId
        public int? AccessionPackageId { get; set; }
        public int AgencyId { get; set; }
        public int Status { get; set; }
        // Hồ sơ (SIP_hoso) hoặc gói tài liệu (SIP_tailieu), cùng bảng
        public int Kind { get; set; } = ArchiveConst.KIND_DOSSIER;
        // Nguồn gốc của gói tài liệu theo bảng mã source (0 văn bản đi, 1 văn bản đến); hồ sơ để null
        [MaxLength(ArchiveConst.SOURCE_MAX_LENGTH)]
        public string? Source { get; set; }
        // Mã hồ sơ không unique: hồ sơ trùng mã cùng nằm trong bảng khi chờ xử lý trùng / xem xét hủy
        [MaxLength(ArchiveConst.FILE_CODE_MAX_LENGTH)]
        public string FileCode { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.TITLE_MAX_LENGTH)]
        public string Title { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.MAINTENANCE_MAX_LENGTH)]
        public string Maintenance { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.MODE_MAX_LENGTH)]
        public string Mode { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.LANGUAGE_MAX_LENGTH)]
        public string Language { get; set; } = String.Empty;
        [Column(TypeName = "date")]
        public DateTime? StartDate { get; set; }
        [Column(TypeName = "date")]
        public DateTime? EndDate { get; set; }
        [MaxLength(ArchiveConst.KEYWORD_MAX_LENGTH)]
        public string? Keyword { get; set; }
        public int TotalDoc { get; set; }
        public int? NumberOfPaper { get; set; }
        public int NumberOfPage { get; set; }
        [MaxLength(ArchiveConst.FORMAT_MAX_LENGTH)]
        public string? Format { get; set; }
        [MaxLength(ArchiveConst.INFOR_SIGN_MAX_LENGTH)]
        public string? InforSign { get; set; }
        [MaxLength(ArchiveConst.CONFIDENCE_LEVEL_MAX_LENGTH)]
        public string? ConfidenceLevel { get; set; }
        [MaxLength(ArchiveConst.PAPER_FILE_CODE_MAX_LENGTH)]
        public string? PaperFileCode { get; set; }
        public bool RiskRecovery { get; set; }
        [MaxLength(ArchiveConst.RISK_RECOVERY_STATUS_MAX_LENGTH)]
        public string? RiskRecoveryStatus { get; set; }
        [MaxLength(ArchiveConst.DESCRIPTION_MAX_LENGTH)]
        public string? Description { get; set; }
        public int? ExpiryYear { get; set; }
        public int? DuplicateOfId { get; set; }
        // RECORDSTATUS khai trong METS của gói nộp, dùng để gợi ý cách quyết trùng; null là NEW
        [MaxLength(ArchiveConst.RECORD_STATUS_MAX_LENGTH)]
        public string? RecordStatus { get; set; }
        // Lựa chọn quyết trùng (DUPLICATE_DECISION_*) của hồ sơ thu nộp Chờ duyệt: chỉ ghi, áp khi phê duyệt
        public int? DuplicateDecision { get; set; }
        [MaxLength(ArchiveConst.DECISION_NOTE_MAX_LENGTH)]
        public string? DecisionNote { get; set; }
        public string? DecidedBy { get; set; }
        public DateTime? DecidedDate { get; set; }
        // OBJID của gói SIP đã đưa hồ sơ vào kho, ghi lại trong AIP để truy ngược về gói nộp
        [MaxLength(ArchiveConst.AIP_OBJID_MAX_LENGTH)]
        public string? SipObjid { get; set; }
        [MaxLength(ArchiveConst.OBJECT_KEY_MAX_LENGTH)]
        public string? AipObjectKey { get; set; }
        [MaxLength(ArchiveConst.AIP_OBJID_MAX_LENGTH)]
        public string? AipObjid { get; set; }
        public DateTime? AipBuiltDate { get; set; }
        // Mã băm tệp ZIP của gói AIP lúc dựng, dùng so khi kiểm định
        [MaxLength(ArchiveConst.SHA256_LENGTH)]
        public string? AipSha256 { get; set; }
        // Giờ của dấu thời gian niêm phong gói AIP; null là gói chưa niêm phong
        public DateTime? AipSealedDate { get; set; }
        // Bật ngay khi thêm hồ sơ, dựng AIP xong mới tắt: tiến trình chết giữa chừng vẫn còn cờ để dựng lại
        public bool AipOutdated { get; set; }
        // Mức công bố cho độc giả và khoanh vùng theo hai trục độc giả (null = cả hai); chỉ đổi qua đề xuất công bố đã duyệt,
        // không nằm trong đặc tả nên không bật AipOutdated
        public int PublishLevel { get; set; } = PublishConst.LEVEL_HIDDEN;
        public int? PublishNationalityScope { get; set; }
        public int? PublishOrganizationScope { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        public string? DeletedBy { get; set; }
    }
}
