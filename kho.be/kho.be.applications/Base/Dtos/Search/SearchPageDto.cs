namespace kho.be.applications.Base.Dtos.Search
{
    // Một trang văn bản trong chỉ mục tìm kiếm
    public class SearchPageDto
    {
        public int DocumentId { get; set; }
        public int DossierId { get; set; }
        public int PageNumber { get; set; }
        // Trống khi trang không có chữ hoặc chữ hỏng; trang vẫn tìm được theo đặc tả
        public string? Content { get; set; }
        public int TextSource { get; set; }

        public string DocId { get; set; } = String.Empty;
        public string FileCode { get; set; } = String.Empty;
        public string? CodeNumber { get; set; }
        public string? CodeNotation { get; set; }
        public DateTime? IssuedDate { get; set; }

        public string? Subject { get; set; }
        public string? OrganName { get; set; }
        public string? TypeName { get; set; }
        public string? Keyword { get; set; }
        public string DossierTitle { get; set; } = String.Empty;
        public string? DossierKeyword { get; set; }

        public int FondsId { get; set; }
        public int GroupId { get; set; }
        public int DocumentTypeId { get; set; }

        public int Status { get; set; }
        public string Mode { get; set; } = String.Empty;
        public int PublishLevel { get; set; }
        public int? NationalityScope { get; set; }
        public int? OrganizationScope { get; set; }

        // Ngày sửa của hồ sơ lúc lập chỉ mục, để đối soát
        public DateTime? SourceDate { get; set; }
    }
}
