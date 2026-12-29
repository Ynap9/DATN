using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Dossier;
using kho.be.applications.Module.Submission.Dtos.Registration;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Submission.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Submission;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Implements
{
    // Hồ sơ quá trình thu nộp (TT05 Đ25.5d): tổng hợp diễn biến, người làm và văn bản của một đăng ký Hoàn thành; ZIP tải về chạy tác vụ nền
    public class SubmissionDossierService : BaseService, ISubmissionDossierService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IFormTemplatePdfExternal _formTemplatePdfExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly ISubmissionReceiveService _receiveService;
        private readonly INotificationService _notificationService;
        private readonly IMailExternal _mailExternal;
        private readonly ISubmissionApprovalService _approvalService;
        private readonly ISubmissionRegistrationService _registrationService;
        private readonly IFormTemplateService _formTemplateService;
        private readonly IPermissionService _permissionService;
        private readonly AuthServerSettings _authServerSettings;

        public SubmissionDossierService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionDossierService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IFileStorageExternal fileStorageExternal, IFormTemplatePdfExternal formTemplatePdfExternal,
            IBackgroundTaskService backgroundTaskService, ISubmissionReceiveService receiveService, INotificationService notificationService,
            IMailExternal mailExternal, IOptions<AuthServerSettings> authServerSettings, ISubmissionApprovalService approvalService,
            ISubmissionRegistrationService registrationService, IFormTemplateService formTemplateService, IPermissionService permissionService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _receiveService = receiveService;
            _approvalService = approvalService;
            _registrationService = registrationService;
            _formTemplateService = formTemplateService;
            _permissionService = permissionService;
            _notificationService = notificationService;
            _mailExternal = mailExternal;
            _authServerSettings = authServerSettings.Value;
            _fileStorageExternal = fileStorageExternal;
            _formTemplatePdfExternal = formTemplatePdfExternal;
            _backgroundTaskService = backgroundTaskService;
        }

        // Trang hồ sơ quá trình: thông tin chính, các bước (lịch sử trạng thái + mốc ký văn bản) kèm người làm, danh sách tệp (văn bản phê duyệt lấy bản ký đầy đủ nhất)
        public ViewProcessDossierDto FindProcessDossier(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindProcessDossier)} registrationId={registrationId}");
            var registration = GetCompletedRegistration(registrationId);
            var agencyName = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => a.Name).FirstOrDefault();
            var ids = new[] { registration.ReceivedBy, registration.ApprovedBy }.Where(id => id != null).Select(id => id!).Distinct().ToList();
            var userNames = _khoDbContext.Users.Where(u => ids.Contains(u.Id)).ToList()
                .ToDictionary(u => u.Id, u => String.IsNullOrEmpty(u.FullName) ? u.UserName ?? String.Empty : u.FullName);
            var histories = FindHistories(registration.Id);
            var files = FindFiles(registration).Select(f => f.View).ToList();
            var minutes = _approvalService.FindMinutes(registration.Id);
            foreach (var file in files.Where(f => f.MinutesId != null))
            {
                var item = minutes.First(m => m.Id == file.MinutesId);
                file.Date = item.AgencySignedDate ?? item.SignedDate ?? (item.HasFile ? item.ModifiedDate : null);
            }
            var steps = histories.Select(h => new ProcessDossierStepDto
            {
                Date = h.CreatedDate,
                Name = String.IsNullOrEmpty(h.Note) ? h.ToStatusName : String.Format(SubmissionDossierConst.STEP_NOTE_FORMAT, h.ToStatusName, h.Note),
                UserName = h.UserName,
            }).ToList();
            steps.AddRange(minutes.Where(m => m.SignedDate != null).Select(m => new ProcessDossierStepDto
            {
                Date = m.SignedDate!.Value,
                Name = String.Format(SubmissionDossierConst.STEP_ARCHIVE_SIGNED_FORMAT, m.KindName),
                UserName = m.SignedByName,
            }));
            steps.AddRange(minutes.Where(m => m.AgencySignedDate != null).Select(m => new ProcessDossierStepDto
            {
                Date = m.AgencySignedDate!.Value,
                Name = String.Format(SubmissionDossierConst.STEP_AGENCY_SIGNED_FORMAT, m.KindName),
                UserName = m.AgencySignedByName,
            }));
            return new ViewProcessDossierDto
            {
                RegistrationId = registration.Id,
                Code = registration.Code,
                AgencyName = agencyName ?? String.Empty,
                Status = registration.Status,
                StatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(registration.Status, String.Empty),
                DecisionNo = registration.DecisionNo,
                DecisionDate = registration.DecisionDate,
                ReceivedDate = registration.ReceivedDate,
                ReceivedByName = registration.ReceivedBy != null ? userNames.GetValueOrDefault(registration.ReceivedBy) : null,
                SubmittedForApprovalDate = registration.SubmittedForApprovalDate,
                ApprovedDate = registration.ApprovedDate,
                ApprovedByName = registration.ApprovedBy != null ? userNames.GetValueOrDefault(registration.ApprovedBy) : null,
                ReportedDate = registration.ReportedDate,
                Histories = histories,
                Steps = steps.OrderBy(s => s.Date).ToList(),
                Files = files,
            };
        }

        // Tải một tệp của hồ sơ quá trình theo nhóm; văn bản phê duyệt / tài liệu kèm theo cần thêm id của văn bản / tài liệu
        public async Task<ExportFileDto> DownloadProcessFile(int registrationId, int group, int? refId)
        {
            _logger.LogInformation($"{nameof(DownloadProcessFile)} registrationId={registrationId}, group={group}, refId={refId}");
            var file = FindFiles(GetCompletedRegistration(registrationId))
                .FirstOrDefault(f => f.View.HasFile && f.View.Group == group && (f.View.MinutesId ?? f.View.AttachmentId) == refId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorProcessFileNotFound);
            return new ExportFileDto
            {
                FileName = file.View.FileName!,
                ContentType = SubmissionDossierConst.FILE_CONTENT_TYPE,
                Content = file.Build != null ? file.Build() : await _fileStorageExternal.DownloadAsync(file.ObjectKey!),
            };
        }

        public ViewProcessDossierZipDto FindProcessZip(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindProcessZip)} registrationId={registrationId}");
            return BuildZipView(GetCompletedRegistration(registrationId));
        }

        // Tạo ZIP mới (lấy bản văn bản hiện hành mỗi lần, vì cơ quan nộp còn tải lên bản ký sau khi duyệt); đang nén thì trả trạng thái hiện tại
        public ViewProcessDossierZipDto RequestProcessZip(int registrationId)
        {
            _logger.LogInformation($"{nameof(RequestProcessZip)} registrationId={registrationId}, userId={getCurrentUserId()}");
            var registration = GetCompletedRegistration(registrationId);
            var view = BuildZipView(registration);
            if (view.Status is SubmissionDossierConst.ZIP_STATUS_WAITING or SubmissionDossierConst.ZIP_STATUS_RUNNING)
            {
                return view;
            }
            var parameters = new SubmissionProcessZipParametersDto
            {
                RegistrationId = registration.Id,
                FileName = String.Format(SubmissionDossierConst.ZIP_FILE_NAME_FORMAT, registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture)),
                ObjectKey = String.Format(SubmissionDossierConst.ZIP_OBJECT_KEY_FORMAT, registration.Id, Guid.NewGuid().ToString("N")),
            };
            _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SUBMISSION_PROCESS_ZIP, SubmissionConst.REF_TYPE_REGISTRATION,
                registration.Id.ToString(CultureInfo.InvariantCulture), Guid.NewGuid(), parameters,
                String.Format(SubmissionDossierConst.ZIP_EXCLUSIVE_KEY_FORMAT, registration.Id));
            return BuildZipView(registration);
        }

        // Nén mục lục PDF + tệp từng nhóm ra file tạm trên đĩa, đưa lên kho file; xong thì xoá ZIP của lần nén trước
        public async Task<object?> BuildProcessZipFromJob(SubmissionProcessZipParametersDto parameters, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(BuildProcessZipFromJob)} registrationId={parameters.RegistrationId}, objectKey={parameters.ObjectKey}");
            var registration = _khoDbContext.SubmissionRegistrations.AsNoTracking().First(r => r.Id == parameters.RegistrationId);
            var files = FindFiles(registration);
            // Tên tệp trong ZIP chốt trước để mục lục ghi đúng đường dẫn
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var index = 0;
            foreach (var file in files.Where(f => f.View.HasFile))
            {
                var name = SubmissionApprovalService.UniqueName(usedNames, SubmissionApprovalService.SafeEntryName(file.View.FileName!), ++index);
                file.EntryName = String.Format(SubmissionDossierConst.ZIP_ENTRY_FORMAT, SubmissionDossierConst.ZIP_FOLDERS[file.View.Group], name);
            }
            // Mục lục: bảng tệp (đường dẫn trong ZIP, bản ký) rồi trang diễn biến xử lý
            var agencyName = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => a.Name).FirstOrDefault();
            var subtitle = String.Format(SubmissionDossierConst.INDEX_SUBTITLE_FORMAT, registration.Code, agencyName);
            var fileRows = files.Select((f, i) => new[]
            {
                (i + 1).ToString(CultureInfo.InvariantCulture), f.View.GroupName, f.View.Name, f.EntryName ?? SubmissionDossierConst.EMPTY_TEXT, f.View.Note ?? String.Empty,
            }).ToList();
            var historyRows = FindHistories(registration.Id).Select((h, i) => new[]
            {
                (i + 1).ToString(CultureInfo.InvariantCulture),
                h.CreatedDate.ToString(SubmissionDossierConst.DATE_TIME_FORMAT, CultureInfo.InvariantCulture),
                h.FromStatusName != null ? String.Format(SubmissionDossierConst.HISTORY_STATUS_FORMAT, h.FromStatusName, h.ToStatusName) : h.ToStatusName,
                h.UserName ?? String.Empty,
                h.Note ?? String.Empty,
            }).ToList();
            var fileList = _formTemplatePdfExternal.RenderList(SubmissionDossierConst.INDEX_TITLE, subtitle,
                SubmissionDossierConst.INDEX_COLUMNS, SubmissionDossierConst.INDEX_WEIGHTS, OrEmpty(fileRows, SubmissionDossierConst.INDEX_COLUMNS.Count));
            var historyList = _formTemplatePdfExternal.RenderList(SubmissionDossierConst.HISTORY_TITLE, subtitle,
                SubmissionDossierConst.HISTORY_COLUMNS, SubmissionDossierConst.HISTORY_WEIGHTS, OrEmpty(historyRows, SubmissionDossierConst.HISTORY_COLUMNS.Count));
            var indexPdf = _formTemplatePdfExternal.Merge([fileList, historyList]);

            await using var zipStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None,
                SubmissionDossierConst.ZIP_BUFFER_BYTES, FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                var indexEntry = archive.CreateEntry(SubmissionDossierConst.INDEX_FILE_NAME, CompressionLevel.NoCompression);
                await using (var entryStream = indexEntry.Open())
                {
                    await entryStream.WriteAsync(indexPdf);
                }
                var withFile = files.Where(f => f.EntryName != null).ToList();
                for (var i = 0; i < withFile.Count; i++)
                {
                    // PDF đã nén sẵn nên không nén thêm cho nhanh
                    var entry = archive.CreateEntry(withFile[i].EntryName!, CompressionLevel.NoCompression);
                    await using (var entryStream = entry.Open())
                    {
                        if (withFile[i].Build != null)
                        {
                            await entryStream.WriteAsync(withFile[i].Build!());
                        }
                        else
                        {
                            await _fileStorageExternal.DownloadToAsync(withFile[i].ObjectKey!, entryStream);
                        }
                    }
                    await progress.ReportAsync((i + 1) * 100 / withFile.Count, null);
                }
            }
            zipStream.Position = 0;
            await _fileStorageExternal.UploadPrivateAsync(zipStream, parameters.ObjectKey, SubmissionDossierConst.ZIP_CONTENT_TYPE);

            // ZIP các lần nén trước không còn ai tải (trạng thái chỉ trỏ lần gần nhất); xoá lỗi chỉ để lại tệp mồ côi
            var refId = registration.Id.ToString(CultureInfo.InvariantCulture);
            var oldKeys = _khoDbContext.BackgroundTasks.AsNoTracking()
                .Where(t => t.Kind == BackgroundTaskConst.KIND_SUBMISSION_PROCESS_ZIP && t.RefType == SubmissionConst.REF_TYPE_REGISTRATION && t.RefId == refId
                    && t.Status == BackgroundTaskConst.STATUS_SUCCEEDED)
                .Select(t => t.ParametersJson).ToList()
                .Select(json => JsonSerializer.Deserialize<SubmissionProcessZipParametersDto>(json)!.ObjectKey)
                .Where(key => key != parameters.ObjectKey).ToList();
            foreach (var key in oldKeys)
            {
                await _fileStorageExternal.DeleteAsync(key);
            }
            return new { parameters.ObjectKey, FileCount = files.Count(f => f.EntryName != null) };
        }

        // Gửi báo cáo kết quả thu nộp (TT05 Đ25.5c): chuông + mail cho mọi tài khoản cơ quan quản lý nhà nước còn hoạt động, link xem hồ sơ quá trình; ghi
        // ngày gửi (gửi lại thì ghi ngày mới). Mail lỗi chỉ ghi log, không chặn chuông
        public async Task<ViewSubmissionReportDto> SendReport(int registrationId)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SendReport)} registrationId={registrationId}, userId={currentUserId}");
            var registration = GetCompletedRegistration(registrationId);
            var recipients = (from r in _khoDbContext.Roles
                              join ur in _khoDbContext.UserRoles on r.Id equals ur.RoleId
                              join u in _khoDbContext.Users on ur.UserId equals u.Id
                              where r.Name == RoleConstants.ROLE_STATE_MANAGER && !u.Deleted && (u.LockoutEnd == null || u.LockoutEnd < DateTimeOffset.UtcNow)
                              select new { u.Id, u.Email })
                             .Distinct().ToList();
            if (recipients.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNoStateManager);
            }

            var agencyName = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => a.Name).FirstOrDefault() ?? String.Empty;
            var results = _receiveService.FindDossierResults(registration.Id);
            var passedCount = results.Count(r => r.Result == SubmissionConst.REVIEW_RESULT_PASSED);
            var failedCount = results.Count(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED);
            var decisionDate = registration.DecisionDate?.ToString(SubmissionDossierConst.DATE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty;
            var now = GetVietnamTime();
            var oldReportedDate = registration.ReportedDate;
            registration.ReportedDate = now;
            registration.ModifiedBy = currentUserId;
            registration.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REPORT, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionDossierConst.AUDIT_REPORT_FORMAT, registration.Code), new { ReportedDate = oldReportedDate },
                new { registration.ReportedDate, RecipientUserIds = recipients.Select(r => r.Id).ToList() });
            _khoDbContext.SaveChanges();

            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_SUBMISSION_REPORTED,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = recipients.Select(r => r.Id).ToList(),
                IncludeAdmins = false,
                ActorUserId = currentUserId,
                ExcludeActor = true,
                SubjectName = registration.Code,
                ErrorMessage = String.Format(SubmissionDossierConst.REPORT_SUMMARY_FORMAT, agencyName, registration.DecisionNo, decisionDate, passedCount, failedCount),
            });

            var link = String.Format(SubmissionDossierConst.REPORT_LINK_FORMAT, _authServerSettings.AppUrl.TrimEnd('/'), registration.Id);
            var subject = String.Format(SubmissionDossierConst.REPORT_MAIL_SUBJECT_FORMAT, registration.Code);
            var body = String.Format(SubmissionDossierConst.REPORT_MAIL_BODY_FORMAT, WebUtility.HtmlEncode(registration.Code), WebUtility.HtmlEncode(agencyName),
                WebUtility.HtmlEncode(registration.DecisionNo), decisionDate, passedCount, failedCount, WebUtility.HtmlEncode(link));
            var mailSent = 0;
            foreach (var email in recipients.Select(r => r.Email).Where(e => !String.IsNullOrWhiteSpace(e)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    await _mailExternal.SendAsync(email!, subject, body);
                    mailSent++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(SendReport)} mail registrationId={registration.Id}, email={email}");
                }
            }
            return new ViewSubmissionReportDto { ReportedDate = now, RecipientCount = recipients.Count, MailSentCount = mailSent };
        }

        private SubmissionRegistration GetCompletedRegistration(int registrationId)
        {
            var registration = _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == registrationId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_COMPLETED)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorProcessDossierNotCompleted);
            }
            // Cơ quan quản lý nhà nước chỉ xem được hồ sơ quá trình của đăng ký kho đã gửi báo cáo
            if (registration.ReportedDate == null
                && !_permissionService.HasAnyPermission(getCurrentUserId(), [PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE]))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorProcessDossierNotReported);
            }
            return registration;
        }

        // Tệp của hồ sơ theo thứ tự lập: mục lục đăng ký, văn bản đề nghị, báo cáo xử lý, văn bản phê duyệt, tài liệu kèm theo. Mục lục và báo cáo
        // không lưu tệp nên dựng lại lúc tải (Build)
        private List<SubmissionProcessFileDto> FindFiles(SubmissionRegistration registration)
        {
            var files = new List<SubmissionProcessFileDto>();
            var code = registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture);
            files.Add(new SubmissionProcessFileDto(null, new ProcessDossierFileDto
            {
                Group = SubmissionDossierConst.FILE_GROUP_CATALOG,
                Name = SubmissionDossierConst.FILE_GROUP_NAMES[SubmissionDossierConst.FILE_GROUP_CATALOG],
                FileName = String.Format(SubmissionConst.CATALOG_EXPORT_FILE_NAME_FORMAT, code),
                Date = registration.FirstSubmittedDate,
                HasFile = true,
            }, () => _registrationService.BuildCatalogFile(registration).Content));
            if (registration.RequestLetterObjectKey != null)
            {
                files.Add(new SubmissionProcessFileDto(registration.RequestLetterObjectKey, new ProcessDossierFileDto
                {
                    Group = SubmissionDossierConst.FILE_GROUP_REQUEST_LETTER,
                    Name = SubmissionDossierConst.FILE_GROUP_NAMES[SubmissionDossierConst.FILE_GROUP_REQUEST_LETTER],
                    FileName = registration.RequestLetterFileName,
                    Date = registration.FirstSubmittedDate,
                    HasFile = true,
                }));
            }
            files.Add(new SubmissionProcessFileDto(null, new ProcessDossierFileDto
            {
                Group = SubmissionDossierConst.FILE_GROUP_REPORT,
                Name = SubmissionDossierConst.FILE_GROUP_NAMES[SubmissionDossierConst.FILE_GROUP_REPORT],
                FileName = String.Format(SubmissionConst.REPORT_FILE_NAME_FORMAT, code),
                Date = registration.SubmittedForApprovalDate,
                HasFile = true,
            }, () => _formTemplateService.RenderDocx(FormTemplateConst.CODE_BC_XULY, _receiveService.BuildApprovedProcessReportData(registration.Id))));
            var minutesList = _approvalService.FindApplicableMinutesQuery(registration).AsNoTracking().OrderBy(m => m.Kind).ToList();
            // Biên bản nhận gói lập ở bước nộp; đăng ký đã ký bản ở bước phê duyệt thì chỉ lấy bản đã ký
            if (registration.SubmitMethod == SubmissionConst.SUBMIT_METHOD_DIRECT && !String.IsNullOrEmpty(registration.HandoverJson)
                && minutesList.All(m => m.Kind != SubmissionApprovalConst.MINUTES_KIND_HANDOVER_PACKAGE))
            {
                files.Add(new SubmissionProcessFileDto(null, new ProcessDossierFileDto
                {
                    Group = SubmissionDossierConst.FILE_GROUP_MINUTES,
                    Name = SubmissionApprovalConst.MINUTES_KIND_NAMES[SubmissionApprovalConst.MINUTES_KIND_HANDOVER_PACKAGE],
                    FileName = String.Format(SubmissionConst.HANDOVER_FILE_NAME_FORMAT, code),
                    Date = registration.ReceivedDate,
                    HasFile = true,
                }, () => _registrationService.BuildHandoverFile(registration).Content));
            }
            foreach (var minutes in minutesList)
            {
                var (objectKey, version, suffix) = minutes.SignedByAgencyObjectKey != null
                    ? (minutes.SignedByAgencyObjectKey, SubmissionDossierConst.VERSION_AGENCY_SIGNED, SubmissionApprovalConst.FILE_NAME_AGENCY_SUFFIX)
                    : minutes.SignedObjectKey != null
                        ? (minutes.SignedObjectKey, SubmissionDossierConst.VERSION_ARCHIVE_SIGNED, SubmissionApprovalConst.FILE_NAME_SIGNED_SUFFIX)
                        : minutes.ObjectKey != null
                            ? (minutes.ObjectKey, SubmissionDossierConst.VERSION_GENERATED, String.Empty)
                            : ((string?)null, SubmissionDossierConst.VERSION_NOT_GENERATED, String.Empty);
                files.Add(new SubmissionProcessFileDto(objectKey, new ProcessDossierFileDto
                {
                    Group = SubmissionDossierConst.FILE_GROUP_MINUTES,
                    Name = SubmissionApprovalConst.MINUTES_KIND_NAMES[minutes.Kind],
                    FileName = objectKey != null ? SubmissionApprovalService.MinutesFileName(minutes.Kind, registration, suffix) : null,
                    Note = version,
                    HasFile = objectKey != null,
                    MinutesId = minutes.Id,
                }));
            }
            foreach (var attachment in _khoDbContext.SubmissionAttachments.AsNoTracking().Where(a => a.RegistrationId == registration.Id)
                .OrderBy(a => a.Kind).ThenBy(a => a.Id).ToList())
            {
                files.Add(new SubmissionProcessFileDto(attachment.ObjectKey, new ProcessDossierFileDto
                {
                    Group = SubmissionDossierConst.FILE_GROUP_ATTACHMENT,
                    Name = SubmissionConst.ATTACHMENT_KIND_NAMES.GetValueOrDefault(attachment.Kind, String.Empty),
                    FileName = attachment.FileName,
                    Date = attachment.CreatedDate,
                    HasFile = true,
                    AttachmentId = attachment.Id,
                }));
            }
            files.ForEach(f => f.View.GroupName = SubmissionDossierConst.FILE_GROUP_NAMES[f.View.Group]);
            return files;
        }

        private List<ViewStatusHistoryDto> FindHistories(int registrationId)
        {
            var histories = (from h in _khoDbContext.SubmissionStatusHistories
                             join u in _khoDbContext.Users on h.CreatedBy equals u.Id into users
                             from u in users.DefaultIfEmpty()
                             where h.RefType == SubmissionConst.REF_TYPE_REGISTRATION && h.RefId == registrationId
                             orderby h.Id
                             select new ViewStatusHistoryDto
                             {
                                 CreatedDate = h.CreatedDate,
                                 FromStatus = h.FromStatus,
                                 ToStatus = h.ToStatus,
                                 UserName = u != null ? (u.FullName != null && u.FullName != String.Empty ? u.FullName : u.UserName) : null,
                                 Note = h.Note,
                             })
                            .ToList();
            histories.ForEach(h =>
            {
                h.FromStatusName = h.FromStatus == null ? null : SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(h.FromStatus.Value);
                h.ToStatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(h.ToStatus, String.Empty);
            });
            return histories;
        }

        private static List<string[]> OrEmpty(List<string[]> rows, int columnCount)
        {
            if (rows.Count > 0)
            {
                return rows;
            }
            var empty = Enumerable.Repeat(String.Empty, columnCount).ToArray();
            empty[1] = SubmissionDossierConst.EMPTY_TEXT;
            return [empty];
        }

        // ZIP sẵn sàng khi tác vụ gần nhất Thành công; còn lại theo trạng thái tác vụ
        private ViewProcessDossierZipDto BuildZipView(SubmissionRegistration registration)
        {
            var refId = registration.Id.ToString(CultureInfo.InvariantCulture);
            var task = _khoDbContext.BackgroundTasks.AsNoTracking()
                .Where(t => t.Kind == BackgroundTaskConst.KIND_SUBMISSION_PROCESS_ZIP && t.RefType == SubmissionConst.REF_TYPE_REGISTRATION && t.RefId == refId)
                .OrderByDescending(t => t.Id).FirstOrDefault();
            var view = new ViewProcessDossierZipDto { BackgroundTaskId = task?.Id, Progress = task?.Progress, FinishedDate = task?.FinishedDate };
            view.Status = task?.Status switch
            {
                null => SubmissionDossierConst.ZIP_STATUS_NONE,
                BackgroundTaskConst.STATUS_WAITING => SubmissionDossierConst.ZIP_STATUS_WAITING,
                BackgroundTaskConst.STATUS_RUNNING => SubmissionDossierConst.ZIP_STATUS_RUNNING,
                BackgroundTaskConst.STATUS_SUCCEEDED => SubmissionDossierConst.ZIP_STATUS_READY,
                _ => SubmissionDossierConst.ZIP_STATUS_FAILED,
            };
            view.StatusName = SubmissionDossierConst.ZIP_STATUS_NAMES[view.Status];
            if (task != null)
            {
                var parameters = JsonSerializer.Deserialize<SubmissionProcessZipParametersDto>(task.ParametersJson)!;
                view.FileName = parameters.FileName;
                if (view.Status == SubmissionDossierConst.ZIP_STATUS_READY)
                {
                    view.DownloadUrl = _fileStorageExternal.GetTemporaryUrl(parameters.ObjectKey, parameters.FileName,
                        TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true);
                }
                if (view.Status == SubmissionDossierConst.ZIP_STATUS_FAILED)
                {
                    view.ErrorMessage = task.ErrorMessage ?? SubmissionDossierConst.ZIP_FAILED_MESSAGE;
                }
            }
            return view;
        }
    }
}
