namespace kho.be.applications.Module.Archive.Dtos.FullTextSearch
{
    public class GetListFullTextDocumentDto
    {
        public int DocumentId { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string DossierTitle { get; set; } = String.Empty;
        public string? CodeNumber { get; set; }
        public string? CodeNotation { get; set; }
        public string? IssuedDate { get; set; }
        public string? OrganName { get; set; }
        public string? Subject { get; set; }
        // Trích yếu đã mã hoá HTML, từ khớp nằm trong thẻ mark; null thì hiện Subject
        public string? SubjectHighlight { get; set; }
        public string? NumberOfPage { get; set; }
        public int PublishLevel { get; set; }
        public string PublishLevelName { get; set; } = String.Empty;
        public List<ViewFullTextPageDto> Pages { get; set; } = [];
    }

    public class ViewFullTextPageDto
    {
        public int PageNumber { get; set; }
        // Đoạn trích đã mã hoá HTML, từ khớp nằm trong thẻ mark
        public string Highlight { get; set; } = String.Empty;
    }
}
