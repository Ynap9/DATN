using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Registration;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Submission.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Submission;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Submission.Implements
{
    // Đăng ký nộp và xác nhận đăng ký (TT05 Đ20, Đ21)
    public class SubmissionRegistrationService : BaseService, ISubmissionRegistrationService
    {
        private static readonly string[] ViewPermissions = [PermissionConstants.FUNCTION_REGISTRATION_VIEW, PermissionConstants.FUNCTION_REGISTRATION_REVIEW];
        private static readonly string[] ReviewPermissions = [PermissionConstants.FUNCTION_REGISTRATION_REVIEW];
        private static readonly string[] CatalogDateFormats = ["dd/MM/yyyy", "d/M/yyyy"];
        private static readonly Regex ThousandsNumber = new(@"^\d{1,3}([.,]\d{3})+$", RegexOptions.Compiled);
        private static readonly byte[] PdfSignature = Encoding.ASCII.GetBytes("%PDF-");

        private readonly IPermissionService _permissionService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IWorkingDayService _workingDayService;
        private readonly INotificationService _notificationService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IExcelReaderExternal _excelReaderExternal;
        private readonly IExcelExternal _excelExternal;
        private readonly IFormTemplateService _formTemplateService;

        public SubmissionRegistrationService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionRegistrationService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IPermissionService permissionService, IBusinessRuleService businessRuleService, IWorkingDayService workingDayService,
            INotificationService notificationService, IFileStorageExternal fileStorageExternal, IExcelReaderExternal excelReaderExternal, IExcelExternal excelExternal,
            IFormTemplateService formTemplateService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _businessRuleService = businessRuleService;
            _workingDayService = workingDayService;
            _notificationService = notificationService;
            _fileStorageExternal = fileStorageExternal;
            _excelReaderExternal = excelReaderExternal;
            _excelExternal = excelExternal;
            _formTemplateService = formTemplateService;
        }

        // Danh sách đăng ký trong phạm vi được xem, mới lập trước
        public PagingResult<ViewRegistrationDto> FindRegistrationPaging(FindPagingRegistrationDto dto)
        {
            _logger.LogInformation($"{nameof(FindRegistrationPaging)} dto={JsonSerializer.Serialize(dto)}");
            var currentAgencyId = FindCurrentAgencyId();
            var today = GetVietnamTime().Date;
            var query = from r in VisibleRegistrations(currentAgencyId)
                        join a in _khoDbContext.Agencies on r.AgencyId equals a.Id
                        join f in _khoDbContext.Fonds on r.FondsId equals f.Id into fonds
                        from f in fonds.DefaultIfEmpty()
                        where (dto.Status == null || r.Status == dto.Status)
                            && (currentAgencyId != null || dto.AgencyId == null || r.AgencyId == dto.AgencyId)
                            && (dto.Year == null || r.Year == dto.Year || (r.Year == null && r.CreatedDate!.Value.Year == dto.Year))
                            && (String.IsNullOrEmpty(dto.Keyword) || (r.Code != null && r.Code.Contains(dto.Keyword))
                                || (f != null && f.Name.Contains(dto.Keyword))
                                || (r.ProposedFondsName != null && r.ProposedFondsName.Contains(dto.Keyword))
                                || r.ContentSummary.Contains(dto.Keyword)
                                || a.Name.Contains(dto.Keyword))
                        orderby r.Id descending
                        select new ViewRegistrationDto
                        {
                            Id = r.Id,
                            Code = r.Code,
                            AgencyId = r.AgencyId,
                            AgencyName = a.Name,
                            FondsId = r.FondsId,
                            FondsName = f != null ? f.Name : null,
                            ProposedFondsName = r.ProposedFondsName,
                            CatalogType = r.CatalogType,
                            CatalogItemCount = _khoDbContext.SubmissionCatalogItems.Count(i => i.RegistrationId == r.Id),
                            Status = r.Status,
                            ResponseDeadline = r.ResponseDeadline,
                            IsOverdue = r.Status == SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM && r.ResponseDeadline < today,
                            FirstSubmittedDate = r.FirstSubmittedDate,
                            CreatedDate = r.CreatedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            items.ForEach(item =>
            {
                item.StatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
                item.CatalogTypeName = SubmissionConst.CATALOG_TYPE_NAMES.GetValueOrDefault(item.CatalogType, String.Empty);
            });
            return new PagingResult<ViewRegistrationDto> { Items = items, TotalItems = total };
        }

        // Chi tiết đăng ký + mục lục + lịch sử + các việc người đang xem được làm
        public FindRegistrationByIdDto FindRegistrationById(int id)
        {
            _logger.LogInformation($"{nameof(FindRegistrationById)} id={id}");
            var currentUserId = getCurrentUserId();
            var currentAgencyId = FindCurrentAgencyId();
            var registration = VisibleRegistrations(currentAgencyId).FirstOrDefault(r => r.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            var agency = _khoDbContext.Agencies.Where(a => a.Id == registration.AgencyId).Select(a => new { a.Code, a.Name, a.Status }).First();
            var fonds = registration.FondsId == null ? null
                : _khoDbContext.Fonds.Where(f => f.Id == registration.FondsId).Select(f => new { f.Code, f.Name }).FirstOrDefault();
            var items = _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == id).OrderBy(i => i.OrderNo)
                .Select(i => new ViewCatalogItemDto
                {
                    Id = i.Id,
                    OrderNo = i.OrderNo,
                    Code = i.Code,
                    Title = i.Title,
                    StartDate = i.StartDate,
                    EndDate = i.EndDate,
                    PageCount = i.PageCount,
                    AccessMode = i.AccessMode,
                    Source = i.Source,
                    DocumentCount = i.DocumentCount,
                    Note = i.Note,
                    ReviewComment = i.ReviewComment,
                })
                .ToList();
            var histories = (from h in _khoDbContext.SubmissionStatusHistories
                             join u in _khoDbContext.Users on h.CreatedBy equals u.Id into users
                             from u in users.DefaultIfEmpty()
                             where h.RefType == SubmissionConst.REF_TYPE_REGISTRATION && h.RefId == id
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

            var now = GetVietnamTime();
            var isOwnAgency = currentAgencyId == registration.AgencyId;
            var canEdit = isOwnAgency && agency.Status == AgencyConst.STATUS_ACTIVE
                && SubmissionConst.REGISTRATION_EDITABLE_STATUSES.Contains(registration.Status);
            var isSubmitted = registration.FirstSubmittedDate != null;
            return new FindRegistrationByIdDto
            {
                Id = registration.Id,
                Code = registration.Code,
                Year = registration.Year,
                SubmissionSymbol = registration.SubmissionSymbol,
                AgencyId = registration.AgencyId,
                AgencyCode = agency.Code,
                AgencyName = agency.Name,
                SubmissionNo = registration.SubmissionNo
                    ?? (registration.Status == SubmissionConst.REGISTRATION_STATUS_REJECTED ? null : FindNextSubmissionNo(registration.AgencyId)),
                FondsId = registration.FondsId,
                FondsCode = fonds?.Code,
                FondsName = fonds?.Name,
                ProposedFondsName = registration.ProposedFondsName,
                PaperStatus = registration.PaperStatus,
                PaperNote = registration.PaperNote,
                ContentSummary = registration.ContentSummary,
                TotalItemCount = items.Count,
                TotalPageCount = registration.CatalogType == SubmissionConst.CATALOG_TYPE_DOSSIER ? items.Sum(i => i.PageCount ?? 0) : null,
                TotalSize = registration.TotalSize,
                CatalogType = registration.CatalogType,
                CatalogTypeName = SubmissionConst.CATALOG_TYPE_NAMES.GetValueOrDefault(registration.CatalogType, String.Empty),
                PackageType = SubmissionConst.CATALOG_PACKAGE_TYPES.GetValueOrDefault(registration.CatalogType, String.Empty),
                ExpectedSubmitDate = registration.ExpectedSubmitDate,
                SubmitMethod = registration.SubmitMethod,
                ContactName = registration.ContactName,
                ContactTitle = registration.ContactTitle,
                ContactPhone = registration.ContactPhone,
                ContactEmail = registration.ContactEmail,
                SpecialNote = registration.SpecialNote,
                ClassificationType = registration.ClassificationType,
                CurrentArchiveYear = registration.CurrentArchiveYear,
                DigitizationProject = registration.DigitizationProject,
                RequestLetterFileName = registration.RequestLetterFileName,
                RequestLetterUrl = registration.RequestLetterObjectKey == null ? null
                    : _fileStorageExternal.GetTemporaryUrl(registration.RequestLetterObjectKey, registration.RequestLetterFileName!,
                        TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                Status = registration.Status,
                StatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(registration.Status, String.Empty),
                FirstSubmittedDate = registration.FirstSubmittedDate,
                ResponseDeadline = registration.ResponseDeadline,
                IsOverdue = registration.Status == SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM && registration.ResponseDeadline < now.Date,
                LateRegistration = registration.LateRegistration,
                LateWarning = BuildLateWarning(registration.CurrentArchiveYear, isSubmitted ? registration.FirstSubmittedDate!.Value : now),
                ReviewNote = registration.ReviewNote,
                AgreedRequirement = registration.AgreedRequirement,
                AgreedMethod = registration.AgreedMethod,
                AgreedFromDate = registration.AgreedFromDate,
                AgreedToDate = registration.AgreedToDate,
                RejectReason = registration.RejectReason,
                RejectReasonName = registration.RejectReason == null ? null : SubmissionConst.REJECT_REASON_NAMES.GetValueOrDefault(registration.RejectReason.Value),
                RejectNote = registration.RejectNote,
                ReviewedDate = registration.ReviewedDate,
                DecisionNo = registration.DecisionNo,
                DecisionDate = registration.DecisionDate,
                CreatedDate = registration.CreatedDate,
                CanEdit = canEdit,
                CanSubmit = canEdit,
                CanDelete = canEdit && registration.Status == SubmissionConst.REGISTRATION_STATUS_DRAFT,
                CanReview = currentAgencyId == null && registration.Status == SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM
                    && _permissionService.HasAnyPermission(currentUserId, ReviewPermissions),
                CatalogItems = items,
                Histories = histories,
            };
        }

        // Cơ quan nộp lập đăng ký Nháp cho cơ quan mình; nháp chỉ cần loại mục lục và năm nộp vào lưu trữ hiện hành
        public int CreateRegistration(SaveRegistrationDto dto)
        {
            _logger.LogInformation($"{nameof(CreateRegistration)} dto={JsonSerializer.Serialize(dto)}");
            var agency = GetActiveAgencyOfCurrentUser();
            var registration = new SubmissionRegistration
            {
                AgencyId = agency.Id,
                Status = SubmissionConst.REGISTRATION_STATUS_DRAFT,
            };
            ApplyRegistrationValues(registration, dto, false);
            _khoDbContext.SubmissionRegistrations.Add(registration);
            _khoDbContext.SaveChanges();

            AddHistory(registration.Id, null, SubmissionConst.REGISTRATION_STATUS_DRAFT, null);
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(SubmissionConst.AUDIT_CREATE_FORMAT, agency.Name), null, new { registration.Id, registration.AgencyId, dto });
            _khoDbContext.SaveChanges();
            return registration.Id;
        }

        // Sửa thông tin khi Nháp / Cần sửa mục lục; đã có mã thì giữ ký hiệu nộp đã ghép trong mã
        public void UpdateRegistration(UpdateRegistrationDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateRegistration)} dto={JsonSerializer.Serialize(dto)}");
            var registration = GetEditableRegistration(dto.Id);
            var hasItems = _khoDbContext.SubmissionCatalogItems.Any(i => i.RegistrationId == registration.Id);
            var oldData = new { registration.FondsId, registration.ProposedFondsName, registration.CatalogType, registration.CurrentArchiveYear, registration.ContentSummary };
            ApplyRegistrationValues(registration, dto, hasItems);
            registration.ModifiedBy = getCurrentUserId();
            registration.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_UPDATE_FORMAT, DisplayName(registration)), oldData, dto);
            _khoDbContext.SaveChanges();
        }

        // Lưu cả bảng mục lục: xoá cứng dòng cũ (mất cả ý kiến của kho trên dòng cũ), thêm dòng mới theo thứ tự gửi lên
        public void ReplaceCatalog(int registrationId, List<SaveCatalogItemDto> items)
        {
            _logger.LogInformation($"{nameof(ReplaceCatalog)} registrationId={registrationId}, count={items?.Count}");
            var registration = GetEditableRegistration(registrationId);
            var rows = (items ?? new List<SaveCatalogItemDto>()).Select((item, index) => (RowNumber: index + 1, Item: item)).ToList();
            var newItems = BuildCatalogItems(registration, rows, ErrorCodes.SubmissionErrorRegistrationValueInvalid, new List<string>());
            SaveCatalog(registration, newItems);
        }

        // Nhập mục lục từ Excel theo mẫu (ghi đè cả mục lục, lỗi dòng nào báo dòng đó, không nhận một nửa)
        public async Task<int> ImportCatalogFromExcel(int registrationId, ImportCatalogDto dto)
        {
            _logger.LogInformation($"{nameof(ImportCatalogFromExcel)} registrationId={registrationId}, fileName={dto.File?.FileName}");
            var registration = GetEditableRegistration(registrationId);
            if (dto.File == null || dto.File.Length == 0
                || !String.Equals(Path.GetExtension(dto.File.FileName), SubmissionConst.EXCEL_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogExcelInvalid);
            }

            // Bộ đọc Excel chung đọc từ kho tệp nên tải lên tạm, đọc xong xoá
            var objectKey = String.Format(SubmissionConst.CATALOG_IMPORT_OBJECT_KEY_FORMAT, registrationId, Guid.NewGuid().ToString("N"));
            SheetTable table;
            await using (var content = dto.File.OpenReadStream())
            {
                await _fileStorageExternal.UploadPrivateAsync(content, objectKey, dto.File.ContentType);
            }
            try
            {
                var sheetName = (await _excelReaderExternal.GetSheetHeadersAsync(objectKey)).Select(s => s.SheetName).FirstOrDefault()
                    ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogExcelInvalid, SubmissionConst.EXCEL_EMPTY);
                table = await _excelReaderExternal.ReadTableAsync(objectKey, sheetName);
            }
            finally
            {
                await DeleteObjectQuietlyAsync(objectKey);
            }

            var headers = CatalogHeaders(registration.CatalogType);
            if (table.Headers.Count < headers.Count || !headers.Select((h, i) => String.Equals(table.Headers[i], h, StringComparison.OrdinalIgnoreCase)).All(x => x))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogExcelInvalid,
                    String.Format(SubmissionConst.EXCEL_HEADER_INVALID_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, headers)));
            }

            var parseErrors = new List<string>();
            var rows = table.Rows.Where(r => r.Cells.Any(c => c.Length > 0))
                .Select(r => (RowNumber: r.SheetRowNumber, Item: ParseCatalogRow(registration.CatalogType, r, parseErrors)))
                .ToList();
            if (rows.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogExcelInvalid, SubmissionConst.EXCEL_EMPTY);
            }
            var newItems = BuildCatalogItems(registration, rows, ErrorCodes.SubmissionErrorCatalogExcelInvalid, parseErrors);
            SaveCatalog(registration, newItems);
            return newItems.Count;
        }

        // Tệp Excel mẫu trống đúng cột theo loại mục lục
        public ExportFileDto ExportCatalogTemplate(int catalogType)
        {
            _logger.LogInformation($"{nameof(ExportCatalogTemplate)} catalogType={catalogType}");
            if (!SubmissionConst.CATALOG_TYPE_NAMES.ContainsKey(catalogType))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid,
                    String.Format(SubmissionConst.VALUE_INVALID_FORMAT, SubmissionConst.LABEL_CATALOG_TYPE));
            }
            return _excelExternal.CreateTable(String.Format(SubmissionConst.CATALOG_TEMPLATE_FILE_NAME_FORMAT, SubmissionConst.CATALOG_TEMPLATE_SUFFIXES[catalogType]),
                SubmissionConst.CATALOG_SHEET_NAME, CatalogHeaders(catalogType), Array.Empty<IReadOnlyList<string>>());
        }

        // Mục lục đang có của một đăng ký trong phạm vi được xem, cột theo mẫu nhập + cột ý kiến của kho
        public ExportFileDto ExportCatalog(int registrationId)
        {
            _logger.LogInformation($"{nameof(ExportCatalog)} registrationId={registrationId}");
            var registration = VisibleRegistrations(FindCurrentAgencyId()).FirstOrDefault(r => r.Id == registrationId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            return BuildCatalogFile(registration);
        }

        // Dựng tệp mục lục, không xét phạm vi người xem: dùng chung cho xuất mục lục và hồ sơ quá trình (tác vụ nền không có người đăng nhập)
        public ExportFileDto BuildCatalogFile(SubmissionRegistration registration)
        {
            var items = _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == registration.Id).OrderBy(i => i.OrderNo).ToList();
            string Text(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? String.Empty;
            string Date(DateTime? value) => value?.ToString(SubmissionConst.CATALOG_EXPORT_DATE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty;
            var isDossier = registration.CatalogType == SubmissionConst.CATALOG_TYPE_DOSSIER;
            var rows = items.Select(i => (IReadOnlyList<string>)(isDossier
                ? [Text(i.OrderNo), i.Code, i.Title, Date(i.StartDate), Date(i.EndDate), Text(i.PageCount), i.AccessMode ?? String.Empty, i.Note ?? String.Empty, i.ReviewComment ?? String.Empty]
                : [Text(i.OrderNo), i.Code, i.Title, i.Source ?? String.Empty, Text(i.DocumentCount), i.Note ?? String.Empty, i.ReviewComment ?? String.Empty]));
            return _excelExternal.CreateTable(String.Format(SubmissionConst.CATALOG_EXPORT_FILE_NAME_FORMAT, registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture)),
                SubmissionConst.CATALOG_SHEET_NAME, [.. CatalogHeaders(registration.CatalogType), SubmissionConst.CATALOG_REVIEW_COMMENT_HEADER], rows);
        }

        // Tải văn bản đề nghị (TT05 Đ20.4a): chỉ PDF, tải lên kho tệp ngoài transaction, lưu xong mới xoá bản cũ
        public async Task UploadRequestLetter(int registrationId, UploadRequestLetterDto dto)
        {
            _logger.LogInformation($"{nameof(UploadRequestLetter)} registrationId={registrationId}, fileName={dto.File?.FileName}, size={dto.File?.Length}");
            var registration = GetEditableRegistration(registrationId);
            var fileName = dto.File == null ? String.Empty : Path.GetFileName(dto.File.FileName);
            if (dto.File == null || dto.File.Length == 0 || dto.File.Length > ArchiveConst.MAX_UPLOAD_BYTES
                || !String.Equals(Path.GetExtension(fileName), ArchiveConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase)
                || !await HasPdfSignatureAsync(dto.File.OpenReadStream()))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRequestLetterNotPdf);
            }
            if (fileName.Length > SubmissionConst.FILE_NAME_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid,
                    String.Format(SubmissionConst.TEXT_TOO_LONG_FORMAT, fileName, SubmissionConst.FILE_NAME_MAX_LENGTH));
            }

            var objectKey = String.Format(SubmissionConst.REQUEST_LETTER_OBJECT_KEY_FORMAT, registrationId, Guid.NewGuid().ToString("N"));
            await using (var content = dto.File.OpenReadStream())
            {
                await _fileStorageExternal.UploadPrivateAsync(content, objectKey, ArchiveConst.PDF_MIME_TYPE);
            }
            var oldObjectKey = registration.RequestLetterObjectKey;
            registration.RequestLetterObjectKey = objectKey;
            registration.RequestLetterFileName = fileName;
            registration.ModifiedBy = getCurrentUserId();
            registration.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_REQUEST_LETTER_FORMAT, DisplayName(registration)), new { RequestLetterObjectKey = oldObjectKey },
                new { registration.RequestLetterObjectKey, registration.RequestLetterFileName });
            try
            {
                _khoDbContext.SaveChanges();
            }
            catch
            {
                await DeleteObjectQuietlyAsync(objectKey);
                throw;
            }
            if (oldObjectKey != null)
            {
                await DeleteObjectQuietlyAsync(oldObjectKey);
            }
        }

        // Gửi đăng ký: lần đầu cấp mã yêu cầu, số lần nộp, hạn trả lời; gửi lại sau Cần sửa giữ mã và hạn
        public async Task<SubmitRegistrationResultDto> SubmitRegistration(int id)
        {
            _logger.LogInformation($"{nameof(SubmitRegistration)} id={id}");
            var currentUserId = getCurrentUserId();
            var agency = GetActiveAgencyOfCurrentUser();
            SubmissionRegistration registration;
            string? warning;
            // Lý do transaction: khoá cấp STT trong năm và số lần nộp, hai cơ quan gửi cùng lúc không trùng số
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                _khoDbContext.Database.ExecuteSqlRaw("EXEC sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', @LockOwner = 'Transaction'",
                    SubmissionConst.SUBMIT_LOCK_RESOURCE);
                registration = _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == id && r.AgencyId == agency.Id)
                    ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
                if (!SubmissionConst.REGISTRATION_EDITABLE_STATUSES.Contains(registration.Status))
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotEditable);
                }
                CheckReadyToSubmit(registration);

                var now = GetVietnamTime();
                var fromStatus = registration.Status;
                string? historyNote = null;
                if (registration.Code == null)
                {
                    var year = now.Year;
                    registration.Year = year;
                    registration.YearSequence = _khoDbContext.SubmissionRegistrations.IgnoreQueryFilters().Count(r => r.Year == year && r.Code != null) + 1;
                    registration.SubmissionNo = FindNextSubmissionNo(agency.Id);
                    registration.Code = BuildCode(registration.YearSequence.Value, registration.SubmissionSymbol, agency.ShortName, registration.SubmissionNo.Value, year);
                    registration.FirstSubmittedDate = now;
                    registration.ResponseDeadline = _workingDayService.AddWorkingDays(now.Date,
                        (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_REGISTER_CONFIRM) ?? 0));
                    historyNote = String.Format(SubmissionConst.HISTORY_CODE_ISSUED_FORMAT, registration.Code);
                }
                // Tính lại ở mỗi lần gửi vì năm nộp vào lưu trữ hiện hành sửa được khi Cần sửa; mốc vẫn là lần gửi đầu
                warning = BuildLateWarning(registration.CurrentArchiveYear, registration.FirstSubmittedDate!.Value);
                registration.LateRegistration = warning != null;
                registration.Status = SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM;
                registration.ModifiedBy = currentUserId;
                registration.ModifiedDate = now;
                AddHistory(registration.Id, fromStatus, registration.Status, historyNote);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(SubmissionConst.AUDIT_SUBMIT_FORMAT, registration.Code), new { Status = fromStatus },
                    new { registration.Status, registration.Code, registration.SubmissionNo, registration.ResponseDeadline, registration.LateRegistration });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_SUBMISSION_REGISTRATION_SUBMITTED,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = FindReviewerUserIds(),
                IncludeAdmins = true,
                ActorUserId = currentUserId,
                ExcludeActor = true,
                SubjectName = registration.Code,
                ErrorMessage = agency.Name,
            });
            return new SubmitRegistrationResultDto { Code = registration.Code!, Warning = warning };
        }

        // Ý kiến của kho trên một dòng mục lục (TT05 Đ21.1b); để trống là xoá ý kiến
        public void CommentCatalogItem(int itemId, CommentCatalogItemDto dto)
        {
            _logger.LogInformation($"{nameof(CommentCatalogItem)} itemId={itemId}");
            var item = _khoDbContext.SubmissionCatalogItems.FirstOrDefault(i => i.Id == itemId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogItemNotFound);
            var registration = GetWaitingRegistration(item.RegistrationId);
            var comment = Normalize(dto.Comment);
            CheckTextLengths((comment, SubmissionConst.REVIEW_COMMENT_MAX_LENGTH, SubmissionConst.LABEL_COMMENT));
            var oldComment = item.ReviewComment;
            item.ReviewComment = comment;
            item.ModifiedBy = getCurrentUserId();
            item.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_REVIEW, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_COMMENT_FORMAT, item.OrderNo, registration.Code), new { ReviewComment = oldComment }, new { item.ReviewComment });
            _khoDbContext.SaveChanges();
        }

        // Trả lại để sửa mục lục: phải có ý kiến trên ít nhất một dòng hoặc ý kiến chung
        public async Task ReturnRegistration(int id, ReturnRegistrationDto dto)
        {
            _logger.LogInformation($"{nameof(ReturnRegistration)} id={id}");
            var registration = GetWaitingRegistration(id);
            var note = Normalize(dto.Note);
            CheckTextLengths((note, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.LABEL_REVIEW_NOTE));
            if (note == null && !_khoDbContext.SubmissionCatalogItems.Any(i => i.RegistrationId == id && i.ReviewComment != null && i.ReviewComment != String.Empty))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorReturnCommentRequired);
            }
            registration.ReviewNote = note;
            ChangeReviewStatus(registration, SubmissionConst.REGISTRATION_STATUS_NEED_REVISION, note,
                String.Format(SubmissionConst.AUDIT_RETURN_FORMAT, registration.Code), new { registration.ReviewNote });
            await NotifyAgencyAsync(registration, NotificationConst.TYPE_SUBMISSION_REGISTRATION_RETURNED, note);
        }

        // Đồng ý (TT05 Đ21.2): ghi nội dung thống nhất, gắn phông Mở đúng cơ quan; mục lục khoá từ đây
        public async Task AgreeRegistration(int id, AgreeRegistrationDto dto)
        {
            _logger.LogInformation($"{nameof(AgreeRegistration)} id={id}, dto={JsonSerializer.Serialize(dto)}");
            var registration = GetWaitingRegistration(id);
            if (dto.FondsId == null || !IsOpenFondsOfAgency(dto.FondsId.Value, registration.AgencyId))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorFondsInvalid);
            }
            var requirement = Normalize(dto.AgreedRequirement);
            var method = Normalize(dto.AgreedMethod);
            var missing = new List<string>();
            if (requirement == null) missing.Add(SubmissionConst.LABEL_AGREED_REQUIREMENT);
            if (method == null) missing.Add(SubmissionConst.LABEL_AGREED_METHOD);
            if (dto.AgreedFromDate == null || dto.AgreedToDate == null) missing.Add(SubmissionConst.LABEL_AGREED_TIME);
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationMissingFields,
                    String.Format(SubmissionConst.MISSING_FIELDS_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, missing)));
            }
            CheckTextLengths((requirement, SubmissionConst.AGREED_TEXT_MAX_LENGTH, SubmissionConst.LABEL_AGREED_REQUIREMENT),
                (method, SubmissionConst.AGREED_TEXT_MAX_LENGTH, SubmissionConst.LABEL_AGREED_METHOD));
            if (dto.AgreedFromDate!.Value.Date > dto.AgreedToDate!.Value.Date)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid, SubmissionConst.AGREED_TIME_ORDER);
            }

            registration.FondsId = dto.FondsId;
            registration.AgreedRequirement = requirement;
            registration.AgreedMethod = method;
            registration.AgreedFromDate = dto.AgreedFromDate.Value.Date;
            registration.AgreedToDate = dto.AgreedToDate.Value.Date;
            ChangeReviewStatus(registration, SubmissionConst.REGISTRATION_STATUS_AGREED, null,
                String.Format(SubmissionConst.AUDIT_AGREE_FORMAT, registration.Code),
                new { registration.FondsId, registration.AgreedRequirement, registration.AgreedMethod, registration.AgreedFromDate, registration.AgreedToDate });
            await NotifyAgencyAsync(registration, NotificationConst.TYPE_SUBMISSION_REGISTRATION_AGREED, requirement);
        }

        // Từ chối (TT05 Đ21.3): một trong bốn lý do; c bắt buộc phương án và kế hoạch thu, d bắt buộc lý do
        public async Task RejectRegistration(int id, RejectRegistrationDto dto)
        {
            _logger.LogInformation($"{nameof(RejectRegistration)} id={id}, dto={JsonSerializer.Serialize(dto)}");
            var registration = GetWaitingRegistration(id);
            var note = Normalize(dto.Note);
            if (dto.Reason == null || !SubmissionConst.REJECT_REASON_NAMES.ContainsKey(dto.Reason.Value)
                || (SubmissionConst.REJECT_REASONS_NOTE_REQUIRED.Contains(dto.Reason.Value) && note == null))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRejectReasonRequired);
            }
            CheckTextLengths((note, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.LABEL_REJECT_NOTE));

            registration.RejectReason = dto.Reason;
            registration.RejectNote = note;
            var reasonName = SubmissionConst.REJECT_REASON_NAMES[dto.Reason.Value];
            var historyNote = String.Format(SubmissionConst.HISTORY_REJECT_FORMAT, reasonName,
                note == null ? String.Empty : SubmissionConst.HISTORY_REJECT_NOTE_SEPARATOR + note);
            ChangeReviewStatus(registration, SubmissionConst.REGISTRATION_STATUS_REJECTED, historyNote,
                String.Format(SubmissionConst.AUDIT_REJECT_FORMAT, registration.Code), new { registration.RejectReason, registration.RejectNote });
            await NotifyAgencyAsync(registration, NotificationConst.TYPE_SUBMISSION_REGISTRATION_REJECTED, historyNote);
        }

        // Phông Mở có cơ quan hình thành là cơ quan của người đang đăng nhập; SuperAdmin không thuộc cơ quan nào thì danh sách rỗng
        public List<RegistrationFondsDto> FindFondsForRegistration()
        {
            _logger.LogInformation($"{nameof(FindFondsForRegistration)}");
            var agencyId = FindCurrentAgencyId();
            if (agencyId == null && _permissionService.IsSuperAdmin(getCurrentUserId()))
            {
                return [];
            }
            return OpenFondsOfAgency(agencyId ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorAgencyNotActive));
        }

        // Phông Mở của cơ quan của một đăng ký, để viên chức gắn khi Đồng ý
        public List<RegistrationFondsDto> FindFondsForReview(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindFondsForReview)} registrationId={registrationId}");
            var registration = VisibleRegistrations(FindCurrentAgencyId()).FirstOrDefault(r => r.Id == registrationId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            return OpenFondsOfAgency(registration.AgencyId);
        }

        // Cơ quan của tài khoản đang đăng nhập (màn lập đăng ký hiện b, c); SuperAdmin không thuộc cơ quan nào thì null để vẫn mở được màn
        public RegistrationAgencyDto? FindCurrentAgency()
        {
            _logger.LogInformation($"{nameof(FindCurrentAgency)}");
            if (FindCurrentAgencyId() == null && _permissionService.IsSuperAdmin(getCurrentUserId()))
            {
                return null;
            }
            var agency = GetActiveAgencyOfCurrentUser();
            return new RegistrationAgencyDto { Id = agency.Id, Code = agency.Code, Name = agency.Name, ShortName = agency.ShortName };
        }

        // Danh sách cơ quan cho bộ lọc của viên chức
        public List<RegistrationAgencyOptionDto> FindAgencyOptions()
        {
            _logger.LogInformation($"{nameof(FindAgencyOptions)}");
            return _khoDbContext.Agencies.OrderBy(a => a.Name).Select(a => new RegistrationAgencyOptionDto { Id = a.Id, Name = a.Name }).ToList();
        }

        // Xoá mềm đăng ký Nháp của cơ quan mình; đã gửi thì không huỷ được (TT05 không có bước huỷ đăng ký)
        public async Task DeleteRegistration(int id)
        {
            _logger.LogInformation($"{nameof(DeleteRegistration)} id={id}");
            var registration = GetEditableRegistration(id);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_DRAFT)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotEditable);
            }
            var agencyName = _khoDbContext.Agencies.Where(a => a.Id == registration.AgencyId).Select(a => a.Name).First();
            registration.Deleted = true;
            foreach (var item in _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == id).ToList())
            {
                item.Deleted = true;
            }
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_UPDATE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(SubmissionConst.AUDIT_DELETE_FORMAT, agencyName), new { registration.Id, registration.AgencyId }, null);
            _khoDbContext.SaveChanges();
            if (registration.RequestLetterObjectKey != null)
            {
                await DeleteObjectQuietlyAsync(registration.RequestLetterObjectKey);
            }
        }

        // Biên bản thu nộp trực tiếp (TT05 Đ22.2đ): phần tự điền từ đăng ký, mục lục, gói Hợp lệ và phần viên chức đã lưu
        public FindHandoverDto FindHandover(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindHandover)} registrationId={registrationId}");
            var registration = GetDirectRegistration(registrationId);
            var result = BuildHandoverAuto(registration);
            result.Saved = ReadHandover(registration);
            return result;
        }

        // Lưu phần viên chức nhập của biên bản khi đăng ký Trực tiếp đã có gói Hợp lệ; thiếu ô bắt buộc thì từ chối, nêu tên ô
        public void SaveHandover(int registrationId, SaveHandoverDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SaveHandover)} registrationId={registrationId}, dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var registration = GetDirectRegistration(registrationId);
            if (!BuildHandoverAuto(registration).HasPassedPackage)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorHandoverNoPackage);
            }
            var handover = new SaveHandoverDto
            {
                SymbolNo = Normalize(dto.SymbolNo),
                PlaceName = Normalize(dto.PlaceName),
                HandoverTime = dto.HandoverTime,
                DeviceCount = dto.DeviceCount,
                DeviceDescription = Normalize(dto.DeviceDescription),
                DeliveredBy = Normalize(dto.DeliveredBy),
                ReceivedBy = Normalize(dto.ReceivedBy),
                Note = Normalize(dto.Note),
            };
            CheckHandoverComplete(handover);
            if (handover.DeviceCount < 1 || handover.DeviceCount > SubmissionConst.HANDOVER_DEVICE_COUNT_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid);
            }
            CheckTextLengths(
                (handover.SymbolNo, SubmissionConst.HANDOVER_SHORT_TEXT_MAX_LENGTH, SubmissionConst.HANDOVER_FIELD_SYMBOL),
                (handover.PlaceName, SubmissionConst.HANDOVER_SHORT_TEXT_MAX_LENGTH, SubmissionConst.HANDOVER_FIELD_PLACE),
                (handover.DeliveredBy, SubmissionConst.HANDOVER_SHORT_TEXT_MAX_LENGTH, SubmissionConst.HANDOVER_FIELD_DELIVERED_BY),
                (handover.ReceivedBy, SubmissionConst.HANDOVER_SHORT_TEXT_MAX_LENGTH, SubmissionConst.HANDOVER_FIELD_RECEIVED_BY),
                (handover.DeviceDescription, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.HANDOVER_FIELD_DEVICE_DESCRIPTION),
                (handover.Note, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.HANDOVER_FIELD_NOTE));
            var oldJson = registration.HandoverJson;
            registration.HandoverJson = JsonSerializer.Serialize(handover);
            registration.ModifiedBy = currentUserId;
            registration.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_HANDOVER, oldJson == null ? AuditLogConstants.ACTION_TYPE_CREATE : AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_HANDOVER_FORMAT, DisplayName(registration)),
                oldJson == null ? null : JsonSerializer.Deserialize<SaveHandoverDto>(oldJson), handover);
            _khoDbContext.SaveChanges();
        }

        // Dựng PDF Biên bản thu nộp từ mẫu BB_NHANGOI hiện hành mỗi lần tải, không lưu tệp; ngày lập là ngày tải
        public ExportFileDto ExportHandoverReport(int registrationId)
        {
            _logger.LogInformation($"{nameof(ExportHandoverReport)} registrationId={registrationId}");
            var registration = GetDirectRegistration(registrationId);
            var auto = BuildHandoverAuto(registration);
            if (!auto.HasPassedPackage)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorHandoverNoPackage);
            }
            var handover = ReadHandover(registration) ?? new SaveHandoverDto();
            CheckHandoverComplete(handover);
            var data = new Dictionary<string, object?>
            {
                [FormTemplateConst.FIELD_SO_KY_HIEU] = handover.SymbolNo,
                [FormTemplateConst.FIELD_DIA_DANH] = handover.PlaceName,
                [FormTemplateConst.FIELD_NGAY_LAP] = GetVietnamTime().Date,
                ["MaDangKy"] = auto.RegistrationCode,
                ["MaCoQuanNop"] = auto.AgencyCode,
                ["TenCoQuanNop"] = auto.AgencyName,
                ["SoLanNop"] = auto.SubmissionNo?.ToString(SubmissionConst.HANDOVER_SUBMISSION_NO_FORMAT, CultureInfo.InvariantCulture),
                ["TongSoTheoDangKy"] = auto.CatalogCount.ToString(CultureInfo.InvariantCulture),
                ["TongSoGiaoNhan"] = auto.ReceivedCount.ToString(CultureInfo.InvariantCulture),
                ["TongDungLuong"] = auto.TotalSizeText,
                ["TongSoThietBi"] = handover.DeviceCount?.ToString(CultureInfo.InvariantCulture),
                ["MoTaThietBi"] = handover.DeviceDescription,
                ["ThoiGianGiaoNhan"] = handover.HandoverTime?.ToString(SubmissionConst.HANDOVER_TIME_FORMAT, CultureInfo.InvariantCulture),
                ["NguoiGiao"] = handover.DeliveredBy,
                ["NguoiNhan"] = handover.ReceivedBy,
                ["GhiChu"] = String.IsNullOrWhiteSpace(handover.Note) ? SubmissionConst.HANDOVER_NOTE_EMPTY : handover.Note,
            };
            return new ExportFileDto
            {
                FileName = String.Format(SubmissionConst.HANDOVER_FILE_NAME_FORMAT, registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture)),
                ContentType = FormPdfConst.DOCX_CONTENT_TYPE,
                Content = _formTemplateService.RenderDocx(FormTemplateConst.CODE_BB_NHANGOI, data),
            };
        }

        private int? FindCurrentAgencyId()
        {
            var currentUserId = getCurrentUserId();
            return _khoDbContext.AgencyUsers.Where(au => au.UserId == currentUserId).Select(au => (int?)au.AgencyId).FirstOrDefault();
        }

        // Chỉ tài khoản thuộc cơ quan nộp Đang hoạt động được ghi
        private Agency GetActiveAgencyOfCurrentUser()
        {
            var agencyId = FindCurrentAgencyId();
            var agency = agencyId == null ? null : _khoDbContext.Agencies.FirstOrDefault(a => a.Id == agencyId);
            if (agency == null || agency.Status != AgencyConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorAgencyNotActive);
            }
            return agency;
        }

        // Cơ quan nộp thấy mọi đăng ký của cơ quan mình; SuperAdmin thấy mọi đăng ký; viên chức thấy mọi đăng ký trừ Nháp
        private IQueryable<SubmissionRegistration> VisibleRegistrations(int? currentAgencyId)
        {
            if (currentAgencyId != null)
            {
                return _khoDbContext.SubmissionRegistrations.Where(r => r.AgencyId == currentAgencyId);
            }
            if (_permissionService.IsSuperAdmin(getCurrentUserId()))
            {
                return _khoDbContext.SubmissionRegistrations;
            }
            if (_permissionService.HasAnyPermission(getCurrentUserId(), ViewPermissions))
            {
                return _khoDbContext.SubmissionRegistrations.Where(r => r.Status != SubmissionConst.REGISTRATION_STATUS_DRAFT);
            }
            return _khoDbContext.SubmissionRegistrations.Where(r => false);
        }

        // Đăng ký viên chức xem được và có cách thức nộp Trực tiếp
        private SubmissionRegistration GetDirectRegistration(int id)
        {
            var registration = VisibleRegistrations(FindCurrentAgencyId()).FirstOrDefault(r => r.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (registration.SubmitMethod != SubmissionConst.SUBMIT_METHOD_DIRECT)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorHandoverDirectOnly);
            }
            return registration;
        }

        // Phần tự điền: số dòng mục lục, số hồ sơ Chờ duyệt của đăng ký, tổng dung lượng các gói Hợp lệ
        private FindHandoverDto BuildHandoverAuto(SubmissionRegistration registration)
        {
            var agency = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => new { a.Code, a.Name }).First();
            var accessionId = _khoDbContext.Accessions.Where(a => a.RegistrationId == registration.Id).Select(a => (int?)a.Id).FirstOrDefault();
            var passedSizes = _khoDbContext.AccessionPackages
                .Where(p => p.AccessionId == accessionId && p.Status == AccessionConst.PACKAGE_PASSED).Select(p => p.Size).ToList();
            var totalSize = passedSizes.Sum();
            var culture = CultureInfo.GetCultureInfo(SubmissionConst.HANDOVER_CULTURE);
            return new FindHandoverDto
            {
                RegistrationCode = registration.Code,
                AgencyCode = agency.Code,
                AgencyName = agency.Name,
                SubmissionNo = registration.SubmissionNo,
                CatalogCount = _khoDbContext.SubmissionCatalogItems.Count(i => i.RegistrationId == registration.Id),
                ReceivedCount = _khoDbContext.ArchiveDossiers.Count(d => d.AccessionId == accessionId && d.Status == ArchiveConst.STATUS_PENDING_APPROVAL),
                TotalSize = totalSize,
                TotalSizeText = totalSize >= SubmissionConst.BYTES_PER_GB
                    ? String.Format(culture, SubmissionConst.HANDOVER_SIZE_GB_FORMAT, (double)totalSize / SubmissionConst.BYTES_PER_GB)
                    : totalSize >= SubmissionConst.BYTES_PER_MB
                        ? String.Format(culture, SubmissionConst.HANDOVER_SIZE_MB_FORMAT, (double)totalSize / SubmissionConst.BYTES_PER_MB)
                        : String.Format(culture, SubmissionConst.HANDOVER_SIZE_KB_FORMAT, (double)totalSize / SubmissionConst.BYTES_PER_KB),
                HasPassedPackage = passedSizes.Count > 0,
            };
        }

        private static SaveHandoverDto? ReadHandover(SubmissionRegistration registration)
        {
            return String.IsNullOrEmpty(registration.HandoverJson) ? null : JsonSerializer.Deserialize<SaveHandoverDto>(registration.HandoverJson);
        }

        // Ô viên chức bắt buộc nhập (dấu * ở hộp Biên bản thu nộp); Ghi chú không bắt buộc
        private static void CheckHandoverComplete(SaveHandoverDto handover)
        {
            var missing = new List<string>();
            if (handover.SymbolNo == null) missing.Add(SubmissionConst.HANDOVER_FIELD_SYMBOL);
            if (handover.PlaceName == null) missing.Add(SubmissionConst.HANDOVER_FIELD_PLACE);
            if (handover.HandoverTime == null) missing.Add(SubmissionConst.HANDOVER_FIELD_TIME);
            if (handover.DeviceCount == null) missing.Add(SubmissionConst.HANDOVER_FIELD_DEVICE_COUNT);
            if (handover.DeviceDescription == null) missing.Add(SubmissionConst.HANDOVER_FIELD_DEVICE_DESCRIPTION);
            if (handover.DeliveredBy == null) missing.Add(SubmissionConst.HANDOVER_FIELD_DELIVERED_BY);
            if (handover.ReceivedBy == null) missing.Add(SubmissionConst.HANDOVER_FIELD_RECEIVED_BY);
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationMissingFields,
                    String.Format(SubmissionConst.MISSING_FIELDS_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, missing)));
            }
        }

        private SubmissionRegistration GetEditableRegistration(int id)
        {
            var agency = GetActiveAgencyOfCurrentUser();
            var registration = _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == id && r.AgencyId == agency.Id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (!SubmissionConst.REGISTRATION_EDITABLE_STATUSES.Contains(registration.Status))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotEditable);
            }
            return registration;
        }

        // Xét chỉ khi Chờ xác nhận; viên chức không thấy Nháp nên Nháp báo như không có
        private SubmissionRegistration GetWaitingRegistration(int id)
        {
            var registration = VisibleRegistrations(FindCurrentAgencyId()).FirstOrDefault(r => r.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotWaiting);
            }
            return registration;
        }

        private void ChangeReviewStatus(SubmissionRegistration registration, int toStatus, string? historyNote, string auditContent, object newData)
        {
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var fromStatus = registration.Status;
            registration.Status = toStatus;
            registration.ReviewedBy = currentUserId;
            registration.ReviewedDate = now;
            registration.ModifiedBy = currentUserId;
            registration.ModifiedDate = now;
            AddHistory(registration.Id, fromStatus, toStatus, historyNote);
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_REVIEW, AuditLogConstants.ACTION_TYPE_UPDATE, auditContent,
                new { Status = fromStatus }, new { Status = toStatus, Data = newData });
            _khoDbContext.SaveChanges();
        }

        private void AddHistory(int registrationId, int? fromStatus, int toStatus, string? note)
        {
            _khoDbContext.SubmissionStatusHistories.Add(new SubmissionStatusHistory
            {
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registrationId,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                Note = note,
                CreatedBy = getCurrentUserId(),
                CreatedDate = GetVietnamTime(),
            });
        }

        // Gán thông tin đăng ký từ form; nháp bắt buộc loại mục lục + năm nộp vào lưu trữ hiện hành, ô khác kiểm khi Gửi
        private void ApplyRegistrationValues(SubmissionRegistration registration, SaveRegistrationDto dto, bool hasCatalogItems)
        {
            var missing = new List<string>();
            if (dto.CatalogType == null) missing.Add(SubmissionConst.LABEL_CATALOG_TYPE);
            if (dto.CurrentArchiveYear == null) missing.Add(SubmissionConst.LABEL_CURRENT_ARCHIVE_YEAR);
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationMissingFields,
                    String.Format(SubmissionConst.MISSING_FIELDS_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, missing)));
            }

            var invalid = new List<string>();
            if (!SubmissionConst.CATALOG_TYPE_NAMES.ContainsKey(dto.CatalogType!.Value)) invalid.Add(SubmissionConst.LABEL_CATALOG_TYPE);
            // Năm đã nộp vào lưu trữ hiện hành nên không ở tương lai
            if (dto.CurrentArchiveYear < SubmissionConst.YEAR_MIN || dto.CurrentArchiveYear > GetVietnamTime().Year) invalid.Add(SubmissionConst.LABEL_CURRENT_ARCHIVE_YEAR);
            if (dto.PaperStatus != null && !SubmissionConst.PAPER_STATUS_NAMES.ContainsKey(dto.PaperStatus.Value)) invalid.Add(SubmissionConst.FIELD_PAPER_STATUS);
            if (dto.SubmitMethod != null && !SubmissionConst.SUBMIT_METHOD_NAMES.ContainsKey(dto.SubmitMethod.Value)) invalid.Add(SubmissionConst.FIELD_SUBMIT_METHOD);
            if (dto.ClassificationType != null && !FondsConst.CLASSIFICATION_TYPE_NAMES.ContainsKey(dto.ClassificationType.Value)) invalid.Add(SubmissionConst.FIELD_CLASSIFICATION);
            if (dto.TotalSize != null && (dto.TotalSize < 0 || dto.TotalSize >= SubmissionConst.TOTAL_SIZE_UPPER_BOUND)) invalid.Add(SubmissionConst.LABEL_TOTAL_SIZE);
            if (invalid.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid,
                    String.Join(SubmissionConst.EXCEL_ERROR_SEPARATOR, invalid.Select(label => String.Format(SubmissionConst.VALUE_INVALID_FORMAT, label))));
            }

            var symbol = Normalize(dto.SubmissionSymbol);
            var proposedFondsName = Normalize(dto.ProposedFondsName);
            var paperNote = Normalize(dto.PaperNote);
            var contentSummary = Normalize(dto.ContentSummary);
            var contactName = Normalize(dto.ContactName);
            var contactTitle = Normalize(dto.ContactTitle);
            var contactPhone = Normalize(dto.ContactPhone);
            var contactEmail = Normalize(dto.ContactEmail);
            var specialNote = Normalize(dto.SpecialNote);
            var digitizationProject = Normalize(dto.DigitizationProject);
            CheckTextLengths(
                (symbol, SubmissionConst.SUBMISSION_SYMBOL_MAX_LENGTH, SubmissionConst.LABEL_SUBMISSION_SYMBOL),
                (proposedFondsName, SubmissionConst.PROPOSED_FONDS_NAME_MAX_LENGTH, SubmissionConst.LABEL_PROPOSED_FONDS_NAME),
                (paperNote, SubmissionConst.PAPER_NOTE_MAX_LENGTH, SubmissionConst.LABEL_PAPER_NOTE),
                (contentSummary, SubmissionConst.CONTENT_SUMMARY_MAX_LENGTH, SubmissionConst.FIELD_CONTENT_SUMMARY),
                (contactName, SubmissionConst.CONTACT_NAME_MAX_LENGTH, SubmissionConst.FIELD_CONTACT_NAME),
                (contactTitle, SubmissionConst.CONTACT_TITLE_MAX_LENGTH, SubmissionConst.FIELD_CONTACT_TITLE),
                (contactPhone, SubmissionConst.CONTACT_PHONE_MAX_LENGTH, SubmissionConst.FIELD_CONTACT_PHONE),
                (contactEmail, SubmissionConst.CONTACT_EMAIL_MAX_LENGTH, SubmissionConst.FIELD_CONTACT_EMAIL),
                (specialNote, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.LABEL_SPECIAL_NOTE),
                (digitizationProject, SubmissionConst.DIGITIZATION_PROJECT_MAX_LENGTH, SubmissionConst.LABEL_DIGITIZATION_PROJECT));
            if (dto.FondsId != null && !IsOpenFondsOfAgency(dto.FondsId.Value, registration.AgencyId))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorFondsInvalid);
            }
            if (hasCatalogItems && dto.CatalogType != registration.CatalogType)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid, SubmissionConst.CHANGE_CATALOG_TYPE_HAS_ITEMS);
            }

            // Mã yêu cầu đã cấp thì giữ nguyên, nên ký hiệu nộp ghép trong mã cũng giữ
            if (registration.Code == null)
            {
                registration.SubmissionSymbol = symbol;
            }
            registration.FondsId = dto.FondsId;
            registration.ProposedFondsName = proposedFondsName;
            registration.PaperStatus = dto.PaperStatus;
            registration.PaperNote = paperNote;
            registration.ContentSummary = contentSummary ?? String.Empty;
            registration.TotalSize = dto.TotalSize;
            registration.CatalogType = dto.CatalogType.Value;
            registration.ExpectedSubmitDate = dto.ExpectedSubmitDate?.Date;
            registration.SubmitMethod = dto.SubmitMethod;
            registration.ContactName = contactName;
            registration.ContactTitle = contactTitle;
            registration.ContactPhone = contactPhone;
            registration.ContactEmail = contactEmail;
            registration.SpecialNote = specialNote;
            registration.ClassificationType = dto.ClassificationType;
            registration.CurrentArchiveYear = dto.CurrentArchiveYear!.Value;
            registration.DigitizationProject = digitizationProject;
        }

        // Gửi được khi đủ ô bắt buộc, có mục lục và văn bản đề nghị, phông đã chọn vẫn Mở đúng cơ quan
        private void CheckReadyToSubmit(SubmissionRegistration registration)
        {
            var missing = new List<string>();
            if (registration.FondsId == null && registration.ProposedFondsName == null) missing.Add(SubmissionConst.FIELD_FONDS);
            if (registration.ClassificationType == null) missing.Add(SubmissionConst.FIELD_CLASSIFICATION);
            if (registration.PaperStatus == null) missing.Add(SubmissionConst.FIELD_PAPER_STATUS);
            if (registration.ContentSummary.Length == 0) missing.Add(SubmissionConst.FIELD_CONTENT_SUMMARY);
            if (registration.TotalSize == null) missing.Add(SubmissionConst.FIELD_TOTAL_SIZE);
            if (registration.ExpectedSubmitDate == null) missing.Add(SubmissionConst.FIELD_EXPECTED_SUBMIT_DATE);
            if (registration.SubmitMethod == null) missing.Add(SubmissionConst.FIELD_SUBMIT_METHOD);
            if (registration.ContactName == null) missing.Add(SubmissionConst.FIELD_CONTACT_NAME);
            if (registration.ContactTitle == null) missing.Add(SubmissionConst.FIELD_CONTACT_TITLE);
            if (registration.ContactPhone == null) missing.Add(SubmissionConst.FIELD_CONTACT_PHONE);
            if (registration.ContactEmail == null) missing.Add(SubmissionConst.FIELD_CONTACT_EMAIL);
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationMissingFields,
                    String.Format(SubmissionConst.MISSING_FIELDS_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, missing)));
            }
            if (registration.RequestLetterObjectKey == null || !_khoDbContext.SubmissionCatalogItems.Any(i => i.RegistrationId == registration.Id))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogOrLetterMissing);
            }
            if (registration.FondsId != null && !IsOpenFondsOfAgency(registration.FondsId.Value, registration.AgencyId))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorFondsInvalid);
            }
        }

        // Số lần nộp = lớn nhất của (số lần nạp đã cấp của cơ quan, số lần nộp đã giữ của đăng ký chưa Từ chối) + 1
        private int FindNextSubmissionNo(int agencyId)
        {
            var maxAccessionNo = _khoDbContext.Accessions.IgnoreQueryFilters().Where(a => a.AgencyId == agencyId).Max(a => a.AccessionNo) ?? 0;
            var maxRegistrationNo = _khoDbContext.SubmissionRegistrations
                .Where(r => r.AgencyId == agencyId && r.Status != SubmissionConst.REGISTRATION_STATUS_REJECTED)
                .Max(r => r.SubmissionNo) ?? 0;
            return Math.Max(maxAccessionNo, maxRegistrationNo) + 1;
        }

        // Mã yêu cầu theo TT05 Đ20.3a: NL.<ký hiệu cơ quan>.<năm>.<STT>.<số lần nộp>.<ký hiệu nộp>, ký hiệu nộp trống thì bỏ khúc cuối
        private static string BuildCode(int yearSequence, string? submissionSymbol, string agencyShortName, int submissionNo, int year)
        {
            var parts = new List<string>
            {
                SubmissionConst.CODE_PREFIX,
                agencyShortName,
                year.ToString(CultureInfo.InvariantCulture),
                yearSequence.ToString(SubmissionConst.CODE_NUMBER_FORMAT, CultureInfo.InvariantCulture),
                submissionNo.ToString(SubmissionConst.CODE_NUMBER_FORMAT, CultureInfo.InvariantCulture),
            };
            if (!String.IsNullOrEmpty(submissionSymbol))
            {
                parts.Add(submissionSymbol);
            }
            return String.Join(SubmissionConst.CODE_SEPARATOR, parts);
        }

        // Hạn nộp vào lưu trữ lịch sử = 31/12 của (năm nộp vào lưu trữ hiện hành + số năm quy tắc); quá hoặc còn dưới số tháng cảnh báo thì trả câu cảnh báo
        private string? BuildLateWarning(int currentArchiveYear, DateTime at)
        {
            var years = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_HISTORICAL_DEADLINE_YEARS) ?? 0);
            var months = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_DEADLINE_WARNING) ?? 0);
            var deadline = new DateTime(currentArchiveYear + years, SubmissionConst.DEADLINE_MONTH, SubmissionConst.DEADLINE_DAY);
            string state;
            if (at.Date > deadline)
            {
                state = SubmissionConst.LATE_WARNING_OVERDUE;
            }
            else if (at.Date.AddMonths(months) > deadline)
            {
                state = String.Format(SubmissionConst.LATE_WARNING_NEAR_FORMAT, months);
            }
            else
            {
                return null;
            }
            return String.Format(SubmissionConst.LATE_WARNING_FORMAT, currentArchiveYear, years,
                deadline.ToString(SubmissionConst.DATE_FORMAT, CultureInfo.InvariantCulture), state);
        }

        private bool IsOpenFondsOfAgency(int fondsId, int agencyId)
        {
            return _khoDbContext.Fonds.Any(f => f.Id == fondsId && f.AgencyId == agencyId && f.Status == FondsConst.STATUS_OPEN);
        }

        private List<RegistrationFondsDto> OpenFondsOfAgency(int agencyId)
        {
            return _khoDbContext.Fonds.Where(f => f.AgencyId == agencyId && f.Status == FondsConst.STATUS_OPEN).OrderBy(f => f.Code)
                .Select(f => new RegistrationFondsDto { Id = f.Id, Code = f.Code, Name = f.Name, ClassificationType = f.ClassificationType })
                .ToList();
        }

        private static IReadOnlyList<string> CatalogHeaders(int catalogType)
        {
            return catalogType == SubmissionConst.CATALOG_TYPE_DOSSIER ? SubmissionConst.CATALOG_DOSSIER_HEADERS : SubmissionConst.CATALOG_DOCUMENT_HEADERS;
        }

        // Đọc một dòng Excel theo thứ tự cột của mẫu (cột 1 Số thứ tự chỉ để người nhập dễ đọc, thứ tự lưu theo dòng)
        private static SaveCatalogItemDto ParseCatalogRow(int catalogType, SheetRow row, List<string> errors)
        {
            DateTime? ParseDate(int column, string label)
            {
                var value = row.GetCell(column);
                if (value.Length == 0) return null;
                if (DateTime.TryParseExact(value, CatalogDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return date;
                errors.Add(String.Format(SubmissionConst.CATALOG_ROW_ERROR_FORMAT, row.SheetRowNumber, String.Format(SubmissionConst.CATALOG_DATE_INVALID_FORMAT, label)));
                return null;
            }
            int? ParseNumber(int column, string label)
            {
                var value = row.GetCell(column);
                if (value.Length == 0) return null;
                var digits = ThousandsNumber.IsMatch(value) ? value.Replace(".", String.Empty).Replace(",", String.Empty) : value;
                if (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return number;
                errors.Add(String.Format(SubmissionConst.CATALOG_ROW_ERROR_FORMAT, row.SheetRowNumber, String.Format(SubmissionConst.CATALOG_NUMBER_INVALID_FORMAT, label)));
                return null;
            }

            if (catalogType == SubmissionConst.CATALOG_TYPE_DOSSIER)
            {
                return new SaveCatalogItemDto
                {
                    Code = row.GetCell(1),
                    Title = row.GetCell(2),
                    StartDate = ParseDate(3, SubmissionConst.LABEL_START_DATE),
                    EndDate = ParseDate(4, SubmissionConst.LABEL_END_DATE),
                    PageCount = ParseNumber(5, SubmissionConst.LABEL_PAGE_COUNT),
                    AccessMode = row.GetCell(6),
                    Note = row.GetCell(7),
                };
            }
            return new SaveCatalogItemDto
            {
                Code = row.GetCell(1),
                Title = row.GetCell(2),
                Source = row.GetCell(3),
                DocumentCount = ParseNumber(4, SubmissionConst.LABEL_DOCUMENT_COUNT),
                Note = row.GetCell(5),
            };
        }

        // Kiểm từng dòng mục lục rồi dựng entity; lỗi định dạng ném formatErrorCode, có dòng Mật hoặc trùng mã thì ném lỗi riêng
        private List<SubmissionCatalogItem> BuildCatalogItems(SubmissionRegistration registration, List<(int RowNumber, SaveCatalogItemDto Item)> rows,
            int formatErrorCode, List<string> errors)
        {
            var isDossier = registration.CatalogType == SubmissionConst.CATALOG_TYPE_DOSSIER;
            var result = new List<(int RowNumber, SubmissionCatalogItem Item)>();
            foreach (var (rowNumber, dto) in rows)
            {
                void AddError(string message) => errors.Add(String.Format(SubmissionConst.CATALOG_ROW_ERROR_FORMAT, rowNumber, message));
                void CheckLength(string? value, int max, string label)
                {
                    if (value != null && value.Length > max) AddError(String.Format(SubmissionConst.CATALOG_TEXT_TOO_LONG_FORMAT, label, max));
                }

                var item = new SubmissionCatalogItem
                {
                    RegistrationId = registration.Id,
                    OrderNo = result.Count + 1,
                    Code = Normalize(dto.Code) ?? String.Empty,
                    Title = Normalize(dto.Title) ?? String.Empty,
                    Note = Normalize(dto.Note),
                };
                if (item.Code.Length == 0) AddError(SubmissionConst.CATALOG_CODE_REQUIRED);
                if (item.Title.Length == 0) AddError(SubmissionConst.CATALOG_TITLE_REQUIRED);
                CheckLength(item.Code, SubmissionConst.CATALOG_CODE_MAX_LENGTH, SubmissionConst.LABEL_CODE);
                CheckLength(item.Title, SubmissionConst.CATALOG_TITLE_MAX_LENGTH, SubmissionConst.LABEL_TITLE);
                CheckLength(item.Note, SubmissionConst.CATALOG_NOTE_MAX_LENGTH, SubmissionConst.LABEL_NOTE);
                if (isDossier)
                {
                    item.StartDate = dto.StartDate?.Date;
                    item.EndDate = dto.EndDate?.Date;
                    item.PageCount = dto.PageCount;
                    item.AccessMode = NormalizeAccessMode(dto.AccessMode);
                    if (item.StartDate > item.EndDate) AddError(SubmissionConst.CATALOG_DATE_ORDER);
                    if (item.PageCount < 0) AddError(String.Format(SubmissionConst.CATALOG_NUMBER_INVALID_FORMAT, SubmissionConst.LABEL_PAGE_COUNT));
                    if (item.AccessMode == null) AddError(SubmissionConst.CATALOG_ACCESS_MODE_REQUIRED);
                    else if (item.AccessMode != SubmissionConst.ACCESS_MODE_SECRET && !SubmissionConst.ACCESS_MODES_ALLOWED.Contains(item.AccessMode))
                        AddError(SubmissionConst.CATALOG_ACCESS_MODE_INVALID);
                }
                else
                {
                    item.Source = Normalize(dto.Source);
                    item.DocumentCount = dto.DocumentCount;
                    if (item.Source != null && item.Source != SubmissionConst.CATALOG_SOURCE_OUTGOING && item.Source != SubmissionConst.CATALOG_SOURCE_INCOMING)
                        AddError(SubmissionConst.CATALOG_SOURCE_INVALID);
                    if (item.DocumentCount < 0) AddError(String.Format(SubmissionConst.CATALOG_NUMBER_INVALID_FORMAT, SubmissionConst.LABEL_DOCUMENT_COUNT));
                }
                result.Add((rowNumber, item));
            }

            if (errors.Count > 0)
            {
                throw new UserFriendlyException(formatErrorCode, JoinErrors(errors));
            }
            var secretRows = result.Where(r => r.Item.AccessMode == SubmissionConst.ACCESS_MODE_SECRET).Select(r => r.RowNumber).ToList();
            if (secretRows.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogSecret,
                    String.Format(SubmissionConst.CATALOG_SECRET_ROWS_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, secretRows)));
            }
            var duplicates = result.GroupBy(r => r.Item.Code, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)
                .Select(g => String.Format(SubmissionConst.CATALOG_DUPLICATE_CODE_FORMAT, g.Key, String.Join(SubmissionConst.FIELD_SEPARATOR, g.Select(r => r.RowNumber))))
                .ToList();
            if (duplicates.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorCatalogDuplicateCode, JoinErrors(duplicates));
            }
            return result.Select(r => r.Item).ToList();
        }

        private void SaveCatalog(SubmissionRegistration registration, List<SubmissionCatalogItem> newItems)
        {
            var oldItems = _khoDbContext.SubmissionCatalogItems.Where(i => i.RegistrationId == registration.Id).ToList();
            _khoDbContext.SubmissionCatalogItems.RemoveRange(oldItems);
            _khoDbContext.SubmissionCatalogItems.AddRange(newItems);
            registration.ModifiedBy = getCurrentUserId();
            registration.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_REGISTRATION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_CATALOG_FORMAT, DisplayName(registration), newItems.Count), new { Count = oldItems.Count }, new { Count = newItems.Count });
            _khoDbContext.SaveChanges();
        }

        // Excel hay đổi "01" thành 1: số một chữ số thì đệm về hai chữ số của bảng mã mode
        private static string? NormalizeAccessMode(string? value)
        {
            var mode = Normalize(value);
            return mode != null && mode.Length == 1 && char.IsAsciiDigit(mode[0]) ? "0" + mode : mode;
        }

        private static string JoinErrors(List<string> errors)
        {
            var shown = errors.Take(SubmissionConst.EXCEL_MAX_ERRORS_SHOWN).ToList();
            if (errors.Count > shown.Count)
            {
                shown.Add(String.Format(SubmissionConst.EXCEL_MORE_ERRORS_FORMAT, errors.Count - shown.Count));
            }
            return String.Join(SubmissionConst.EXCEL_ERROR_SEPARATOR, shown);
        }

        private static void CheckTextLengths(params (string? Value, int Max, string Label)[] fields)
        {
            var errors = fields.Where(f => f.Value != null && f.Value.Length > f.Max)
                .Select(f => String.Format(SubmissionConst.TEXT_TOO_LONG_FORMAT, f.Label, f.Max))
                .ToList();
            if (errors.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid, String.Join(SubmissionConst.EXCEL_ERROR_SEPARATOR, errors));
            }
        }

        private static string? Normalize(string? value)
        {
            var trimmed = value?.Trim();
            return String.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static string DisplayName(SubmissionRegistration registration)
        {
            return registration.Code ?? String.Format(SubmissionConst.DRAFT_NAME_FORMAT, registration.Id);
        }

        private static async Task<bool> HasPdfSignatureAsync(Stream stream)
        {
            await using (stream)
            {
                var buffer = new byte[PdfSignature.Length];
                var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false);
                return read == buffer.Length && buffer.SequenceEqual(PdfSignature);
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
                // Tệp mồ côi trên kho tệp không làm hỏng thao tác đã lưu
                _logger.LogWarning(ex, $"{nameof(DeleteObjectQuietlyAsync)} objectKey={objectKey}");
            }
        }

        // Người được xét đăng ký (kể cả được cấp qua key cha), không gồm SuperAdmin (gửi bằng IncludeAdmins)
        private List<string> FindReviewerUserIds()
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in _khoDbContext.Roles
                          join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(PermissionConstants.FUNCTION_REGISTRATION_REVIEW))
                .Select(g => g.Key)
                .ToList();
            return _khoDbContext.UserRoles.Where(ur => roleIds.Contains(ur.RoleId)).Select(ur => ur.UserId).Distinct().ToList();
        }

        // Trả lại / Đồng ý / Từ chối báo mọi tài khoản của cơ quan nộp
        private async Task NotifyAgencyAsync(SubmissionRegistration registration, string type, string? message)
        {
            // Xoá người dùng không gỡ dòng AgencyUser, AppUser lại không có query filter: phải bỏ tài khoản đã xoá ở đây
            var userIds = (from au in _khoDbContext.AgencyUsers
                           join u in _khoDbContext.Users on au.UserId equals u.Id
                           where au.AgencyId == registration.AgencyId && !u.Deleted
                           select au.UserId).ToList();
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = userIds,
                IncludeAdmins = false,
                ActorUserId = getCurrentUserId(),
                ExcludeActor = true,
                SubjectName = registration.Code,
                ErrorMessage = message,
            });
        }
    }
}
