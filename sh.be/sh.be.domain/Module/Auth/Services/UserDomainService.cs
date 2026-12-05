using sh.be.domain.Module.Auth.Entities;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Utils;

namespace sh.be.domain.Module.Auth.Services
{
    public class UserDomainService
    {
        private readonly IUserRepository _userRepository;

        public UserDomainService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public string ResolveInitialPassword(bool isRandomPassword, string? password, string? passwordConfirm)
        {
            return isRandomPassword
                ? CryptoUtils.GenerateRandomString(UserConstants.PasswordLength)
                : ValidationUtils.ValidatePassword(password, passwordConfirm);
        }

        // Tài khoản đã xoá mềm coi như không tồn tại
        public async Task<AppUser> EnsureUserExistsAsync(string userId)
        {
            var user = await _userRepository.FindByIdAsync(userId);
            if (user == null || user.Deleted)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
            }
            return user;
        }

        public async Task EnsureUniqueAsync(string userName, string email)
        {
            await EnsureUserNameAvailableAsync(userName);
            await EnsureEmailAvailableAsync(email);
        }

        public async Task EnsureProfileChangeAllowedAsync(AppUser user, string? userName, string? email)
        {
            if (!string.IsNullOrWhiteSpace(userName) && userName != user.UserName)
            {
                await EnsureUserNameAvailableAsync(userName);
            }
            if (!string.IsNullOrWhiteSpace(email) && email != user.Email)
            {
                await EnsureEmailAvailableAsync(email);
            }
        }

        // Tên đăng nhập của tài khoản đã xoá mềm không dùng lại được
        private async Task EnsureUserNameAvailableAsync(string userName)
        {
            var existingUser = await _userRepository.FindByNameAsync(userName);
            if (existingUser != null)
            {
                throw new UserFriendlyException(ErrorCodes.Found, existingUser.Deleted ? "Tên đăng nhập thuộc tài khoản đã xoá" : "Tên đăng nhập đã tồn tại");
            }
        }

        // Email của tài khoản đã xoá mềm không dùng lại được
        private async Task EnsureEmailAvailableAsync(string email)
        {
            var existingUser = await _userRepository.FindByEmailAsync(email);
            if (existingUser != null)
            {
                throw new UserFriendlyException(ErrorCodes.Found, existingUser.Deleted ? "Email thuộc tài khoản đã xoá" : "Email đã tồn tại");
            }
        }

        public async Task<string> ValidatePasswordChangeAsync(AppUser user, string currentPassword, string? newPassword, string? newPasswordConfirm)
        {
            var validatedPassword = ValidationUtils.ValidatePassword(newPassword, newPasswordConfirm);

            if (!await _userRepository.CheckPasswordAsync(user, currentPassword))
            {
                throw new UserFriendlyException(ErrorCodes.AuthInvalidPassword);
            }
            if (currentPassword == validatedPassword)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Mật khẩu mới phải khác mật khẩu hiện tại");
            }
            return validatedPassword;
        }
    }
}
