namespace kho.be.applications.Module.Category.Dtos.FormTemplate
{
    public class GetListFormTemplateDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Source { get; set; }
        public string SourceName { get; set; } = String.Empty;
        public string Module { get; set; } = String.Empty;
        public string ModuleName { get; set; } = String.Empty;
        public string Basis { get; set; } = String.Empty;
        public DateTime? ModifiedDate { get; set; }
    }
}
