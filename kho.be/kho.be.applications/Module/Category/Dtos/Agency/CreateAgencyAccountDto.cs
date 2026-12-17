namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class CreateAgencyAccountDto
    {
        public string UserName { get; set; } = String.Empty;
        public string FullName { get; set; } = String.Empty;
        public string Email { get; set; } = String.Empty;
        public string? PhoneNumber { get; set; }
        public bool IsRandomPassword { get; set; }
        public string? Password { get; set; }
        public string? PasswordConfirm { get; set; }
    }
}
