namespace kho.be.applications.Module.Auth.Dtos.User
{
    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; } = String.Empty;
        public string NewPassword { get; set; } = String.Empty;
        public string NewPasswordConfirm { get; set; } = String.Empty;
    }
}
