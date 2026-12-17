namespace kho.be.applications.Module.Category.Dtos.DocumentType
{
    public class GetListDocumentTypeDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Tt05FieldCount { get; set; }
        public int InternalFieldCount { get; set; }
        public int AllowEditCount { get; set; }
        public int SearchableCount { get; set; }
        public int DocumentCount { get; set; }
    }
}
