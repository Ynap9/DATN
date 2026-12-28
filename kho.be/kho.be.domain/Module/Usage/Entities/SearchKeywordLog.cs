using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Usage;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Từ khoá đã tìm kèm người tìm, để đối soát và gợi ý từ hay tìm; tách cán bộ / độc giả để gợi ý cho độc giả không lộ từ của cán bộ
    [Table(nameof(SearchKeywordLog), Schema = DbSchemas.SuDung)]
    [Index(nameof(CreatedDate), Name = $"IX_{nameof(SearchKeywordLog)}_{nameof(CreatedDate)}")]
    [Index(nameof(UserId), nameof(CreatedDate), Name = $"IX_{nameof(SearchKeywordLog)}_{nameof(UserId)}_{nameof(CreatedDate)}")]
    [Index(nameof(Audience), nameof(KeywordNormalized), Name = $"IX_{nameof(SearchKeywordLog)}_{nameof(Audience)}_{nameof(KeywordNormalized)}")]
    public class SearchKeywordLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        [MaxLength(SearchKeywordConst.KEYWORD_MAX_LENGTH)]
        public string Keyword { get; set; } = String.Empty;
        // Chữ thường, bỏ dấu, để gộp các cách gõ của cùng một từ
        [MaxLength(SearchKeywordConst.KEYWORD_MAX_LENGTH)]
        public string KeywordNormalized { get; set; } = String.Empty;
        // SearchKeywordConst.AUDIENCE_*
        public int Audience { get; set; }
        [MaxLength(450)]
        public string? UserId { get; set; }
        // Họ tên chụp lúc tìm để còn đọc được khi tài khoản đổi tên hoặc bị xoá
        [MaxLength(AccessLogConst.USER_NAME_MAX_LENGTH)]
        public string? UserName { get; set; }
        // SearchKeywordConst.TAB_*
        public int SearchTab { get; set; }
        public int ResultCount { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
