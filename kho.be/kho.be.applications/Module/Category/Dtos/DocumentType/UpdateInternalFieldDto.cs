namespace kho.be.applications.Module.Category.Dtos.DocumentType
{
    public class UpdateInternalFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public int? MaxLength { get; set; }
        public bool AllowEdit { get; set; }
        public bool ShowOnTable { get; set; }
        public bool Searchable { get; set; }
    }
}
