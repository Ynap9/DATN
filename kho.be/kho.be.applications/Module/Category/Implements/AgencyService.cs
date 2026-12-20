using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Dtos.User;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Dtos.Agency;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.domain.Module.Category.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Category.Implements
{
    public class AgencyService : BaseService, IAgencyService
    {
        private readonly IUserService _userService;

        public AgencyService(KhoDbContext khoDbContext, IMapper mapper, ILogger<AgencyService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IUserService userService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _userService = userService;
        }

        // Phân trang cơ quan nộp, tìm theo mã / tên / ký hiệu, lọc trạng thái; đếm tài khoản chưa xoá
        public PagingResult<ViewAgencyDto> FindPaging(FindPagingAgencyDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from a in _khoDbContext.Agencies
                        where (string.IsNullOrEmpty(dto.Keyword)
                                || a.Code.Contains(dto.Keyword)
                                || a.Name.Contains(dto.Keyword)
                                || a.ShortName.Contains(dto.Keyword))
                            && (dto.Status == null || a.Status == dto.Status)
                        orderby a.Code
                        select new ViewAgencyDto
                        {
                            Id = a.Id,
                            Code = a.Code,
                            Name = a.Name,
                            ShortName = a.ShortName,
                            ParentName = a.ParentName,
                            Status = a.Status,
                            FondsCodes = _khoDbContext.Fonds.Where(f => f.AgencyId == a.Id).OrderBy(f => f.Code).Select(f => f.Code).ToList(),
                            AccountCount = (from au in _khoDbContext.AgencyUsers
                                            join u in _khoDbContext.Users on au.UserId equals u.Id
                                            where au.AgencyId == a.Id && !u.Deleted
                                            select au.Id).Count(),
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<ViewAgencyDto> { Items = items, TotalItems = total };
        }

        public FindAgencyByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var agency = FindAgency(id);
            return new FindAgencyByIdDto
            {
                Id = agency.Id,
                Code = agency.Code,
                Name = agency.Name,
                ShortName = agency.ShortName,
                ParentName = agency.ParentName,
                Address = agency.Address,
                ContactName = agency.ContactName,
                Phone = agency.Phone,
                Email = agency.Email,
                Note = agency.Note,
                Status = agency.Status,
                AccountCount = CountAccounts(agency.Id),
                HasAccession = HasAccession(agency.Id),
            };
        }

        // Danh sách cơ quan cho ô chọn ở màn khác; mặc định chỉ cơ quan đang hoạt động
        public List<GetListAgencySelectDto> FindForSelect(bool includeInactive)
        {
            _logger.LogInformation($"{nameof(FindForSelect)} includeInactive={includeInactive}");
            return _khoDbContext.Agencies
                .Where(a => includeInactive || a.Status == AgencyConst.STATUS_ACTIVE)
                .OrderBy(a => a.Code)
                .Select(a => new GetListAgencySelectDto
                {
                    Id = a.Id,
                    Code = a.Code,
                    Name = a.Name,
                    Status = a.Status,
                }).ToList();
        }

        // Thêm cơ quan nộp, trạng thái đang hoạt động; mã định danh không trùng
        public void Create(CreateAgencyDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            Normalize(dto);
            ValidateAgency(dto);
            if (_khoDbContext.Agencies.Any(a => a.Code == dto.Code))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyCodeExists);
            }
            var agency = new Agency { Status = AgencyConst.STATUS_ACTIVE };
            Apply(agency, dto);
            _khoDbContext.Agencies.Add(agency);
            AddAuditLog(AuditLogConstants.ACTION_AGENCY_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, String.Format(AgencyConst.AUDIT_CREATE_FORMAT, agency.Code),
                null, ToAuditData(agency));
            _khoDbContext.SaveChanges();
        }

        // Sửa thông tin cơ quan nộp; mã định danh và ký hiệu viết tắt khoá lại khi cơ quan đã có lần nộp
        public void Update(UpdateAgencyDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} dto={JsonSerializer.Serialize(dto)}");
            Normalize(dto);
            ValidateAgency(dto);
            var agency = FindAgency(dto.Id);
            // Mã định danh và ký hiệu viết tắt đã in vào lần nộp nên khoá khi cơ quan đã có lần nộp
            if ((agency.Code != dto.Code || agency.ShortName != dto.ShortName) && HasAccession(agency.Id))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyHasAccession);
            }
            if (_khoDbContext.Agencies.Any(a => a.Id != dto.Id && a.Code == dto.Code))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyCodeExists);
            }
            var oldData = ToAuditData(agency);
            Apply(agency, dto);
            agency.ModifiedBy = getCurrentUserId();
            agency.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_AGENCY_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(AgencyConst.AUDIT_UPDATE_FORMAT, agency.Code),
                oldData, ToAuditData(agency));
            _khoDbContext.SaveChanges();
        }

        public void ChangeStatus(int id, int status)
        {
            _logger.LogInformation($"{nameof(ChangeStatus)} id={id} status={status}");
            if (!AgencyConst.STATUS_NAMES.ContainsKey(status))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, AgencyConst.STATUS_INVALID_MESSAGE);
            }
            var agency = FindAgency(id);
            if (agency.Status == status)
            {
                return;
            }
            var oldStatus = agency.Status;
            agency.Status = status;
            agency.ModifiedBy = getCurrentUserId();
            agency.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_AGENCY_CHANGE_STATUS, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(AgencyConst.AUDIT_STATUS_FORMAT, agency.Code, AgencyConst.STATUS_NAMES[status]),
                new { agency.Id, Status = oldStatus }, new { agency.Id, agency.Status });
            _khoDbContext.SaveChanges();
        }

        // Tài khoản chưa xoá của cơ quan nộp
        public List<ViewAgencyAccountDto> FindAccounts(int agencyId)
        {
            _logger.LogInformation($"{nameof(FindAccounts)} agencyId={agencyId}");
            FindAgency(agencyId);
            var now = DateTimeOffset.UtcNow;
            return (from au in _khoDbContext.AgencyUsers
                    join u in _khoDbContext.Users on au.UserId equals u.Id
                    where au.AgencyId == agencyId && !u.Deleted
                    orderby u.UserName
                    select new ViewAgencyAccountDto
                    {
                        UserId = u.Id,
                        UserName = u.UserName ?? "",
                        FullName = u.FullName,
                        Email = u.Email ?? "",
                        PhoneNumber = u.PhoneNumber,
                        IsLocked = u.LockoutEnd != null && u.LockoutEnd > now,
                    }).ToList();
        }

        // Cấp tài khoản vai trò Cơ quan nộp rồi gắn vào cơ quan. Tạo tài khoản đã có transaction riêng trong UserService nên không bọc thêm;
        // gắn lỗi thì xoá tài khoản vừa tạo. Mail lỗi (tài khoản đã tạo) vẫn gắn vào cơ quan rồi báo lại lỗi mail
        public async Task CreateAccount(int agencyId, CreateAgencyAccountDto dto)
        {
            _logger.LogInformation($"{nameof(CreateAccount)} agencyId={agencyId} userName={dto.UserName}");
            var agency = FindAgency(agencyId);
            if (agency.Status != AgencyConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyInactive);
            }
            var roleId = _khoDbContext.Roles.Where(r => r.Name == RoleConstants.ROLE_AGENCY).Select(r => r.Id).FirstOrDefault();
            if (roleId == 0)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            }
            var createUserDto = new CreateUserDto
            {
                UserName = dto.UserName,
                FullName = dto.FullName,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                IsRandomPassword = dto.IsRandomPassword,
                Password = dto.Password,
                PasswordConfirm = dto.PasswordConfirm,
                RoleId = [roleId],
            };
            UserFriendlyException? mailException = null;
            string userId;
            try
            {
                userId = await _userService.Create(createUserDto);
            }
            catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.AuthErrorSendAccountMailFailed)
            {
                mailException = ex;
                userId = _khoDbContext.Users.Where(u => u.UserName == dto.UserName && !u.Deleted).Select(u => u.Id).First();
            }

            var agencyUser = new AgencyUser { AgencyId = agencyId, UserId = userId };
            try
            {
                _khoDbContext.AgencyUsers.Add(agencyUser);
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(CreateAccount)} gắn tài khoản vào cơ quan lỗi, xoá tài khoản vừa tạo userId={userId}");
                // Bỏ theo dõi dòng gắn hỏng để lần lưu trong lúc xoá tài khoản không thử ghi lại nó
                _khoDbContext.Entry(agencyUser).State = EntityState.Detached;
                await _userService.Delete(userId);
                throw;
            }
            if (mailException != null)
            {
                throw mailException;
            }
        }

        public List<GetListAgencyFondsDto> FindFonds(int agencyId)
        {
            _logger.LogInformation($"{nameof(FindFonds)} agencyId={agencyId}");
            FindAgency(agencyId);
            var items = _khoDbContext.Fonds.Where(f => f.AgencyId == agencyId).OrderBy(f => f.Code)
                .Select(f => new GetListAgencyFondsDto
                {
                    Id = f.Id,
                    Code = f.Code,
                    Name = f.Name,
                    Type = f.Type,
                    Status = f.Status,
                    DossierCount = _khoDbContext.ArchiveDossiers.Count(d => d.FondsId == f.Id && d.Status == ArchiveConst.STATUS_ACTIVE),
                }).ToList();
            foreach (var item in items)
            {
                item.TypeName = FondsConst.TYPE_NAMES.GetValueOrDefault(item.Type, String.Empty);
                item.StatusName = FondsConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
            }
            return items;
        }

        // Cơ quan đã có lần nộp (lần được cấp số; lần mà mọi gói lỗi không tính)
        private bool HasAccession(int agencyId)
        {
            return _khoDbContext.Accessions.Any(a => a.AgencyId == agencyId && a.AccessionNo != null);
        }

        private Agency FindAgency(int id)
        {
            return _khoDbContext.Agencies.FirstOrDefault(a => a.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyNotFound);
        }

        private int CountAccounts(int agencyId)
        {
            return (from au in _khoDbContext.AgencyUsers
                    join u in _khoDbContext.Users on au.UserId equals u.Id
                    where au.AgencyId == agencyId && !u.Deleted
                    select au.Id).Count();
        }

        private static void Normalize(CreateAgencyDto dto)
        {
            dto.Code = (dto.Code ?? "").Trim();
            dto.Name = (dto.Name ?? "").Trim();
            dto.ShortName = (dto.ShortName ?? "").Trim();
            dto.ParentName = StringUtils.TrimToNull(dto.ParentName);
            dto.Address = StringUtils.TrimToNull(dto.Address);
            dto.ContactName = StringUtils.TrimToNull(dto.ContactName);
            dto.Phone = StringUtils.TrimToNull(dto.Phone);
            dto.Email = StringUtils.TrimToNull(dto.Email);
            dto.Note = StringUtils.TrimToNull(dto.Note);
        }

        private static void ValidateAgency(CreateAgencyDto dto)
        {
            if (!Regex.IsMatch(dto.Code, AgencyConst.CODE_PATTERN))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyCodeInvalid);
            }
            if (dto.Name.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, AgencyConst.NAME_REQUIRED_MESSAGE);
            }
            if (dto.ShortName.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorAgencyShortNameRequired);
            }
            EnsureMaxLength(dto.Code, AgencyConst.CODE_MAX_LENGTH, AgencyConst.LABEL_CODE);
            EnsureMaxLength(dto.Name, AgencyConst.NAME_MAX_LENGTH, AgencyConst.LABEL_NAME);
            EnsureMaxLength(dto.ShortName, AgencyConst.SHORT_NAME_MAX_LENGTH, AgencyConst.LABEL_SHORT_NAME);
            EnsureMaxLength(dto.ParentName, AgencyConst.PARENT_NAME_MAX_LENGTH, AgencyConst.LABEL_PARENT_NAME);
            EnsureMaxLength(dto.Address, AgencyConst.ADDRESS_MAX_LENGTH, AgencyConst.LABEL_ADDRESS);
            EnsureMaxLength(dto.ContactName, AgencyConst.CONTACT_NAME_MAX_LENGTH, AgencyConst.LABEL_CONTACT_NAME);
            EnsureMaxLength(dto.Phone, AgencyConst.PHONE_MAX_LENGTH, AgencyConst.LABEL_PHONE);
            EnsureMaxLength(dto.Email, AgencyConst.EMAIL_MAX_LENGTH, AgencyConst.LABEL_EMAIL);
            EnsureMaxLength(dto.Note, AgencyConst.NOTE_MAX_LENGTH, AgencyConst.LABEL_NOTE);
        }

        private static void EnsureMaxLength(string? value, int maxLength, string label)
        {
            if (value != null && value.Length > maxLength)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(AgencyConst.TOO_LONG_FORMAT, label, maxLength));
            }
        }

        private static void Apply(Agency agency, CreateAgencyDto dto)
        {
            agency.Code = dto.Code;
            agency.Name = dto.Name;
            agency.ShortName = dto.ShortName;
            agency.ParentName = dto.ParentName;
            agency.Address = dto.Address;
            agency.ContactName = dto.ContactName;
            agency.Phone = dto.Phone;
            agency.Email = dto.Email;
            agency.Note = dto.Note;
        }

        private static object ToAuditData(Agency agency)
        {
            return new
            {
                agency.Id,
                agency.Code,
                agency.Name,
                agency.ShortName,
                agency.ParentName,
                agency.Address,
                agency.ContactName,
                agency.Phone,
                agency.Email,
                agency.Note,
                agency.Status,
            };
        }

        // Xoá người dùng không gỡ dòng AgencyUser, AppUser lại không có query filter: phải bỏ tài khoản đã xoá ở đây
        public List<string> FindActiveUserIds(int agencyId)
        {
            return (from au in _khoDbContext.AgencyUsers
                    join u in _khoDbContext.Users on au.UserId equals u.Id
                    where au.AgencyId == agencyId && !u.Deleted
                    select au.UserId).ToList();
        }
    }
}
