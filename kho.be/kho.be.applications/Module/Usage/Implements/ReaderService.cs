using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Auth.Dtos.User;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Usage.Dtos.Reader;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Submission.Entities;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Usage.Implements
{
    // Độc giả tự đăng ký sử dụng tài liệu (TT05 Đ35.2), viên chức phục vụ độc giả duyệt thì cấp tài khoản Độc giả
    public class ReaderService : BaseService, IReaderService
    {
        private static readonly Regex IdentityNoPattern = new(ReaderConst.IDENTITY_NO_PATTERN, RegexOptions.Compiled);
        private static readonly EmailAddressAttribute EmailValidator = new();
        // Kiểm chữ ký đầu tệp vì đuôi tệp do người gửi đặt
        private static readonly IReadOnlyDictionary<string, byte[]> AttachmentSignatures = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = Encoding.ASCII.GetBytes("%PDF-"),
            [".jpg"] = [0xFF, 0xD8, 0xFF],
            [".jpeg"] = [0xFF, 0xD8, 0xFF],
            [".png"] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
        };

        private readonly IUserService _userService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IWorkingDayService _workingDayService;
        private readonly INotificationService _notificationService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IMailExternal _mailExternal;
        private readonly ILookupNormalizer _lookupNormalizer;

        public ReaderService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ReaderService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IUserService userService, IBusinessRuleService businessRuleService, IWorkingDayService workingDayService, INotificationService notificationService,
            IFileStorageExternal fileStorageExternal, IMailExternal mailExternal, ILookupNormalizer lookupNormalizer)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _userService = userService;
            _businessRuleService = businessRuleService;
            _workingDayService = workingDayService;
            _notificationService = notificationService;
            _fileStorageExternal = fileStorageExternal;
            _mailExternal = mailExternal;
            _lookupNormalizer = lookupNormalizer;
        }

        // Người chưa đăng nhập gửi đăng ký; hạn duyệt = ngày gửi + READER_ACCOUNT_ISSUE ngày làm việc, báo người có quyền duyệt
        public async Task<int> Register(RegisterReaderDto dto)
        {
            _logger.LogInformation($"{nameof(Register)} email={dto.Email}, fileName={dto.Attachment?.FileName}, size={dto.Attachment?.Length}");
            var reader = new Reader();
            ApplyInfo(reader, dto, GetVietnamTime().Date);
            EnsureIdentityAvailable(reader.IdentityNo, null);
            EnsureUserNameAvailable(reader.IdentityNo);
            EnsureEmailAvailable(reader.Email, null, null);
            string? objectKey = null;
            if (dto.Attachment != null)
            {
                var fileName = Path.GetFileName(dto.Attachment.FileName);
                var extension = Path.GetExtension(fileName);
                if (dto.Attachment.Length == 0 || dto.Attachment.Length > ReaderConst.ATTACHMENT_MAX_BYTES
                    || !ReaderConst.ATTACHMENT_MIME_TYPES.TryGetValue(extension, out var contentType)
                    || !await HasSignatureAsync(dto.Attachment.OpenReadStream(), AttachmentSignatures[extension]))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorReaderAttachmentInvalid);
                }
                CheckTextLengths((fileName, ReaderConst.FILE_NAME_MAX_LENGTH, ReaderConst.LABEL_ATTACHMENT));
                objectKey = String.Format(ReaderConst.ATTACHMENT_OBJECT_KEY_FORMAT, Guid.NewGuid().ToString("N"), extension.ToLowerInvariant());
                await using (var content = dto.Attachment.OpenReadStream())
                {
                    await _fileStorageExternal.UploadPrivateAsync(content, objectKey, contentType);
                }
                reader.AttachmentObjectKey = objectKey;
                reader.AttachmentFileName = fileName;
            }

            var now = GetVietnamTime();
            reader.OrganizationScope = ReaderConst.ORGANIZATION_EXTERNAL;
            reader.Status = ReaderConst.STATUS_PENDING;
            reader.Deadline = _workingDayService.AddWorkingDays(now.Date,
                (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_READER_ACCOUNT_ISSUE) ?? 0));
            reader.CreatedDate = now;
            try
            {
                // Lý do transaction: dòng lịch sử cần Id của đơn vừa thêm nên ghi hai lần
                using (var transaction = _khoDbContext.Database.BeginTransaction())
                {
                    _khoDbContext.Readers.Add(reader);
                    AddAuditLog(ReaderConst.ACTION_REGISTER, AuditLogConstants.ACTION_TYPE_CREATE,
                        String.Format(ReaderConst.AUDIT_REGISTER_FORMAT, reader.FullName, reader.IdentityNo), null,
                        new { reader.FullName, reader.IdentityNo, reader.Email, reader.Nationality, reader.Deadline });
                    _khoDbContext.SaveChanges();
                    AddHistory(reader.Id, null, reader.Status, null);
                    _khoDbContext.SaveChanges();
                    transaction.Commit();
                }
            }
            catch (Exception ex)
            {
                if (objectKey != null)
                {
                    await DeleteObjectQuietlyAsync(objectKey);
                }
                // Hai đơn cùng số định danh gửi cùng lúc đều qua bước kiểm, chỉ chỉ mục lọc chặn được đơn sau
                if (ex is DbUpdateException { InnerException: SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation } })
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorReaderIdentityRegistered);
                }
                throw;
            }

            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_READER_REGISTERED,
                RefType = ReaderConst.REF_TYPE_READER,
                RefId = reader.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = FindApproverUserIds(),
                IncludeAdmins = true,
                SubjectName = reader.FullName,
                ErrorMessage = reader.Deadline.ToString(ReaderConst.DATE_FORMAT, CultureInfo.InvariantCulture),
            });
            return reader.Id;
        }

        // Danh sách đăng ký, mới gửi trước; quá hạn = còn Chờ duyệt mà đã qua ngày hạn
        public PagingResult<GetListReaderDto> FindPaging(FindPagingReaderDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = _khoDbContext.Readers
                .Where(r => (dto.Status == null || r.Status == dto.Status)
                    && (String.IsNullOrEmpty(dto.Keyword) || r.FullName.Contains(dto.Keyword) || r.IdentityNo.Contains(dto.Keyword) || r.Email.Contains(dto.Keyword)))
                .OrderByDescending(r => r.CreatedDate).ThenByDescending(r => r.Id)
                .Select(r => new GetListReaderDto
                {
                    Id = r.Id,
                    FullName = r.FullName,
                    IdentityNo = r.IdentityNo,
                    Email = r.Email,
                    NationalityName = r.NationalityName,
                    Nationality = r.Nationality,
                    OrganizationScope = r.OrganizationScope,
                    Status = r.Status,
                    CreatedDate = r.CreatedDate,
                    Deadline = r.Deadline,
                });
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            var today = GetVietnamTime().Date;
            foreach (var item in items)
            {
                FillNames(item, today);
            }
            return new PagingResult<GetListReaderDto> { Items = items, TotalItems = total };
        }

        // Chi tiết đăng ký kèm tài khoản đã cấp, người duyệt và lịch sử trạng thái
        public FindReaderByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var item = (from r in _khoDbContext.Readers
                        join u in _khoDbContext.Users on r.UserId equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        join ru in _khoDbContext.Users on r.ReviewedBy equals ru.Id into reviewers
                        from ru in reviewers.DefaultIfEmpty()
                        where r.Id == id
                        select new FindReaderByIdDto
                        {
                            Id = r.Id,
                            FullName = r.FullName,
                            IdentityNo = r.IdentityNo,
                            Email = r.Email,
                            NationalityName = r.NationalityName,
                            Nationality = r.Nationality,
                            OrganizationScope = r.OrganizationScope,
                            Status = r.Status,
                            CreatedDate = r.CreatedDate,
                            Deadline = r.Deadline,
                            UserId = r.UserId,
                            UserName = u != null ? u.UserName : null,
                            BirthDate = r.BirthDate,
                            IsVietnamese = r.IsVietnamese,
                            PhoneNumber = r.PhoneNumber,
                            Address = r.Address,
                            Organization = r.Organization,
                            PriorityNote = r.PriorityNote,
                            ResearchTopic = r.ResearchTopic,
                            Note = r.Note,
                            AttachmentFileName = r.AttachmentFileName,
                            ReviewedByName = ru != null ? ru.FullName : null,
                            ReviewedDate = r.ReviewedDate,
                            RejectReason = r.RejectReason,
                        }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorReaderNotFound);
            FillNames(item, GetVietnamTime().Date);
            item.Histories = (from h in _khoDbContext.SubmissionStatusHistories
                              join u in _khoDbContext.Users on h.CreatedBy equals u.Id into users
                              from u in users.DefaultIfEmpty()
                              where h.RefType == ReaderConst.REF_TYPE_READER && h.RefId == id
                              orderby h.CreatedDate, h.Id
                              select new ReaderHistoryDto
                              {
                                  FromStatus = h.FromStatus,
                                  ToStatus = h.ToStatus,
                                  Note = h.Note,
                                  CreatedByName = u != null ? u.FullName : null,
                                  CreatedDate = h.CreatedDate,
                              }).ToList();
            foreach (var history in item.Histories)
            {
                history.FromStatusName = history.FromStatus == null ? null : ReaderConst.STATUS_NAMES.GetValueOrDefault(history.FromStatus.Value);
                history.ToStatusName = ReaderConst.STATUS_NAMES.GetValueOrDefault(history.ToStatus, String.Empty);
            }
            return item;
        }

        // Duyệt: chốt trục Nội bộ / Bên ngoài, cấp tài khoản Độc giả (tên đăng nhập = số định danh, mật khẩu ngẫu nhiên gửi mail).
        // Tạo tài khoản có transaction riêng trong UserService; gắn lỗi thì xoá tài khoản vừa tạo. Mail lỗi vẫn duyệt rồi báo lại lỗi mail
        public async Task Approve(int id, ApproveReaderDto dto)
        {
            _logger.LogInformation($"{nameof(Approve)} id={id}, dto={JsonSerializer.Serialize(dto)}");
            var reader = GetPendingReader(id);
            CheckOrganizationScope(dto.OrganizationScope);
            EnsureUserNameAvailable(reader.IdentityNo);
            EnsureEmailAvailable(reader.Email, reader.Id, null);
            var roleId = _khoDbContext.Roles.Where(r => r.Name == RoleConstants.ROLE_READER).Select(r => r.Id).FirstOrDefault();
            if (roleId == 0)
            {
                throw new UserFriendlyException(ErrorCodes.AuthErrorRoleNotFound);
            }
            UserFriendlyException? mailException = null;
            string userId;
            try
            {
                userId = await _userService.Create(new CreateUserDto
                {
                    UserName = reader.IdentityNo,
                    FullName = reader.FullName,
                    Email = reader.Email,
                    PhoneNumber = reader.PhoneNumber,
                    IsRandomPassword = true,
                    RoleId = [roleId],
                });
            }
            catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.AuthErrorSendAccountMailFailed)
            {
                mailException = ex;
                userId = _khoDbContext.Users.Where(u => u.UserName == reader.IdentityNo && !u.Deleted).Select(u => u.Id).First();
            }

            try
            {
                var fromStatus = reader.Status;
                reader.UserId = userId;
                reader.OrganizationScope = dto.OrganizationScope;
                var historyNote = String.Format(ReaderConst.HISTORY_APPROVE_FORMAT, reader.IdentityNo, ReaderConst.ORGANIZATION_NAMES[dto.OrganizationScope]);
                ChangeReviewStatus(reader, ReaderConst.STATUS_APPROVED, historyNote, String.Format(ReaderConst.AUDIT_APPROVE_FORMAT, reader.FullName, reader.IdentityNo),
                    new { reader.UserId, reader.OrganizationScope });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Approve)} gắn tài khoản vào độc giả lỗi, xoá tài khoản vừa tạo userId={userId}");
                // Bỏ mọi thay đổi chưa lưu (đơn, lịch sử, nhật ký) để lần lưu trong lúc xoá tài khoản không thử ghi lại chúng
                _khoDbContext.ChangeTracker.Clear();
                await _userService.Delete(userId);
                throw;
            }
            if (mailException != null)
            {
                throw mailException;
            }
        }

        // Từ chối bắt buộc lý do, lưu trước rồi gửi mail lý do; mail lỗi thì đơn vẫn Từ chối và báo mã lỗi mail riêng
        public async Task Reject(int id, RejectReaderDto dto)
        {
            _logger.LogInformation($"{nameof(Reject)} id={id}");
            var reader = GetPendingReader(id);
            var reason = Normalize(dto.Reason) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorReaderRejectReasonRequired);
            CheckTextLengths((reason, ReaderConst.REJECT_REASON_MAX_LENGTH, ReaderConst.LABEL_REJECT_REASON));
            reader.RejectReason = reason;
            ChangeReviewStatus(reader, ReaderConst.STATUS_REJECTED, String.Format(ReaderConst.HISTORY_REJECT_FORMAT, reason),
                String.Format(ReaderConst.AUDIT_REJECT_FORMAT, reader.FullName, reader.IdentityNo), new { reader.RejectReason });
            try
            {
                await _mailExternal.SendAsync(reader.Email, ReaderConst.REJECT_MAIL_SUBJECT,
                    String.Format(ReaderConst.REJECT_MAIL_BODY_FORMAT, WebUtility.HtmlEncode(reader.FullName), WebUtility.HtmlEncode(reason)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Reject)} gửi mail từ chối lỗi, id={id}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderRejectMailFailed);
            }
        }

        // Sửa thông tin khai và trục Nội bộ / Bên ngoài; đã có tài khoản thì đồng bộ họ tên, email, điện thoại sang tài khoản trong cùng lần lưu
        public void Update(int id, UpdateReaderDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} id={id}, email={dto.Email}, organizationScope={dto.OrganizationScope}");
            var reader = _khoDbContext.Readers.FirstOrDefault(r => r.Id == id) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorReaderNotFound);
            if (!ReaderConst.EDITABLE_STATUSES.Contains(reader.Status))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderNotEditable);
            }
            CheckOrganizationScope(dto.OrganizationScope);
            var oldData = new
            {
                reader.FullName, reader.BirthDate, reader.NationalityName, reader.IdentityNo, reader.Email, reader.PhoneNumber,
                reader.Address, reader.Organization, reader.PriorityNote, reader.ResearchTopic, reader.Note, reader.Nationality, reader.OrganizationScope,
            };
            ApplyInfo(reader, dto, GetVietnamTime().Date);
            if (!String.Equals(reader.IdentityNo, oldData.IdentityNo, StringComparison.Ordinal))
            {
                if (reader.UserId != null)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorReaderIdentityLocked);
                }
                EnsureIdentityAvailable(reader.IdentityNo, reader.Id);
                EnsureUserNameAvailable(reader.IdentityNo);
            }
            if (!String.Equals(reader.Email, oldData.Email, StringComparison.OrdinalIgnoreCase))
            {
                EnsureEmailAvailable(reader.Email, reader.Id, reader.UserId);
            }
            reader.OrganizationScope = dto.OrganizationScope;
            reader.ModifiedBy = getCurrentUserId();
            reader.ModifiedDate = GetVietnamTime();
            if (reader.UserId != null)
            {
                var user = _khoDbContext.Users.First(u => u.Id == reader.UserId);
                user.FullName = reader.FullName;
                user.Email = reader.Email;
                user.NormalizedEmail = _lookupNormalizer.NormalizeEmail(reader.Email);
                user.PhoneNumber = reader.PhoneNumber;
            }
            AddAuditLog(ReaderConst.ACTION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(ReaderConst.AUDIT_UPDATE_FORMAT, reader.FullName, reader.IdentityNo),
                oldData, new
                {
                    reader.FullName, reader.BirthDate, reader.NationalityName, reader.IdentityNo, reader.Email, reader.PhoneNumber,
                    reader.Address, reader.Organization, reader.PriorityNote, reader.ResearchTopic, reader.Note, reader.Nationality, reader.OrganizationScope,
                });
            try
            {
                _khoDbContext.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderIdentityRegistered);
            }
        }

        // Link tải tệp kèm theo, sống ngắn
        public string FindAttachmentUrl(int id)
        {
            _logger.LogInformation($"{nameof(FindAttachmentUrl)} id={id}");
            var reader = _khoDbContext.Readers.FirstOrDefault(r => r.Id == id) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorReaderNotFound);
            if (reader.AttachmentObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderAttachmentNotFound);
            }
            return _fileStorageExternal.GetTemporaryUrl(reader.AttachmentObjectKey, reader.AttachmentFileName ?? Path.GetFileName(reader.AttachmentObjectKey),
                TimeSpan.FromMinutes(ReaderConst.ATTACHMENT_URL_MINUTES));
        }

        private Reader GetPendingReader(int id)
        {
            var reader = _khoDbContext.Readers.FirstOrDefault(r => r.Id == id) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorReaderNotFound);
            if (reader.Status != ReaderConst.STATUS_PENDING)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderNotPending);
            }
            return reader;
        }

        // Kiểm và gán các ô khai; thiếu ô bắt buộc báo 3106, sai dạng / quá dài báo 3107, kèm danh sách ô lỗi
        private static void ApplyInfo(Reader reader, SaveReaderInfoDto dto, DateTime today)
        {
            var fullName = Normalize(dto.FullName);
            var nationalityName = dto.IsVietnamese ? ReaderConst.VIETNAM_NAME : Normalize(dto.NationalityName);
            var identityNo = Normalize(dto.IdentityNo)?.ToUpperInvariant();
            var email = Normalize(dto.Email);
            var missing = new (string? Value, string Label)[]
            {
                (fullName, ReaderConst.LABEL_FULL_NAME),
                (nationalityName, ReaderConst.LABEL_NATIONALITY_NAME),
                (identityNo, ReaderConst.LABEL_IDENTITY_NO),
                (email, ReaderConst.LABEL_EMAIL),
            }.Where(f => f.Value == null).Select(f => String.Format(ReaderConst.REQUIRED_FORMAT, f.Label)).ToList();
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderRequired, String.Join(ReaderConst.ERROR_SEPARATOR, missing));
            }

            var phoneNumber = Normalize(dto.PhoneNumber);
            var address = Normalize(dto.Address);
            var organization = Normalize(dto.Organization);
            var priorityNote = Normalize(dto.PriorityNote);
            var researchTopic = Normalize(dto.ResearchTopic);
            var note = Normalize(dto.Note);
            CheckTextLengths(
                (fullName, ReaderConst.FULL_NAME_MAX_LENGTH, ReaderConst.LABEL_FULL_NAME),
                (nationalityName, ReaderConst.NATIONALITY_NAME_MAX_LENGTH, ReaderConst.LABEL_NATIONALITY_NAME),
                (identityNo, ReaderConst.IDENTITY_NO_MAX_LENGTH, ReaderConst.LABEL_IDENTITY_NO),
                (email, ReaderConst.EMAIL_MAX_LENGTH, ReaderConst.LABEL_EMAIL),
                (phoneNumber, ReaderConst.PHONE_MAX_LENGTH, ReaderConst.LABEL_PHONE),
                (address, ReaderConst.ADDRESS_MAX_LENGTH, ReaderConst.LABEL_ADDRESS),
                (organization, ReaderConst.ORGANIZATION_MAX_LENGTH, ReaderConst.LABEL_ORGANIZATION),
                (priorityNote, ReaderConst.PRIORITY_NOTE_MAX_LENGTH, ReaderConst.LABEL_PRIORITY_NOTE),
                (researchTopic, ReaderConst.RESEARCH_TOPIC_MAX_LENGTH, ReaderConst.LABEL_RESEARCH_TOPIC),
                (note, ReaderConst.NOTE_MAX_LENGTH, ReaderConst.LABEL_NOTE));
            if (!IdentityNoPattern.IsMatch(identityNo!))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderValueInvalid, ReaderConst.IDENTITY_NO_INVALID);
            }
            if (!EmailValidator.IsValid(email))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderValueInvalid, ReaderConst.EMAIL_INVALID);
            }
            if (dto.BirthDate != null && dto.BirthDate.Value.Date > today)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderValueInvalid, ReaderConst.BIRTH_DATE_INVALID);
            }

            reader.FullName = fullName!;
            reader.BirthDate = dto.BirthDate?.Date;
            reader.IsVietnamese = dto.IsVietnamese;
            reader.NationalityName = nationalityName!;
            reader.Nationality = dto.IsVietnamese ? ReaderConst.NATIONALITY_DOMESTIC : ReaderConst.NATIONALITY_FOREIGN;
            reader.IdentityNo = identityNo!;
            reader.Email = email!;
            reader.PhoneNumber = phoneNumber;
            reader.Address = address;
            reader.Organization = organization;
            reader.PriorityNote = priorityNote;
            reader.ResearchTopic = researchTopic;
            reader.Note = note;
        }

        private static void CheckOrganizationScope(int organizationScope)
        {
            if (!ReaderConst.ORGANIZATION_NAMES.ContainsKey(organizationScope))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderValueInvalid, ReaderConst.ORGANIZATION_SCOPE_INVALID);
            }
        }

        private void EnsureIdentityAvailable(string identityNo, int? exceptReaderId)
        {
            if (_khoDbContext.Readers.Any(r => r.IdentityNo == identityNo && ReaderConst.ACTIVE_STATUSES.Contains(r.Status) && r.Id != exceptReaderId))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderIdentityRegistered);
            }
        }

        // Số định danh sẽ là tên đăng nhập; tài khoản đã xoá mềm vẫn giữ tên
        private void EnsureUserNameAvailable(string identityNo)
        {
            var normalizedUserName = _lookupNormalizer.NormalizeName(identityNo);
            if (_khoDbContext.Users.Any(u => u.NormalizedUserName == normalizedUserName))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderUserNameUsed);
            }
        }

        // Email không trùng tài khoản khác (kể cả đã xoá mềm, như UserService) và không trùng đơn khác còn hiệu lực
        private void EnsureEmailAvailable(string email, int? exceptReaderId, string? exceptUserId)
        {
            var normalizedEmail = _lookupNormalizer.NormalizeEmail(email);
            if (_khoDbContext.Users.Any(u => u.NormalizedEmail == normalizedEmail && u.Id != exceptUserId)
                || _khoDbContext.Readers.Any(r => r.Email == email && ReaderConst.ACTIVE_STATUSES.Contains(r.Status) && r.Id != exceptReaderId))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderEmailUsed);
            }
        }

        private void ChangeReviewStatus(Reader reader, int toStatus, string historyNote, string auditContent, object newData)
        {
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var fromStatus = reader.Status;
            reader.Status = toStatus;
            reader.ReviewedBy = currentUserId;
            reader.ReviewedDate = now;
            reader.ModifiedBy = currentUserId;
            reader.ModifiedDate = now;
            AddHistory(reader.Id, fromStatus, toStatus, historyNote);
            AddAuditLog(ReaderConst.ACTION_REVIEW, AuditLogConstants.ACTION_TYPE_UPDATE, auditContent,
                new { Status = fromStatus }, new { Status = toStatus, Data = newData });
            _khoDbContext.SaveChanges();
        }

        private void AddHistory(int readerId, int? fromStatus, int toStatus, string? note)
        {
            _khoDbContext.SubmissionStatusHistories.Add(new SubmissionStatusHistory
            {
                RefType = ReaderConst.REF_TYPE_READER,
                RefId = readerId,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                Note = note,
                CreatedBy = _requestContext.UserId,
                CreatedDate = GetVietnamTime(),
            });
        }

        private static void FillNames(GetListReaderDto item, DateTime today)
        {
            item.NationalityScopeName = ReaderConst.NATIONALITY_NAMES.GetValueOrDefault(item.Nationality, String.Empty);
            item.OrganizationScopeName = ReaderConst.ORGANIZATION_NAMES.GetValueOrDefault(item.OrganizationScope, String.Empty);
            item.StatusName = ReaderConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
            item.IsOverdue = item.Status == ReaderConst.STATUS_PENDING && item.Deadline.Date < today;
        }

        private static void CheckTextLengths(params (string? Value, int Max, string Label)[] fields)
        {
            var errors = fields.Where(f => f.Value != null && f.Value.Length > f.Max)
                .Select(f => String.Format(ReaderConst.TEXT_TOO_LONG_FORMAT, f.Label, f.Max))
                .ToList();
            if (errors.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorReaderValueInvalid, String.Join(ReaderConst.ERROR_SEPARATOR, errors));
            }
        }

        private static string? Normalize(string? value)
        {
            var trimmed = value?.Trim();
            return String.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static async Task<bool> HasSignatureAsync(Stream stream, byte[] signature)
        {
            await using (stream)
            {
                var buffer = new byte[signature.Length];
                var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false);
                return read == buffer.Length && buffer.SequenceEqual(signature);
            }
        }

        private async Task DeleteObjectQuietlyAsync(string objectKey)
        {
            try
            {
                await _fileStorageExternal.DeleteAsync(objectKey);
            }
            catch (Exception ex)
            {
                // Tệp mồ côi trên kho tệp không làm hỏng thao tác chính
                _logger.LogWarning(ex, $"{nameof(DeleteObjectQuietlyAsync)} objectKey={objectKey}");
            }
        }

        // Người duyệt được độc giả (kể cả được cấp qua key cha), không gồm SuperAdmin (gửi bằng IncludeAdmins)
        private List<string> FindApproverUserIds()
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in _khoDbContext.Roles
                          join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(PermissionConstants.FUNCTION_READER_APPROVE))
                .Select(g => g.Key)
                .ToList();
            return _khoDbContext.UserRoles.Where(ur => roleIds.Contains(ur.RoleId)).Select(ur => ur.UserId).Distinct().ToList();
        }
    }
}
