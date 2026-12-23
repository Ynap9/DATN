using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Module.Auth.Dtos.User;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.domain.Module.Auth.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Auth.Implements
{
    public class UserService : BaseService, IUserService
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IMailExternal _mailExternal;
        private readonly ITokenRevocationService _tokenRevocationService;
        private readonly IPermissionService _permissionService;

        public UserService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UserService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            UserManager<AppUser> userManager, IMailExternal mailExternal, ITokenRevocationService tokenRevocationService, IPermissionService permissionService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _userManager = userManager;
            _mailExternal = mailExternal;
            _tokenRevocationService = tokenRevocationService;
            _permissionService = permissionService;
        }

        public ViewMeDto GetMe()
        {
            _logger.LogInformation($"{nameof(GetMe)}");
            var currentUserId = getCurrentUserId();
            return (from u in _khoDbContext.Users
                    where u.Id == currentUserId && !u.Deleted
                    select new ViewMeDto
                    {
                        Id = u.Id,
                        UserName = u.UserName ?? "",
                        FullName = u.FullName,
                        Email = u.Email ?? "",
                        Roles = (from ur in _khoDbContext.UserRoles
                                 join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                                 where ur.UserId == u.Id
                                 select new UserRoleDto
                                 {
                                     Id = r.Id,
                                     Name = r.Name,
                                     Description = r.Description,
                                     Permissions = (from rp in _khoDbContext.RolePermissions
                                                    join p in _khoDbContext.Permissions on rp.PermissionKey equals p.Key
                                                    where rp.RoleId == r.Id
                                                    select new UserPermissionDto
                                                    {
                                                        Key = p.Key,
                                                        Description = p.Description,
                                                        ParentKey = p.ParentKey,
                                                        Module = p.Module,
                                                    }).ToList(),
                                 }).ToList(),
                    }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
        }

        // Phân trang người dùng chưa xoá, tìm theo tên đăng nhập / họ tên / email / tên vai trò, lọc theo vai trò
        public PagingResult<ViewUserDto> FindPaging(FindPagingUserDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var now = DateTimeOffset.UtcNow;
            var query = from u in _khoDbContext.Users
                        join c in _khoDbContext.Users on u.CreatedBy equals c.Id into creators
                        from c in creators.DefaultIfEmpty()
                        where !u.Deleted
                            && (string.IsNullOrEmpty(dto.Keyword)
                                || u.UserName!.Contains(dto.Keyword)
                                || u.FullName.Contains(dto.Keyword)
                                || u.Email!.Contains(dto.Keyword)
                                || (from ur in _khoDbContext.UserRoles
                                    join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                                    where ur.UserId == u.Id && r.Name.Contains(dto.Keyword)
                                    select ur).Any())
                            && (dto.RoleId == null || _khoDbContext.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == dto.RoleId))
                        orderby u.CreatedDate descending
                        select new ViewUserDto
                        {
                            Id = u.Id,
                            UserName = u.UserName ?? "",
                            FullName = u.FullName,
                            Email = u.Email ?? "",
                            Roles = (from ur in _khoDbContext.UserRoles
                                     join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                                     where ur.UserId == u.Id
                                     select new UserRolePaging { Id = r.Id, Name = r.Name }).ToList(),
                            IsLocked = u.LockoutEnd != null && u.LockoutEnd > now,
                            CreatedBy = c != null ? c.UserName : null,
                            CreatedDate = u.CreatedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<ViewUserDto> { Items = items, TotalItems = total };
        }

        // Tạo tài khoản kèm vai trò rồi gửi mail mật khẩu. Tạo user (UserManager tự lưu) và gắn vai trò là hai lần ghi nên cần transaction;
        // mail gửi sau commit để không giữ transaction trong lúc chờ mạng. removeWhenMailFails: người nhận chỉ có mật khẩu qua mail (độc giả
        // tự đăng ký) thì mail lỗi phải xoá hẳn tài khoản, vì tên đăng nhập đã xoá mềm không dùng lại được; trả Id tài khoản vừa tạo
        public async Task<string> Create(CreateUserDto dto, bool removeWhenMailFails = false)
        {
            _logger.LogInformation($"{nameof(Create)} userName={dto.UserName}, email={dto.Email}, roleIds={string.Join(",", dto.RoleId)}, isRandomPassword={dto.IsRandomPassword}");
            var password = dto.IsRandomPassword
                ? CryptoUtils.GenerateRandomString(UserConstants.PasswordLength)
                : ValidationUtils.ValidatePassword(dto.Password, dto.PasswordConfirm);
            EnsureUserNameAvailable(dto.UserName);
            EnsureEmailAvailable(dto.Email);
            var roleIds = dto.RoleId.Distinct().ToList();
            EnsureRolesExist(roleIds);

            var user = new AppUser
            {
                UserName = dto.UserName,
                FullName = dto.FullName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                EmailConfirmed = true,
            };
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                var result = await _userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    throw new UserFriendlyException(ErrorCodes.AuthErrorCreateUser, string.Join("; ", result.Errors.Select(e => e.Description)));
                }
                _khoDbContext.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = user.Id, RoleId = roleId }));
                AddAuditLog(AuditLogConstants.ACTION_USER_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo người dùng {user.UserName}",
                    null, new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber, RoleIds = roleIds });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            try
            {
                await _mailExternal.SendAccountCreatedAsync(dto.Email, dto.UserName, password);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Create)} gửi mail tài khoản lỗi, userName={dto.UserName}");
                if (!removeWhenMailFails)
                {
                    throw new UserFriendlyException(ErrorCodes.AuthErrorSendAccountMailFailed);
                }
                using var transaction = _khoDbContext.Database.BeginTransaction();
                _khoDbContext.UserRoles.Where(ur => ur.UserId == user.Id).ExecuteDelete();
                AddAuditLog(AuditLogConstants.ACTION_USER_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xoá người dùng {user.UserName} vì không gửi được mail tài khoản");
                // DeleteAsync xoá cứng và lưu DbContext (gồm dòng audit)
                await _userManager.DeleteAsync(user);
                transaction.Commit();
                throw new UserFriendlyException(ErrorCodes.AuthErrorAccountMailFailedNotCreated);
            }
            return user.Id;
        }

        // Người dùng sửa thông tin của chính mình; tài khoản đã xoá báo không tìm thấy
        public async Task Update(UpdateUserDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} dto={JsonSerializer.Serialize(dto)}");
            var user = FindActiveUser(getCurrentUserId());
            var oldData = new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber };
            if (!string.IsNullOrWhiteSpace(dto.UserName) && dto.UserName != user.UserName)
            {
                EnsureUserNameAvailable(dto.UserName);
                user.UserName = dto.UserName;
            }
            if (!string.IsNullOrWhiteSpace(dto.Email) && dto.Email != user.Email)
            {
                EnsureEmailAvailable(dto.Email);
                user.Email = dto.Email;
            }
            if (!string.IsNullOrWhiteSpace(dto.FullName))
            {
                user.FullName = dto.FullName;
            }
            if (!string.IsNullOrWhiteSpace(dto.PhoneNumber))
            {
                user.PhoneNumber = dto.PhoneNumber;
            }
            AddAuditLog(AuditLogConstants.ACTION_USER_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật người dùng {user.UserName}",
                oldData,
                new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber });
            // UpdateAsync chuẩn hoá lại tên / email rồi lưu cả DbContext (gồm dòng audit vừa thêm)
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorUpdateUser, string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        // Xoá mềm tài khoản và vai trò của nó, đổi security stamp để chặn refresh; giữ dòng tài khoản để còn tra tên.
        // Đổi stamp (UserManager tự lưu) và xoá vai trò là hai lần ghi nên cần transaction; thu hồi phiên sau khi commit
        public async Task Delete(string userId)
        {
            _logger.LogInformation($"{nameof(Delete)} userId={userId}");
            var user = FindActiveUser(userId);
            var userRoles = _khoDbContext.UserRoles.Where(ur => ur.UserId == userId).ToList();
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                user.Deleted = true;
                foreach (var userRole in userRoles)
                {
                    userRole.Deleted = true;
                }
                AddAuditLog(AuditLogConstants.ACTION_USER_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa người dùng {user.UserName}",
                    new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber, RoleIds = userRoles.Select(ur => ur.RoleId) }, null);
                var result = await _userManager.UpdateSecurityStampAsync(user);
                if (!result.Succeeded)
                {
                    throw new UserFriendlyException(ErrorCodes.AuthErrorDeleteUser, string.Join("; ", result.Errors.Select(e => e.Description)));
                }
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await _tokenRevocationService.RevokeUserTokensAsync(userId);
        }

        // Người dùng đổi mật khẩu của chính mình; mọi phiên cấp trước đó bị thu hồi, kể cả phiên đang đổi
        public async Task ChangePassword(ChangePasswordDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(ChangePassword)} userId={userId}");
            var user = FindActiveUser(userId);
            var newPassword = ValidationUtils.ValidatePassword(dto.NewPassword, dto.NewPasswordConfirm);
            if (!await _userManager.CheckPasswordAsync(user, dto.CurrentPassword))
            {
                throw new UserFriendlyException(ErrorCodes.AuthInvalidPassword);
            }
            if (dto.CurrentPassword == newPassword)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Mật khẩu mới phải khác mật khẩu hiện tại");
            }
            AddAuditLog(AuditLogConstants.ACTION_USER_CHANGE_PASSWORD, AuditLogConstants.ACTION_TYPE_UPDATE, $"Người dùng {user.UserName} đổi mật khẩu");
            // ChangePasswordAsync đổi cả security stamp và lưu DbContext (gồm dòng audit)
            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, newPassword);
            if (!result.Succeeded)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorChangePassword, string.Join("; ", result.Errors.Select(e => e.Description)));
            }
            await _tokenRevocationService.RevokeUserTokensAsync(userId);
        }

        // Thay toàn bộ vai trò của người dùng; xoá cứng dòng cũ (chạy ngay) rồi thêm dòng mới nên cần transaction.
        // Phiên đang mang vai trò cũ bị thu hồi để người dùng đăng nhập lại lấy vai trò mới
        public async Task UpdateRoleUser(UpdateRoleUserDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateRoleUser)} dto={JsonSerializer.Serialize(dto)}");
            var user = FindActiveUser(dto.UserId);
            var oldRoleIds = _khoDbContext.UserRoles.Where(ur => ur.UserId == dto.UserId).Select(ur => ur.RoleId).ToList();
            var roleIds = dto.RoleId.Distinct().ToList();
            EnsureRolesExist(roleIds);
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                // Dòng đã xoá mềm vẫn giữ khoá ghép, phải bỏ qua bộ lọc để xoá hết rồi mới thêm lại được
                _khoDbContext.UserRoles.IgnoreQueryFilters().Where(ur => ur.UserId == dto.UserId).ExecuteDelete();
                _khoDbContext.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = dto.UserId, RoleId = roleId }));
                AddAuditLog(AuditLogConstants.ACTION_USER_UPDATE_ROLE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật vai trò của người dùng {user.UserName}",
                    new { dto.UserId, RoleIds = oldRoleIds }, new { dto.UserId, RoleIds = roleIds });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await _tokenRevocationService.RevokeUserTokensAsync(dto.UserId);
        }

        public List<string> GetRoleNames(string userId)
        {
            _logger.LogInformation($"{nameof(GetRoleNames)} userId={userId}");
            return _permissionService.GetRoleNames(userId);
        }

        // Tài khoản đã xoá mềm coi như không tồn tại
        private AppUser FindActiveUser(string userId)
        {
            var user = _khoDbContext.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null || user.Deleted)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
            }
            return user;
        }

        // Tên đăng nhập của tài khoản đã xoá mềm không dùng lại được
        private void EnsureUserNameAvailable(string userName)
        {
            var normalizedUserName = _userManager.NormalizeName(userName);
            var existingUser = _khoDbContext.Users.FirstOrDefault(u => u.NormalizedUserName == normalizedUserName);
            if (existingUser != null)
            {
                throw new UserFriendlyException(ErrorCodes.Found, existingUser.Deleted ? "Tên đăng nhập thuộc tài khoản đã xoá" : "Tên đăng nhập đã tồn tại");
            }
        }

        // Email của tài khoản đã xoá mềm không dùng lại được
        private void EnsureEmailAvailable(string email)
        {
            var normalizedEmail = _userManager.NormalizeEmail(email);
            var existingUser = _khoDbContext.Users.FirstOrDefault(u => u.NormalizedEmail == normalizedEmail);
            if (existingUser != null)
            {
                throw new UserFriendlyException(ErrorCodes.Found, existingUser.Deleted ? "Email thuộc tài khoản đã xoá" : "Email đã tồn tại");
            }
        }

        // Phải chọn ít nhất một vai trò và mọi vai trò đều còn
        private void EnsureRolesExist(List<int> roleIds)
        {
            if (roleIds.Count == 0 || _khoDbContext.Roles.Count(r => roleIds.Contains(r.Id)) != roleIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            }
        }
    }
}
