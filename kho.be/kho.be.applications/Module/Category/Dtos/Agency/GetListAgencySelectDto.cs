namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class GetListAgencySelectDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
    }
}
