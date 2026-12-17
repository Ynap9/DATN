namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class ViewAgencyDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public string ShortName { get; set; } = String.Empty;
        public string? ParentName { get; set; }
        public int Status { get; set; }
        public int AccountCount { get; set; }
        public List<string>? FondsCodes { get; set; }
    }
}
