namespace kho.be.applications.Module.Usage.Dtos.ArchiveSearch
{
    public class GetListPublicDocumentDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? CodeNumber { get; set; }
        public string? CodeNotation { get; set; }
        public string? IssuedDate { get; set; }
        public string? Subject { get; set; }
        public string? NumberOfPage { get; set; }
    }
}
