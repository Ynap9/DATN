namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class ViewAgencyAccountDto
    {
        public string UserId { get; set; } = String.Empty;
        public string UserName { get; set; } = String.Empty;
        public string FullName { get; set; } = String.Empty;
        public string Email { get; set; } = String.Empty;
        public string? PhoneNumber { get; set; }
        public bool IsLocked { get; set; }
    }
}
