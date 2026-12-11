namespace kho.be.applications.Module.Auth.Dtos.User
{
    public class UpdateRoleUserDto
    {
        public string UserId {  get; set; } = String.Empty;
        public List<int>RoleId { get; set; } =new List<int>();
    }
}
