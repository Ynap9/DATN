namespace kho.be.applications.Module.Usage.Dtos.SearchKeyword
{
    public class ViewSearchKeywordDto
    {
        public long Id { get; set; }
        public DateTime CreatedDate { get; set; }
        // Họ tên chụp lúc tìm
        public string? UserName { get; set; }
        // Tên đăng nhập hiện tại của tài khoản
        public string? Account { get; set; }
        public int Audience { get; set; }
        public string AudienceName { get; set; } = String.Empty;
        public string Keyword { get; set; } = String.Empty;
        public int SearchTab { get; set; }
        public string SearchTabName { get; set; } = String.Empty;
        public int ResultCount { get; set; }
    }
}
