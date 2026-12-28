using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Search;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Hàng đợi hồ sơ cần cập nhật lên máy chủ tìm kiếm. Ghi cùng lần lưu với thay đổi của hồ sơ nên máy chủ tìm kiếm tắt cũng không sót;
    // cập nhật xong thì xoá dòng
    [Table(nameof(SearchOutbox), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(NextAttemptDate), Name = $"IX_{nameof(SearchOutbox)}_{nameof(NextAttemptDate)}")]
    public class SearchOutbox
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        public int DossierId { get; set; }
        public DateTime CreatedDate { get; set; }
        // Số lần đã thử mà lỗi
        public int Attempts { get; set; }
        public DateTime NextAttemptDate { get; set; }
        [MaxLength(SearchIndexConst.LAST_ERROR_MAX_LENGTH)]
        public string? LastError { get; set; }
    }
}
