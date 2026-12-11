using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Dtos.Role;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.domain.Module.Auth.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Auth.Implements
{
    public class RoleService : BaseService, IRoleService
    {
        public RoleService(KhoDbContext khoDbContext, IMapper mapper, ILogger<RoleService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Danh sách vai trò cho ô chọn
        public List<GetListRoleDropDownDto> GetRoleDropDown()
        {
            _logger.LogInformation($"{nameof(GetRoleDropDown)}");
            return _khoDbContext.Roles
                .Select(r => new GetListRoleDropDownDto
                {
                    Id = r.Id,
                    Name = r.Name,
                }).ToList();
        }

        // Chi tiết một vai trò
        public FindRoleByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            return _khoDbContext.Roles
                .Where(r => r.Id == id)
                .Select(r => new FindRoleByIdDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
        }

        // Phân trang vai trò, tìm theo tên
        public PagingResult<GetListRoleDto> FindPaging(FindPagingRoleDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from r in _khoDbContext.Roles
                        where string.IsNullOrEmpty(dto.Keyword) || r.Name.Contains(dto.Keyword)
                        orderby r.Id
                        select new GetListRoleDto
                        {
                            Id = r.Id,
                            Name = r.Name,
                            Description = r.Description,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<GetListRoleDto> { Items = items, TotalItems = total };
        }

        // Cây quyền của vai trò, nút được cấp (kể cả suy theo cây) có IsChecked
        public List<GetRolePermissionTreeDto> GetPermissionTree(int roleId)
        {
            _logger.LogInformation($"{nameof(GetPermissionTree)} roleId={roleId}");
            if (!_khoDbContext.Roles.Any(r => r.Id == roleId))
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            }
            var permissions = _khoDbContext.Permissions.ToList();
            var rolePermissionKeys = _khoDbContext.RolePermissions.Where(rp => rp.RoleId == roleId).Select(rp => rp.PermissionKey).ToList();
            var grantedKeys = PermissionTreeUtils.ResolveGrantedKeys(permissions.Select(p => (p.Key, p.ParentKey)).ToList(), rolePermissionKeys);
            var nodes = permissions
                .Select(p => new GetRolePermissionTreeDto
                {
                    Key = p.Key,
                    ParentKey = p.ParentKey,
                    Description = p.Description,
                    Module = p.Module,
                    IsChecked = grantedKeys.Contains(p.Key),
                }).ToList();
            return TreeUtils.BuildTree(nodes, p => p.Key, p => p.ParentKey, p => p.Children);
        }

        // Thay toàn bộ quyền của vai trò theo cây FE gửi; xoá cứng dòng cũ rồi thêm dòng mới nên cần transaction
        public void UpdatePermission(UpdateRolePermissionDto dto)
        {
            _logger.LogInformation($"{nameof(UpdatePermission)} dto={JsonSerializer.Serialize(dto)}");
            if (!_khoDbContext.Roles.Any(r => r.Id == dto.RoleId))
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            }
            var oldPermissionKeys = _khoDbContext.RolePermissions.Where(rp => rp.RoleId == dto.RoleId).Select(rp => rp.PermissionKey).ToList();
            var checkedKeys = TreeUtils.Flatten(dto.Permissions, p => p.Children)
                .Where(p => p.IsChecked)
                .Select(p => p.Key)
                .Distinct()
                .ToList();
            var permissions = _khoDbContext.Permissions.ToList();
            var grantedKeys = PermissionTreeUtils.ResolveGrantedKeys(permissions.Select(p => (p.Key, p.ParentKey)).ToList(), checkedKeys);
            var rolePermissions = permissions
                .Where(p => grantedKeys.Contains(p.Key))
                .Select(p => new RolePermission
                {
                    RoleId = dto.RoleId,
                    PermissionKey = p.Key,
                    PermissionParentKey = p.ParentKey ?? String.Empty,
                }).ToList();

            using var transaction = _khoDbContext.Database.BeginTransaction();
            // Dòng đã xoá mềm vẫn giữ khoá ghép, phải bỏ qua bộ lọc để xoá hết rồi mới thêm lại được
            _khoDbContext.RolePermissions.IgnoreQueryFilters().Where(rp => rp.RoleId == dto.RoleId).ExecuteDelete();
            _khoDbContext.RolePermissions.AddRange(rolePermissions);
            AddAuditLog(AuditLogConstants.ACTION_ROLE_UPDATE_PERMISSION, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật quyền của vai trò có Id = {dto.RoleId}",
                new { dto.RoleId, PermissionKeys = oldPermissionKeys }, new { dto.RoleId, PermissionKeys = rolePermissions.Select(p => p.PermissionKey) });
            _khoDbContext.SaveChanges();
            transaction.Commit();
        }

        // Tạo vai trò mới (không phải vai trò hệ thống); tên không được trùng
        public void Create(CreateRoleDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            if (_khoDbContext.Roles.Any(r => r.Name == dto.Name))
            {
                throw new UserFriendlyException(ErrorCodes.Found, "Vai trò đã tồn tại");
            }
            var role = new Role
            {
                Name = dto.Name,
                Description = dto.Description,
            };
            _khoDbContext.Roles.Add(role);
            AddAuditLog(AuditLogConstants.ACTION_ROLE_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo vai trò {role.Name}",
                null, new { role.Name, role.Description });
            _khoDbContext.SaveChanges();
        }

        // Xoá mềm vai trò; vai trò hệ thống không xoá được vì seed và kiểm quyền dựa vào tên của chúng
        public void Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)} id={id}");
            var role = _khoDbContext.Roles.FirstOrDefault(r => r.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            if (role.IsSystem == 1)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Không xoá được vai trò hệ thống");
            }
            role.Deleted = true;
            AddAuditLog(AuditLogConstants.ACTION_ROLE_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa vai trò {role.Name}",
                new { role.Id, role.Name, role.Description }, null);
            _khoDbContext.SaveChanges();
        }

        // Sửa tên / mô tả vai trò; tên vai trò hệ thống giữ nguyên
        public void Update(int id, UpdateRoleDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var role = _khoDbContext.Roles.FirstOrDefault(r => r.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            if (role.IsSystem == 1 && role.Name != dto.Name)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Không đổi tên được vai trò hệ thống");
            }
            if (_khoDbContext.Roles.Any(r => r.Id != id && r.Name == dto.Name))
            {
                throw new UserFriendlyException(ErrorCodes.Found, "Vai trò đã tồn tại");
            }
            var oldData = new { role.Id, role.Name, role.Description };
            role.Name = dto.Name;
            role.Description = dto.Description;
            AddAuditLog(AuditLogConstants.ACTION_ROLE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật vai trò {role.Name}",
                oldData, new { role.Id, role.Name, role.Description });
            _khoDbContext.SaveChanges();
        }
    }
}
