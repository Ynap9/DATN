using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(Accession), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Accession)}")]
    [Index(nameof(FondsId), IsUnique = false, Name = $"IX_{nameof(Accession)}_{nameof(FondsId)}")]
    [Index(nameof(RequestId), IsUnique = true, Name = UniqueRequestIdIndexName)]
    [Index(nameof(RegistrationId), IsUnique = false, Name = $"IX_{nameof(Accession)}_{nameof(RegistrationId)}")]
    [Index(nameof(AgencyId), nameof(AccessionNo), IsUnique = true, Name = UniqueAccessionNoIndexName)]
    public class Accession : ISoftDelted
    {
        public const string UniqueRequestIdIndexName = $"IX_{nameof(Accession)}_{nameof(RequestId)}";
        public const string UniqueAccessionNoIndexName = $"IX_{nameof(Accession)}_{nameof(AgencyId)}_{nameof(AccessionNo)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int FondsId { get; set; }
        public int AgencyId { get; set; }
        // Lần nộp của một đăng ký thu nộp (mọi gói của đăng ký chung một dòng); null với lần nạp gói của kho
        public int? RegistrationId { get; set; }
        // Lần nộp thứ n của cơ quan nộp (mọi phông); null khi mọi ZIP lỗi, không tính là lần nộp
        public int? AccessionNo { get; set; }
        public Guid RequestId { get; set; }
        public int Status { get; set; }
        public int? BackgroundTaskId { get; set; }
        public int PackageCount { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int PendingDuplicateCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedPackageCount { get; set; }
        public long TotalSize { get; set; }
        // Kết quả theo từng ZIP: tên, trạng thái, lỗi, cảnh báo
        public string? ResultJson { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        public string? DeletedBy { get; set; }
    }
}
