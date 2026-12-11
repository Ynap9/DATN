namespace kho.be.applications.Module.Auth.Dtos.Role
{
    public class FindRoleByIdDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public string Description {  get; set; } = String.Empty;
    }
}
