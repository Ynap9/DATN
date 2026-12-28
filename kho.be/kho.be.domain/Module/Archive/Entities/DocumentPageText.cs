using kho.be.shared.Constants.Db;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Chữ của từng trang văn bản, giữ lại để dựng lại chỉ mục tìm kiếm mà không phải đọc lại PDF. Huỷ văn bản thì xoá cứng
    [Table(nameof(DocumentPageText), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(DocumentId), nameof(PageNumber), IsUnique = true, Name = $"IX_{nameof(DocumentPageText)}_{nameof(DocumentId)}_{nameof(PageNumber)}")]
    public class DocumentPageText
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        public int DocumentId { get; set; }
        // Bắt đầu từ 1
        public int PageNumber { get; set; }
        public string Text { get; set; } = String.Empty;
        // SearchIndexConst.TEXT_SOURCE_*
        public int Source { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
