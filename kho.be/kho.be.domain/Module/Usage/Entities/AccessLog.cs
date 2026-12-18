using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Nhật ký mở tệp tài liệu (QCVN 12:2026/BCA: có địa chỉ nguồn, tài khoản, thời điểm; không sửa, không ghi đè).
    // Chỉ thêm, giữ vô hạn nên không có trường xoá mềm; tên người, mã hồ sơ, mã văn bản chụp lúc ghi để còn đọc được khi người / mã đổi
    [Table(nameof(AccessLog), Schema = DbSchemas.SuDung)]
    [Index(nameof(CreatedDate), Name = $"IX_{nameof(AccessLog)}_{nameof(CreatedDate)}")]
    [Index(nameof(UserId), Name = $"IX_{nameof(AccessLog)}_{nameof(UserId)}")]
    [Index(nameof(DossierId), Name = $"IX_{nameof(AccessLog)}_{nameof(DossierId)}")]
    public class AccessLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        [MaxLength(450)]
        public string? UserId { get; set; }
        // Họ tên người mở lúc ghi (không có họ tên thì tên đăng nhập)
        [MaxLength(AccessLogConst.USER_NAME_MAX_LENGTH)]
        public string? UserName { get; set; }
        public int Action { get; set; }
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        [MaxLength(ArchiveConst.FILE_CODE_MAX_LENGTH)]
        public string FileCode { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.DOC_ID_MAX_LENGTH)]
        public string? DocId { get; set; }
        [MaxLength(AccessLogConst.IP_ADDRESS_MAX_LENGTH)]
        public string? IpAddress { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
