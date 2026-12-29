using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Due;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Submission;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Implements
{
    // Nguồn nộp đến hạn (TT05 Đ20.2, NĐ 113 Đ17.7): hạn nộp vào lưu trữ lịch sử của từng cơ quan nộp đang hoạt động
    public class SubmissionDueService : BaseService, ISubmissionDueService
    {
        private readonly IBusinessRuleService _businessRuleService;
        private readonly INotificationService _notificationService;
        private readonly IMailExternal _mailExternal;
        private readonly IExcelExternal _excelExternal;

        public SubmissionDueService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionDueService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IBusinessRuleService businessRuleService, INotificationService notificationService, IMailExternal mailExternal,
            IExcelExternal excelExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _notificationService = notificationService;
            _mailExternal = mailExternal;
            _excelExternal = excelExternal;
            _businessRuleService = businessRuleService;
        }

        public PagingResult<ViewSubmissionDueDto> FindDuePaging(FindPagingSubmissionDueDto dto)
        {
            _logger.LogInformation($"{nameof(FindDuePaging)} dto={JsonSerializer.Serialize(dto)}");
            var keyword = dto.Keyword?.Trim();
            var rows = FindDueAgencies(GetVietnamTime().Date)
                .Where(r => dto.Status == null || r.Status == dto.Status)
                .Where(r => String.IsNullOrEmpty(keyword) || r.AgencyName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || r.AgencyCode.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return new PagingResult<ViewSubmissionDueDto> { Items = rows.AsQueryable().Paging(dto).ToList(), TotalItems = rows.Count };
        }

        // Xuất Excel mọi dòng khớp bộ lọc đang xem
        public ExportFileDto ExportDue(FindPagingSubmissionDueDto dto)
        {
            _logger.LogInformation($"{nameof(ExportDue)} dto={JsonSerializer.Serialize(dto)}");
            dto.PageSize = -1;
            var rows = FindDuePaging(dto).Items.Select(r => (IReadOnlyList<string>)
            [
                r.AgencyCode, r.AgencyName, r.DueYear.ToString(CultureInfo.InvariantCulture),
                r.Deadline.ToString(SubmissionDueConst.DATE_FORMAT, CultureInfo.InvariantCulture), r.StatusName,
                r.Status == SubmissionDueConst.STATUS_REGISTERED ? r.LastRegistrationCode ?? String.Empty : String.Empty,
                r.LastDueRemindedDate?.ToString(SubmissionDueConst.DATE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty,
            ]).ToList();
            return _excelExternal.CreateTable(String.Format(SubmissionDueConst.EXPORT_FILE_NAME_FORMAT,
                GetVietnamTime().ToString(SubmissionDueConst.EXPORT_FILE_DATE_FORMAT, CultureInfo.InvariantCulture)),
                SubmissionDueConst.EXPORT_SHEET_NAME, SubmissionDueConst.EXPORT_HEADERS, rows);
        }

        // Năm cần nộp = năm sau năm tài liệu lớn nhất trong các đăng ký đã gửi, không bị từ chối; chưa có đăng ký thì năm nay − số năm quy tắc.
        // Hạn = 31/12 của (năm cần nộp + số năm quy tắc); quá hạn, còn trong số tháng cảnh báo là Đến hạn; còn lại là Đã có đăng ký khi
        // đăng ký gần nhất chưa Hoàn thành, đã Hoàn thành là Chưa đến hạn
        public List<ViewSubmissionDueDto> FindDueAgencies(DateTime today)
        {
            var years = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_HISTORICAL_DEADLINE_YEARS) ?? 0);
            var months = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_DEADLINE_WARNING) ?? 0);
            var agencies = _khoDbContext.Agencies.Where(a => a.Status == AgencyConst.STATUS_ACTIVE)
                .Select(a => new { a.Id, a.Code, a.Name, a.Email, a.LastDueRemindedDate }).ToList();
            var latest = _khoDbContext.SubmissionRegistrations
                .Where(r => r.FirstSubmittedDate != null && r.Status != SubmissionConst.REGISTRATION_STATUS_REJECTED)
                .Select(r => new { r.AgencyId, r.CurrentArchiveYear, r.Code, r.Id, r.Status })
                .ToList()
                .GroupBy(r => r.AgencyId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.CurrentArchiveYear).ThenByDescending(r => r.Id).First());
            return agencies.Select(a =>
            {
                var last = latest.GetValueOrDefault(a.Id);
                var dueYear = last != null ? last.CurrentArchiveYear + 1 : today.Year - years;
                var deadline = new DateTime(dueYear + years, SubmissionConst.DEADLINE_MONTH, SubmissionConst.DEADLINE_DAY);
                var status = today > deadline ? SubmissionDueConst.STATUS_OVERDUE
                    : today.AddMonths(months) > deadline ? SubmissionDueConst.STATUS_DUE_SOON
                    : last != null && last.Status != SubmissionConst.REGISTRATION_STATUS_COMPLETED ? SubmissionDueConst.STATUS_REGISTERED
                    : SubmissionDueConst.STATUS_NOT_DUE;
                return new ViewSubmissionDueDto
                {
                    AgencyId = a.Id,
                    AgencyCode = a.Code,
                    AgencyName = a.Name,
                    Email = a.Email,
                    LastArchiveYear = last?.CurrentArchiveYear,
                    LastRegistrationCode = last?.Code,
                    DueYear = dueYear,
                    Deadline = deadline,
                    Status = status,
                    StatusName = String.Format(SubmissionDueConst.STATUS_NAMES[status], months),
                    LastDueRemindedDate = a.LastDueRemindedDate,
                };
            })
            .OrderBy(r => r.Status).ThenBy(r => r.Deadline).ThenBy(r => r.AgencyName)
            .ToList();
        }

        // Nhắc cơ quan Quá hạn / Đến hạn (chưa có đăng ký cho năm cần nộp) một lần trong cửa sổ cảnh báo của hạn hiện tại: chuông + mail cho mọi
        // tài khoản còn hoạt động của cơ quan và Agency.Email; viên chức có quyền xem nguồn đến hạn nhận một tin gộp. Mỗi cơ quan ghi ngày nhắc ngay
        // trước khi gửi mail, job chạy lại không nhắc trùng; mail lỗi chỉ ghi log
        public async Task<SubmissionDueRemindResultDto> RemindDue()
        {
            var now = GetVietnamTime();
            var months = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_DEADLINE_WARNING) ?? 0);
            var targets = FindDueAgencies(now.Date)
                .Where(r => r.Status is SubmissionDueConst.STATUS_OVERDUE or SubmissionDueConst.STATUS_DUE_SOON)
                .Where(r => r.LastDueRemindedDate == null || r.LastDueRemindedDate.Value.Date < r.Deadline.AddMonths(-months))
                .ToList();
            _logger.LogInformation($"{nameof(RemindDue)} agencies={targets.Count}");
            var result = new SubmissionDueRemindResultDto { AgencyCount = targets.Count };
            if (targets.Count == 0)
            {
                return result;
            }

            var lines = new List<(string Name, string Text)>();
            foreach (var target in targets)
            {
                var text = String.Format(SubmissionDueConst.REMIND_TEXT_FORMAT, target.DueYear,
                    target.Deadline.ToString(SubmissionDueConst.DATE_FORMAT, CultureInfo.InvariantCulture), target.StatusName);
                var users = (from au in _khoDbContext.AgencyUsers
                             join u in _khoDbContext.Users on au.UserId equals u.Id
                             where au.AgencyId == target.AgencyId && !u.Deleted && (u.LockoutEnd == null || u.LockoutEnd < DateTimeOffset.UtcNow)
                             select new { u.Id, u.Email }).ToList();
                if (users.Count > 0)
                {
                    await _notificationService.NotifyAsync(new NotifyRequestDto
                    {
                        Type = NotificationConst.TYPE_SUBMISSION_DUE_REMINDED,
                        RefType = SubmissionDueConst.REF_TYPE_AGENCY,
                        RefId = target.AgencyId.ToString(CultureInfo.InvariantCulture),
                        UserIds = users.Select(u => u.Id).ToList(),
                        IncludeAdmins = false,
                        SubjectName = target.AgencyName,
                        ErrorMessage = text,
                    });
                    result.NotifiedUserCount += users.Count;
                }
                // Ghi trước khi gửi: tiến trình tắt giữa chừng thì lần chạy sau không gửi lại mail đã đi
                _khoDbContext.Agencies.Where(a => a.Id == target.AgencyId).ExecuteUpdate(u => u.SetProperty(a => a.LastDueRemindedDate, now));
                var emails = users.Select(u => u.Email).Append(target.Email);
                var body = String.Format(SubmissionDueConst.MAIL_BODY_FORMAT, WebUtility.HtmlEncode(target.AgencyName), WebUtility.HtmlEncode(text));
                result.MailSentCount += await SendMailsAsync(emails, SubmissionDueConst.MAIL_SUBJECT, body);
                lines.Add((target.AgencyName, text));
            }

            var archivists = FindUserIdsWithPermission(PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW);
            var names = lines.Take(SubmissionDueConst.SUMMARY_NAME_LIMIT).Select(l => l.Name).ToList();
            var nameText = String.Join(SubmissionDueConst.NAME_SEPARATOR, names);
            if (lines.Count > names.Count)
            {
                nameText = String.Format(SubmissionDueConst.SUMMARY_MORE_FORMAT, nameText, lines.Count - names.Count);
            }
            if (archivists.Count > 0)
            {
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_SUBMISSION_DUE_SUMMARY,
                    UserIds = archivists.Select(a => a.Id).ToList(),
                    IncludeAdmins = false,
                    SubjectName = lines.Count.ToString(CultureInfo.InvariantCulture),
                    ErrorMessage = nameText,
                });
                result.NotifiedUserCount += archivists.Count;
                var items = String.Concat(lines.Select(l => String.Format(SubmissionDueConst.SUMMARY_MAIL_ITEM_FORMAT, WebUtility.HtmlEncode(l.Name), WebUtility.HtmlEncode(l.Text))));
                result.MailSentCount += await SendMailsAsync(archivists.Select(a => a.Email),
                    String.Format(SubmissionDueConst.SUMMARY_MAIL_SUBJECT_FORMAT, lines.Count), String.Format(SubmissionDueConst.SUMMARY_MAIL_BODY_FORMAT, items));
            }
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_DUE_REMIND, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionDueConst.AUDIT_REMIND_FORMAT, lines.Count), null,
                new { AgencyIds = targets.Select(t => t.AgencyId).ToList(), result.NotifiedUserCount, result.MailSentCount }, AuditLogConstants.SYSTEM_USER);
            _khoDbContext.SaveChanges();
            return result;
        }

        // Gửi từng địa chỉ (bỏ trống, bỏ trùng); trả số thư gửi được
        private async Task<int> SendMailsAsync(IEnumerable<string?> emails, string subject, string body)
        {
            var sent = 0;
            foreach (var email in emails.Where(e => !String.IsNullOrWhiteSpace(e)).Select(e => e!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    await _mailExternal.SendAsync(email, subject, body);
                    sent++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(SendMailsAsync)} email={email}");
                }
            }
            return sent;
        }

        // Người được cấp một key (kể cả qua key cha), không gồm SuperAdmin, còn hoạt động
        private List<(string Id, string? Email)> FindUserIdsWithPermission(string permissionKey)
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in _khoDbContext.Roles
                          join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(permissionKey))
                .Select(g => g.Key)
                .ToList();
            return (from ur in _khoDbContext.UserRoles
                    join u in _khoDbContext.Users on ur.UserId equals u.Id
                    where roleIds.Contains(ur.RoleId) && !u.Deleted && (u.LockoutEnd == null || u.LockoutEnd < DateTimeOffset.UtcNow)
                    select new { u.Id, u.Email }).Distinct().ToList()
                    .Select(u => (u.Id, (string?)u.Email)).ToList();
        }
    }
}
