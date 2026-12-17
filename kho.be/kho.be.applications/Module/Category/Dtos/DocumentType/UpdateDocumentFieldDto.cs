namespace kho.be.applications.Module.Category.Dtos.DocumentType
{
    public class UpdateDocumentFieldDto
    {
        public int Id { get; set; }
        public string Label { get; set; } = String.Empty;
        public bool AllowEdit { get; set; }
        public bool ShowOnTable { get; set; }
        public bool Searchable { get; set; }
        public int SortOrder { get; set; }
    }
}
