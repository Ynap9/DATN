namespace kho.be.applications.Module.Category.Dtos.DocumentType
{
    public class ViewCommonFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public string? CodeGroup { get; set; }
        public bool Searchable { get; set; }
    }
}
