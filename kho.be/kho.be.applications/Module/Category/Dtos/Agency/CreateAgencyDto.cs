namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class CreateAgencyDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public string ShortName { get; set; } = String.Empty;
        public string? ParentName { get; set; }
        public string? Address { get; set; }
        public string? ContactName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Note { get; set; }
    }
}
