namespace kho.be.applications.Module.Category.Dtos.DocumentType
{
    public class ViewDocumentFieldDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int Source { get; set; }
        public int? DataType { get; set; }
        public int? MaxLength { get; set; }
        public string? CodeGroup { get; set; }
        public int? Requirement { get; set; }
        public bool AllowEdit { get; set; }
        public bool ShowOnTable { get; set; }
        public bool Searchable { get; set; }
        public int SortOrder { get; set; }
        public bool CanEditFlagAllowEdit { get; set; }
    }
}
