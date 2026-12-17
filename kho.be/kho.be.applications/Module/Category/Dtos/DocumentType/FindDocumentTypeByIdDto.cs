namespace kho.be.applications.Module.Category.Dtos.DocumentType
{
    public class FindDocumentTypeByIdDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public List<ViewDocumentFieldDto> Fields { get; set; } = [];
    }
}
