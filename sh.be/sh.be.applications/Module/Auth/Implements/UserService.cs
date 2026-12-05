using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Cache;
using sh.be.applications.Base.Interfaces.External.Mail;
using sh.be.applications.Module.Auth.Dtos.User;
using sh.be.applications.Module.Auth.Interfaces.Services;
using sh.be.applications.Module.Auth.Interfaces.Queries;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Entities;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.domain.Module.Operation.StaffGroups.Repositories;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace sh.be.applications.Module.Auth.Implements
{
    public class UserService : BaseService, IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IUserQuery _userQuery;
        private readonly IMailExternal _mailExternal;
        private readonly UserDomainService _userDomainService;
        private readonly RoleDomainService _roleDomainService;
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly IStaffGroupRepository _staffGroupRepository;
        private readonly ProjectMemberDomainService _projectMemberDomainService;
        private readonly INotificationService _notificationService;
        private readonly ITokenRevocationExternal _tokenRevocation;

        public UserService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<UserService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IUserRepository userRepository, IRoleRepository roleRepository, IUserQuery userQuery, IMailExternal mailExternal,
            UserDomainService userDomainService, RoleDomainService roleDomainService, IProjectMemberRepository projectMemberRepository,
            IStaffGroupRepository staffGroupRepository, ProjectMemberDomainService projectMemberDomainService, INotificationService notificationService,
            ITokenRevocationExternal tokenRevocation
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _userQuery = userQuery;
            _mailExternal = mailExternal;
            _userDomainService = userDomainService;
            _roleDomainService = roleDomainService;
            _projectMemberRepository = projectMemberRepository;
            _staffGroupRepository = staffGroupRepository;
            _projectMemberDomainService = projectMemberDomainService;
            _notificationService = notificationService;
            _tokenRevocation = tokenRevocation;
        }

        public ViewMeDto GetMe()
        {
            _logger.LogInformation($"{nameof(GetMe)}");
            var currentUserId = getCurrentUserId();
            var infor = _userQuery.GetMe(currentUserId);
            if (infor == null)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
            }
            return infor;
        }

        public async Task<BaseResponsePagingDto<ViewUserDto>> FindPaging(FindPagingUserDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, dto={JsonSerializer.Serialize(dto)}");
            return await _userQuery.FindPaging(dto);
        }

        public async Task Create(CreateUserDto dto)
        {
            _logger.LogInformation($"{nameof(Create)}, userName={dto.UserName}, email={dto.Email}, roleIds={string.Join(",", dto.RoleId)}, isRandomPassword={dto.IsRandomPassword}");

            var password = _userDomainService.ResolveInitialPassword(dto.IsRandomPassword, dto.Password, dto.PasswordConfirm);

            await _userDomainService.EnsureUniqueAsync(dto.UserName, dto.Email);

            var roleIds = dto.RoleId.Distinct().ToList();
            await _roleDomainService.EnsureAllExistAsync(roleIds);
            await _roleDomainService.EnsureCompatibleAsync(roleIds);

            var currentUserId = getCurrentUserId();
            var user = AppUser.Create(dto.UserName, dto.FullName, dto.Email, dto.PhoneNumber, currentUserId, GetVietnamTime());

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _userRepository.CreateAsync(user, password);

                _userRepository.AddUserRoles(user.AssignRoles(roleIds, currentUserId, null));
                AddAuditLog(AuditLogConstants.ACTION_USER_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo người dùng {user.UserName}",
                    null, new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber, RoleIds = roleIds });
                await _unitOfWork.SaveChangesAsync();

                await _mailExternal.SendAccountCreatedAsync(dto.Email, dto.UserName, password);

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Create)}, userName={dto.UserName}, email={dto.Email}");
                await transaction.RollbackAsync();
                throw;
            }
        }


        // Người dùng sửa thông tin của chính mình; tài khoản đã xoá báo không tìm thấy
        public async Task Update(UpdateUserDto dto)
        {
            _logger.LogInformation($"{nameof(Update)}, userName={dto.UserName}, email={dto.Email}, fullName={dto.FullName}, phoneNumber={dto.PhoneNumber}");

            var userId = getCurrentUserId();
            var user = await _userDomainService.EnsureUserExistsAsync(userId);
            var oldData = new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber };

            await _userDomainService.EnsureProfileChangeAllowedAsync(user, dto.UserName, dto.Email);
            user.UpdateProfile(dto.UserName, dto.FullName, dto.Email, dto.PhoneNumber);

            AddAuditLog(AuditLogConstants.ACTION_USER_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật người dùng {user.UserName}",
                oldData, new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber });
            await _userRepository.UpdateAsync(user);
        }


        // Xoá mềm tài khoản: giữ dòng tài khoản để mọi nơi còn tra được tên, xoá mềm vai trò, đổi security stamp để chặn refresh;
        // gỡ khỏi mọi dự án (kể cả đã chốt) và mọi nhóm nhân viên, không gửi thông báo; access token đang còn hạn bị thu hồi sau khi commit
        public async Task Delete(string userId)
        {
            _logger.LogInformation($"{nameof(Delete)}");
            var now = GetVietnamTime();
            var userIdDeleted = getCurrentUserId();
            var user = await _userDomainService.EnsureUserExistsAsync(userId);

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                user.Delete(userIdDeleted, now);
                await _userRepository.UpdateSecurityStampAsync(user);

                var userRoles = await _userRepository.GetUserRolesAsync(userId);
                foreach (var userRole in userRoles)
                {
                    userRole.Delete(userIdDeleted, now);
                }
                await RemoveProjectMembersAsync(user, await _projectMemberRepository.GetMembersOfUserAsync(userId, ProjectConst.STATUSES), userIdDeleted, now);
                await _staffGroupRepository.RemoveUserFromAllGroupsAsync(userId);
                AddAuditLog(AuditLogConstants.ACTION_USER_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa người dùng {user.UserName}",
                    new { user.Id, user.UserName, user.FullName, user.Email, user.PhoneNumber, RoleIds = userRoles.Select(ur => ur.RoleId) }, null);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await _tokenRevocation.RevokeUserTokensAsync(userId);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Delete)}, userId={userId}");
                await transaction.RollbackAsync();
                throw;
            }
        }


        // Người dùng đổi mật khẩu của chính mình; tài khoản đã xoá báo không tìm thấy. Mọi token cấp trước đó bị thu hồi, kể cả phiên đang đổi
        public async Task ChangePassword(ChangePasswordDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(ChangePassword)}, userId={userId}");

            var user = await _userDomainService.EnsureUserExistsAsync(userId);

            var newPassword = await _userDomainService.ValidatePasswordChangeAsync(user, dto.CurrentPassword, dto.NewPassword, dto.NewPasswordConfirm);

            AddAuditLog(AuditLogConstants.ACTION_USER_CHANGE_PASSWORD, AuditLogConstants.ACTION_TYPE_UPDATE, $"Người dùng {user.UserName} đổi mật khẩu");
            await _userRepository.ChangePasswordAsync(user, dto.CurrentPassword, newPassword);
            await _tokenRevocation.RevokeUserTokensAsync(userId);
        }

        // Thay toàn bộ vai trò của người dùng; tài khoản đã xoá báo không tìm thấy. Dòng thành viên ở dự án còn mở có vai trò bị bỏ thì gỡ, báo người bị gỡ từng cặp.
        // Token mang vai trò cũ bị thu hồi để người dùng refresh lấy token mang vai trò mới
        public async Task UpdateRoleUser(UpdateRoleUserDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateRoleUser)}, dto = {JsonSerializer.Serialize(dto)}");
            var userId = getCurrentUserId();
            var now = GetVietnamTime();
            var user = await _userDomainService.EnsureUserExistsAsync(dto.UserId);
            var oldRoleIds = await _userRepository.GetActiveRoleIdsAsync(dto.UserId);

            var roleIds = dto.RoleId.Distinct().ToList();
            await _roleDomainService.EnsureAllExistAsync(roleIds);
            await _roleDomainService.EnsureCompatibleAsync(roleIds);

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _userRepository.DeleteUserRolesAsync(dto.UserId);
                _userRepository.AddUserRoles(user.AssignRoles(roleIds, userId, now));
                var members = await _projectMemberRepository.GetMembersOfUserAsync(dto.UserId, ProjectConst.MEMBER_OPEN_STATUSES);
                var removedMembers = ProjectMemberDomainService.SelectMembersLosingRole(members, await _roleRepository.GetNamesByIdsAsync(roleIds));
                await RemoveProjectMembersAsync(user, removedMembers, userId, now);
                AddAuditLog(AuditLogConstants.ACTION_USER_UPDATE_ROLE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật vai trò của người dùng {user.UserName}",
                    new { dto.UserId, RoleIds = oldRoleIds }, new { dto.UserId, RoleIds = roleIds });
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                await _tokenRevocation.RevokeUserTokensAsync(dto.UserId);
                foreach (var member in removedMembers)
                {
                    await _notificationService.NotifyAsync(new NotifyRequestDto
                    {
                        Type = NotificationConst.TYPE_MEMBER_REMOVED,
                        ProjectId = member.ProjectId,
                        DocumentTypeId = member.DocumentTypeId,
                        UserIds = [member.UserId],
                        ActorUserId = userId,
                        ExcludeActor = true,
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(UpdateRoleUser)}, userId={dto.UserId}");
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<string>> GetRoleNames(string userId)
        {
            _logger.LogInformation($"{nameof(GetRoleNames)}, userId={userId}");
            return await _roleRepository.GetRoleNamesByUserIdAsync(userId);
        }

        // Gỡ từng dòng thành viên như nút Gỡ (thu hồi văn bản, Leader thì bỏ người quản lý), audit gỡ thành viên từng dòng
        private async Task RemoveProjectMembersAsync(AppUser user, List<ProjectMember> members, string currentUserId, DateTime now)
        {
            foreach (var member in members)
            {
                var project = await _projectMemberRepository.FindProjectAsync(member.ProjectId);
                var documentType = await _projectMemberRepository.FindDocumentTypeAsync(member.DocumentTypeId);
                var oldData = new { member.Id, member.UserId, member.Role, member.ManagedByUserId };
                var removal = await _projectMemberDomainService.RemoveMemberAsync(member, currentUserId, now);
                var revoke = removal.Revoke;
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_MEMBER_REMOVE, AuditLogConstants.ACTION_TYPE_DELETE,
                    $"Gỡ {user.UserName} khỏi dự án {project?.Name} / {documentType?.Name}, thu hồi {revoke.RevokedDocumentCount} văn bản",
                    oldData, new { revoke.RevokedDocumentCount, revoke.CancelledAssignmentTicketIds, revoke.CancelledQaTicketIds, revoke.CancelledQaOwnershipTicketIds, removal.UnmanagedMemberIds });
            }
        }
    }
}
