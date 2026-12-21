using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Receive;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Archive.Entities;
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
using System.Text.Json;
using System.Text.RegularExpressions;

namespace kho.be.applications.Module.Submission.Implements
{
    // Tiếp nhận, xử lý nghiệp vụ, báo cáo xử lý nghiệp vụ và trình phê duyệt hồ sơ thu nộp (TT05 Đ23, Đ24)
    public class SubmissionReceiveService : BaseService, ISubmissionReceiveService
    {
        private readonly IArchiveDossierService _archiveDossierService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly INotificationService _notificationService;
        private readonly IFormTemplateService _formTemplateService;

        public SubmissionReceiveService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionReceiveService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IArchiveDossierService archiveDossierService, IBusinessRuleService businessRuleService,
            INotificationService notificationService, IFormTemplateService formTemplateService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _archiveDossierService = archiveDossierService;
            _businessRuleService = businessRuleService;
            _notificationService = notificationService;
            _formTemplateService = formTemplateService;
        }

        // Đăng ký từ Chờ tiếp nhận trở đi, tìm theo mã / cơ quan, lọc trạng thái; cờ quá hạn phê duyệt
        public PagingResult<ViewReceiveRegistrationDto> FindReceivePaging(FindPagingReceiveDto dto)
        {
            _logger.LogInformation($"{nameof(FindReceivePaging)} dto={JsonSerializer.Serialize(dto)}");
            var today = GetVietnamTime().Date;
            var query = from r in _khoDbContext.SubmissionRegistrations
                        join a in _khoDbContext.Agencies.IgnoreQueryFilters() on r.AgencyId equals a.Id
                        where SubmissionConst.RECEIVE_STATUSES.Contains(r.Status)
                            && (dto.Status == null || r.Status == dto.Status)
                            && (String.IsNullOrEmpty(dto.Keyword) || (r.Code != null && r.Code.Contains(dto.Keyword)) || a.Name.Contains(dto.Keyword))
                        orderby r.Id descending
                        select new ViewReceiveRegistrationDto
                        {
                            Id = r.Id,
                            Code = r.Code,
                            AgencyName = a.Name,
                            SubmissionNo = r.SubmissionNo,
                            DossierCount = (from ac in _khoDbContext.Accessions
                                            join d in _khoDbContext.ArchiveDossiers on ac.Id equals d.AccessionId
                                            where ac.RegistrationId == r.Id
                                            select d.Id).Count(),
                            Status = r.Status,
                            ApprovalDeadline = r.ApprovalDeadline,
                            IsOverdue = SubmissionConst.APPROVAL_PENDING_STATUSES.Contains(r.Status) && r.ApprovalDeadline < today,
                            CompletedDate = _khoDbContext.SubmissionStatusHistories
                                .Where(h => h.RefType == SubmissionConst.REF_TYPE_REGISTRATION && h.RefId == r.Id
                                    && h.ToStatus == SubmissionConst.REGISTRATION_STATUS_WAITING_RECEIVE)
                                .Max(h => (DateTime?)h.CreatedDate),
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            items.ForEach(item => item.StatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty));
            return new PagingResult<ViewReceiveRegistrationDto> { Items = items, TotalItems = total };
        }

        // 10 thông tin tiếp nhận TT05 Đ23.1 và số hồ sơ Đạt / Không đạt / chưa đánh giá / trùng chưa quyết
        public ReceiveSummaryDto FindReceiveSummary(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindReceiveSummary)} registrationId={registrationId}");
            var registration = GetReceiveRegistration(registrationId);
            var agency = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => new { a.Code, a.Name }).First();
            var accessionId = FindAccessionId(registration.Id);
            var passedSizes = _khoDbContext.AccessionPackages
                .Where(p => p.AccessionId == accessionId && p.Status == AccessionConst.PACKAGE_PASSED).Select(p => p.Size).ToList();
            var dossiers = BuildDossierResults(accessionId);
            var totalSize = passedSizes.Sum();
            return new ReceiveSummaryDto
            {
                Id = registration.Id,
                Code = registration.Code,
                AgencyCode = agency.Code,
                AgencyName = agency.Name,
                PackageCount = passedSizes.Count,
                CatalogCount = _khoDbContext.SubmissionCatalogItems.Count(i => i.RegistrationId == registration.Id),
                // Đã duyệt nộp các lần trước: hồ sơ Đang lưu của cơ quan qua mọi lần nộp
                ApprovedBeforeCount = _khoDbContext.ArchiveDossiers.Count(d => d.AgencyId == registration.AgencyId && d.Status == ArchiveConst.STATUS_ACTIVE),
                ReceivedIntoSystemCount = dossiers.Count,
                TotalSize = totalSize,
                TotalSizeText = FormatSize(totalSize),
                SubmissionNo = registration.SubmissionNo,
                ReceivedDate = registration.ReceivedDate,
                Status = registration.Status,
                StatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(registration.Status, String.Empty),
                ApprovalDeadline = registration.ApprovalDeadline,
                IsOverdue = SubmissionConst.APPROVAL_PENDING_STATUSES.Contains(registration.Status) && registration.ApprovalDeadline < GetVietnamTime().Date,
                SubmittedForApprovalDate = registration.SubmittedForApprovalDate,
                PassedCount = dossiers.Count(d => d.Result == SubmissionConst.REVIEW_RESULT_PASSED),
                FailedCount = dossiers.Count(d => d.Result == SubmissionConst.REVIEW_RESULT_FAILED),
                UnreviewedCount = dossiers.Count(d => d.Result == null),
                UndecidedDuplicateCount = dossiers.Count(d => d.IsDuplicate && d.DuplicateDecision == null),
                DecidedDuplicateCount = dossiers.Count(d => d.DuplicateDecision != null),
            };
        }

        // Tiếp nhận (TT05 Đ23): đăng ký Chờ tiếp nhận sang Đang xử lý, ghi lúc tiếp nhận, hạn phê duyệt (TT05 Đ25.6); báo cơ quan nộp (Đ23.2)
        public async Task ReceiveRegistration(int registrationId)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(ReceiveRegistration)} registrationId={registrationId}, userId={currentUserId}");
            var registration = GetReceiveRegistration(registrationId);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_WAITING_RECEIVE)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotWaitingReceive);
            }
            var now = GetVietnamTime();
            var fromStatus = registration.Status;
            registration.Status = SubmissionConst.REGISTRATION_STATUS_PROCESSING;
            registration.ReceivedDate = now;
            registration.ReceivedBy = currentUserId;
            // Quy tắc SUBMISSION_PROCESS_APPROVE tính theo ngày lịch
            registration.ApprovalDeadline = now.Date.AddDays((int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SUBMISSION_PROCESS_APPROVE) ?? 0));
            registration.ModifiedBy = currentUserId;
            registration.ModifiedDate = now;
            AddHistory(registration.Id, fromStatus, registration.Status, SubmissionConst.HISTORY_RECEIVED);
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_RECEIVE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_RECEIVE_FORMAT, registration.Code), new { Status = fromStatus },
                new { registration.Status, registration.ReceivedDate, registration.ApprovalDeadline });
            _khoDbContext.SaveChanges();
            await NotifyAgencyAsync(registration);
        }

        // Hồ sơ Chờ duyệt của đăng ký, sắp theo mã: cờ trùng, cảnh báo của gói, số văn bản Đạt / Không đạt / chưa đánh giá, kết quả hồ sơ
        public PagingResult<ViewReceiveDossierDto> FindReceiveDossiers(int registrationId, FindPagingReceiveDossierDto dto)
        {
            _logger.LogInformation($"{nameof(FindReceiveDossiers)} registrationId={registrationId}, dto={JsonSerializer.Serialize(dto)}");
            var registration = GetReceiveRegistration(registrationId);
            var all = BuildDossierResults(FindAccessionId(registration.Id));
            var filtered = all.Where(d => String.IsNullOrEmpty(dto.Keyword)
                    || d.FileCode.Contains(dto.Keyword, StringComparison.OrdinalIgnoreCase) || d.Title.Contains(dto.Keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var items = (dto.PageSize > 0 ? filtered.Skip(dto.GetSkip()).Take(dto.PageSize) : filtered).ToList();
            var packageWarnings = FindPackageWarnings(items.Select(d => d.AccessionPackageId).ToList());
            return new PagingResult<ViewReceiveDossierDto>
            {
                TotalItems = filtered.Count,
                Items = items.Select(d => new ViewReceiveDossierDto
                {
                    Id = d.Id,
                    FileCode = d.FileCode,
                    Title = d.Title,
                    DocumentCount = d.DocumentCount,
                    IsDuplicate = d.IsDuplicate,
                    DuplicateDecision = d.DuplicateDecision,
                    DuplicateDecisionName = d.DuplicateDecision != null ? ArchiveConst.DUPLICATE_DECISION_NAMES.GetValueOrDefault(d.DuplicateDecision.Value) : null,
                    Warnings = DossierWarnings(packageWarnings, d.AccessionPackageId, d.FileCode, d.DuplicateDecision),
                    PassedDocumentCount = d.PassedDocumentCount,
                    FailedDocumentCount = d.FailedDocumentCount,
                    UnreviewedDocumentCount = d.UnreviewedDocumentCount,
                    DossierFailed = d.DossierReason != null,
                    DossierReason = d.DossierReason,
                    Result = d.Result,
                    ResultName = d.Result != null ? SubmissionConst.REVIEW_RESULT_NAMES.GetValueOrDefault(d.Result.Value) : null,
                }).ToList(),
            };
        }

        // Văn bản của một hồ sơ Chờ duyệt: số thứ tự, trích yếu, số trang, cảnh báo của gói và kết quả đánh giá
        public List<ViewReceiveDocumentDto> FindReceiveDocuments(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindReceiveDocuments)} dossierId={dossierId}");
            var dossier = GetReceiveDossier(dossierId);
            var items = _khoDbContext.ArchiveDocuments.Where(x => x.DossierId == dossier.Id).OrderBy(x => x.OrderNo).ThenBy(x => x.Id)
                .Select(x => new ViewReceiveDocumentDto { Id = x.Id, DocId = x.DocId, OrderNo = x.OrderNo })
                .ToList();
            var documentIds = items.Select(i => i.Id).ToList();
            List<string> fieldCodes = [ArchiveConst.ELEMENT_SUBJECT, ArchiveConst.ELEMENT_NUMBER_OF_PAGE];
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where documentIds.Contains(v.DocumentId) && fieldCodes.Contains(f.Code)
                          select new { v.DocumentId, f.Code, v.Value })
                         .AsEnumerable()
                         .GroupBy(v => (v.DocumentId, v.Code))
                         .ToDictionary(g => g.Key, g => g.First().Value);
            var reviews = _khoDbContext.SubmissionDocumentReviews.Where(r => r.DossierId == dossier.Id && r.DocumentId != null)
                .ToDictionary(r => r.DocumentId!.Value);
            var warnings = DossierWarnings(FindPackageWarnings([dossier.AccessionPackageId]), dossier.AccessionPackageId, dossier.FileCode, dossier.DuplicateDecision);
            var originalFileCode = OriginalFileCode(dossier.FileCode, dossier.DuplicateDecision);
            foreach (var item in items)
            {
                item.Subject = values.GetValueOrDefault((item.Id, ArchiveConst.ELEMENT_SUBJECT));
                item.NumberOfPage = values.GetValueOrDefault((item.Id, ArchiveConst.ELEMENT_NUMBER_OF_PAGE));
                // Cảnh báo ghi mã văn bản lúc nộp, trước khi thêm phụ tố
                var originalDocId = originalFileCode + item.DocId[item.DocId.LastIndexOf('.')..];
                item.Warnings = warnings.Where(w => MentionsCode(w, originalDocId)).ToList();
                if (reviews.TryGetValue(item.Id, out var review))
                {
                    item.Result = review.Result;
                    item.Reason = review.Reason;
                }
            }
            return items;
        }

        // Đánh Đạt / Không đạt từng văn bản (TT05 Đ24.2); Không đạt bắt buộc lý do; sửa ghi đè tới khi trình
        public void ReviewDocuments(int dossierId, ReviewDocumentsDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(ReviewDocuments)} dossierId={dossierId}, count={dto.Items.Count}, userId={currentUserId}");
            var dossier = GetReviewableDossier(dossierId);
            var documentIds = dto.Items.Select(i => i.DocumentId).ToList();
            var validIds = _khoDbContext.ArchiveDocuments.Where(x => x.DossierId == dossier.Id && documentIds.Contains(x.Id)).Select(x => x.Id).ToHashSet();
            if (dto.Items.Count == 0 || documentIds.Distinct().Count() != documentIds.Count || validIds.Count != documentIds.Count
                || dto.Items.Any(i => !SubmissionConst.REVIEW_RESULT_NAMES.ContainsKey(i.Result)))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorReviewDocumentInvalid);
            }
            var existing = _khoDbContext.SubmissionDocumentReviews.Where(r => r.DossierId == dossier.Id && r.DocumentId != null && documentIds.Contains(r.DocumentId.Value))
                .ToDictionary(r => r.DocumentId!.Value);
            var now = GetVietnamTime();
            foreach (var item in dto.Items)
            {
                var reason = CheckReviewReason(item.Result, item.Reason);
                if (!existing.TryGetValue(item.DocumentId, out var review))
                {
                    review = new SubmissionDocumentReview { DossierId = dossier.Id, DocumentId = item.DocumentId };
                    _khoDbContext.SubmissionDocumentReviews.Add(review);
                }
                else
                {
                    review.ModifiedBy = currentUserId;
                    review.ModifiedDate = now;
                }
                review.Result = item.Result;
                review.Reason = reason;
                review.ReviewedBy = currentUserId;
                review.ReviewedDate = now;
            }
            _khoDbContext.SaveChanges();
        }

        // Đánh Không đạt cả hồ sơ (nội dung không đúng mục lục, thời hạn không phù hợp…, TT05 Đ24.3) hoặc bỏ đánh giá đó
        public void ReviewDossier(int dossierId, ReviewDossierDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(ReviewDossier)} dossierId={dossierId}, failed={dto.Failed}, userId={currentUserId}");
            var dossier = GetReviewableDossier(dossierId);
            var review = _khoDbContext.SubmissionDocumentReviews.FirstOrDefault(r => r.DossierId == dossier.Id && r.DocumentId == null);
            var now = GetVietnamTime();
            if (!dto.Failed)
            {
                if (review != null)
                {
                    review.Deleted = true;
                    review.DeletedBy = currentUserId;
                    review.DeletedDate = now;
                    _khoDbContext.SaveChanges();
                }
                return;
            }
            var reason = CheckReviewReason(SubmissionConst.REVIEW_RESULT_FAILED, dto.Reason);
            if (review == null)
            {
                review = new SubmissionDocumentReview { DossierId = dossier.Id };
                _khoDbContext.SubmissionDocumentReviews.Add(review);
            }
            else
            {
                review.ModifiedBy = currentUserId;
                review.ModifiedDate = now;
            }
            review.Result = SubmissionConst.REVIEW_RESULT_FAILED;
            review.Reason = reason;
            review.ReviewedBy = currentUserId;
            review.ReviewedDate = now;
            _khoDbContext.SaveChanges();
        }

        // Quyết trùng với kho cho hồ sơ Chờ duyệt (TT05 Đ24.1b): chỉ ghi lựa chọn, áp khi phê duyệt; Thêm phụ tố cấp mã ngay để giữ chỗ
        public void DecideDuplicate(int dossierId, DecideArchiveDuplicateDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(DecideDuplicate)} dossierId={dossierId}, decision={dto.Decision}, userId={currentUserId}");
            if (!ArchiveConst.DUPLICATE_DECISION_NAMES.ContainsKey(dto.Decision))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDuplicateDecisionInvalid);
            }
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorReasonRequired);
            }
            if (reason.Length > ArchiveConst.DECISION_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, ArchiveConst.DECISION_NOTE_MAX_LENGTH));
            }
            // Lý do transaction: khoá dòng hồ sơ để hai người bấm cùng lúc không quyết hai lần; mã phụ tố, mã văn bản và lựa chọn cùng lưu
            using var transaction = _khoDbContext.Database.BeginTransaction();
            var dossier = _khoDbContext.ArchiveDossiers
                .FromSqlInterpolated($"SELECT * FROM [baoquan].[ArchiveDossier] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {dossierId}")
                .FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorReceiveDossierInvalid);
            var registration = GetProcessingRegistrationOfDossier(dossier);
            if (dossier.DuplicateOfId == null || dossier.DuplicateDecision != null)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorDuplicateNotPending);
            }
            var now = GetVietnamTime();
            var oldFileCode = dossier.FileCode;
            if (dto.Decision == ArchiveConst.DUPLICATE_DECISION_SUFFIX)
            {
                _archiveDossierService.ApplySuffixFileCode(dossier, reason, currentUserId, now);
            }
            dossier.DuplicateDecision = dto.Decision;
            dossier.DecisionNote = reason;
            dossier.DecidedBy = currentUserId;
            dossier.DecidedDate = now;
            dossier.ModifiedBy = currentUserId;
            dossier.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_RECEIVE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_DUPLICATE_DECIDE_FORMAT, oldFileCode, registration.Code, ArchiveConst.DUPLICATE_DECISION_NAMES[dto.Decision]),
                null, new { dossier.Id, dossier.FileCode, dto.Decision, Reason = reason });
            _khoDbContext.SaveChanges();
            transaction.Commit();
        }

        // Báo cáo xử lý nghiệp vụ (TT05 Đ24.4): tổng đề xuất, đạt, không đạt kèm lý do và phần viên chức đã lưu
        public ProcessReportDto FindProcessReport(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindProcessReport)} registrationId={registrationId}");
            var registration = GetReceiveRegistration(registrationId);
            var result = BuildProcessReport(registration);
            result.Saved = ReadReport(registration);
            return result;
        }

        // Lưu phần viên chức nhập của báo cáo khi Đang xử lý; số ký hiệu, địa danh, đề xuất với người phê duyệt bắt buộc
        public void SaveProcessReport(int registrationId, SaveProcessReportDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SaveProcessReport)} registrationId={registrationId}, dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var registration = GetReceiveRegistration(registrationId);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_PROCESSING)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotProcessing);
            }
            var report = new SaveProcessReportDto
            {
                SymbolNo = Normalize(dto.SymbolNo),
                PlaceName = Normalize(dto.PlaceName),
                AgencyProposal = Normalize(dto.AgencyProposal),
                ApproverProposal = Normalize(dto.ApproverProposal),
            };
            CheckReportComplete(report);
            var tooLong = new[]
                {
                    (report.SymbolNo, SubmissionConst.HANDOVER_SHORT_TEXT_MAX_LENGTH, SubmissionConst.REPORT_FIELD_SYMBOL),
                    (report.PlaceName, SubmissionConst.HANDOVER_SHORT_TEXT_MAX_LENGTH, SubmissionConst.REPORT_FIELD_PLACE),
                    (report.AgencyProposal, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.REPORT_FIELD_AGENCY_PROPOSAL),
                    (report.ApproverProposal, SubmissionConst.LONG_TEXT_MAX_LENGTH, SubmissionConst.REPORT_FIELD_APPROVER_PROPOSAL),
                }
                .Where(f => f.Item1 != null && f.Item1.Length > f.Item2)
                .Select(f => String.Format(SubmissionConst.TEXT_TOO_LONG_FORMAT, f.Item3, f.Item2))
                .ToList();
            if (tooLong.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationValueInvalid, String.Join(SubmissionConst.EXCEL_ERROR_SEPARATOR, tooLong));
            }
            var oldJson = registration.ReportJson;
            registration.ReportJson = JsonSerializer.Serialize(report);
            registration.ModifiedBy = currentUserId;
            registration.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_RECEIVE, oldJson == null ? AuditLogConstants.ACTION_TYPE_CREATE : AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionConst.AUDIT_REPORT_FORMAT, registration.Code),
                oldJson == null ? null : JsonSerializer.Deserialize<SaveProcessReportDto>(oldJson), report);
            _khoDbContext.SaveChanges();
        }

        // Dựng DOCX Báo cáo xử lý nghiệp vụ từ mẫu BC_XULY hiện hành mỗi lần tải, không lưu tệp; ngày lập là ngày tải
        public ExportFileDto ExportProcessReport(int registrationId)
        {
            _logger.LogInformation($"{nameof(ExportProcessReport)} registrationId={registrationId}");
            var registration = GetReceiveRegistration(registrationId);
            if (registration.Status == SubmissionConst.REGISTRATION_STATUS_WAITING_RECEIVE)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotProcessing);
            }
            var saved = ReadReport(registration) ?? new SaveProcessReportDto();
            CheckReportComplete(saved);
            var data = BuildProcessReportData(registration, saved, GetVietnamTime().Date);
            return new ExportFileDto
            {
                FileName = String.Format(SubmissionConst.REPORT_FILE_NAME_FORMAT, registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture)),
                ContentType = FormPdfConst.DOCX_CONTENT_TYPE,
                Content = _formTemplateService.RenderDocx(FormTemplateConst.CODE_BC_XULY, data),
            };
        }

        // Dữ liệu mẫu BC_XULY kèm Quyết định phê duyệt: ngày lập là ngày trình phê duyệt; phần viên chức nhập lấy từ báo cáo đã lưu
        public Dictionary<string, object?> BuildApprovedProcessReportData(int registrationId)
        {
            var registration = GetReceiveRegistration(registrationId);
            var saved = ReadReport(registration) ?? new SaveProcessReportDto();
            return BuildProcessReportData(registration, saved, (registration.SubmittedForApprovalDate ?? GetVietnamTime()).Date);
        }

        private Dictionary<string, object?> BuildProcessReportData(SubmissionRegistration registration, SaveProcessReportDto saved, DateTime issueDate)
        {
            var report = BuildProcessReport(registration);
            return new Dictionary<string, object?>
            {
                [FormTemplateConst.FIELD_SO_KY_HIEU] = saved.SymbolNo,
                [FormTemplateConst.FIELD_DIA_DANH] = saved.PlaceName,
                [FormTemplateConst.FIELD_NGAY_LAP] = issueDate,
                ["TenCoQuanNop"] = report.AgencyName,
                ["SoLanNop"] = report.SubmissionNo?.ToString(SubmissionConst.HANDOVER_SUBMISSION_NO_FORMAT, CultureInfo.InvariantCulture),
                ["TongSoDeXuat"] = report.ProposedCount.ToString(CultureInfo.InvariantCulture),
                ["TongSoDat"] = report.PassedCount.ToString(CultureInfo.InvariantCulture),
                ["TongSoKhongDat"] = report.FailedCount.ToString(CultureInfo.InvariantCulture),
                ["DanhSachKhongDat"] = report.FailedItems
                    .Select(i => new[] { i.OrderNo.ToString(CultureInfo.InvariantCulture), i.FileCode, i.Title, i.Reason }).ToList(),
                // Đề xuất với cơ quan nộp không bắt buộc (TT05 Đ24.4 "nếu có"): trống in "Không", mẫu in {{TenTruong}} cho trường không có giá trị
                ["DeXuatCoQuan"] = saved.AgencyProposal ?? SubmissionConst.HANDOVER_NOTE_EMPTY,
                ["DeXuatNguoiPheDuyet"] = saved.ApproverProposal,
                // Viên chức tiếp nhận là người xử lý nghiệp vụ và lập báo cáo (TT05 Đ24.4); chức vụ không lưu nên in dòng chấm điền tay
                ["NguoiLap"] = FindUserName(registration.ReceivedBy),
            };
        }

        // Trình phê duyệt (TT05 Đ24.4): hết hồ sơ trùng chưa quyết, đánh giá đủ, có đề xuất với người phê duyệt → Đã trình, khoá đánh giá;
        // báo Lãnh đạo lưu trữ. Hồ sơ vẫn Chờ duyệt tới khi phê duyệt
        public async Task SubmitForApproval(int registrationId)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SubmitForApproval)} registrationId={registrationId}, userId={currentUserId}");
            SubmissionRegistration registration;
            string agencyName;
            // Lý do transaction: khoá dòng đăng ký để không trình hai lần, kiểm đủ đánh giá và chốt trạng thái trong cùng khoá
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                registration = _khoDbContext.SubmissionRegistrations
                    .FromSqlInterpolated($"SELECT * FROM [thunop].[SubmissionRegistration] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {registrationId}")
                    .FirstOrDefault(r => SubmissionConst.RECEIVE_STATUSES.Contains(r.Status))
                    ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
                if (registration.Status != SubmissionConst.REGISTRATION_STATUS_PROCESSING)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotProcessing);
                }
                var dossiers = BuildDossierResults(FindAccessionId(registration.Id));
                var undecided = dossiers.Count(d => d.IsDuplicate && d.DuplicateDecision == null);
                if (undecided > 0)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorDuplicateUndecided, String.Format(SubmissionConst.DUPLICATE_UNDECIDED_FORMAT, undecided));
                }
                var incomplete = dossiers.Where(d => d.Result == null).ToList();
                if (incomplete.Count > 0)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorReviewIncomplete,
                        String.Format(SubmissionConst.REVIEW_INCOMPLETE_FORMAT, incomplete.Count, incomplete.Sum(d => d.UnreviewedDocumentCount)));
                }
                if (ReadReport(registration)?.ApproverProposal == null)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorApproverProposalRequired);
                }
                var now = GetVietnamTime();
                var fromStatus = registration.Status;
                registration.Status = SubmissionConst.REGISTRATION_STATUS_PROPOSED;
                registration.SubmittedForApprovalDate = now;
                registration.ModifiedBy = currentUserId;
                registration.ModifiedDate = now;
                AddHistory(registration.Id, fromStatus, registration.Status, SubmissionConst.HISTORY_SUBMITTED_FOR_APPROVAL);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_RECEIVE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(SubmissionConst.AUDIT_SUBMIT_FOR_APPROVAL_FORMAT, registration.Code), new { Status = fromStatus },
                    new
                    {
                        registration.Status,
                        registration.SubmittedForApprovalDate,
                        Passed = dossiers.Count(d => d.Result == SubmissionConst.REVIEW_RESULT_PASSED),
                        Failed = dossiers.Count(d => d.Result == SubmissionConst.REVIEW_RESULT_FAILED),
                    });
                _khoDbContext.SaveChanges();
                transaction.Commit();
                agencyName = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => a.Name).First();
            }

            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_SUBMISSION_SUBMITTED_FOR_APPROVAL,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = FindApproverUserIds(),
                IncludeAdmins = false,
                ActorUserId = currentUserId,
                ExcludeActor = true,
                SubjectName = registration.Code,
                ErrorMessage = agencyName,
            });
        }

        // Kết quả từng hồ sơ của một đăng ký (đạt / không đạt kèm lý do, lựa chọn trùng) cho bước phê duyệt và văn bản phê duyệt
        public List<SubmissionDossierResultDto> FindDossierResults(int registrationId)
        {
            return BuildDossierResults(FindAccessionId(registrationId)).Select(d => new SubmissionDossierResultDto
            {
                Id = d.Id,
                FileCode = d.FileCode,
                Title = d.Title,
                DocumentCount = d.DocumentCount,
                DuplicateDecision = d.DuplicateDecision,
                DecisionNote = d.DecisionNote,
                Result = d.Result,
                FailedReason = d.FailedReason,
            }).ToList();
        }

        // Kết quả từng hồ sơ của lần nộp; tính trong bộ nhớ vì gộp đánh giá văn bản, đánh giá hồ sơ và quyết trùng. Trước phê duyệt mọi hồ
        // sơ của lần nộp đều Chờ duyệt; sau phê duyệt hồ sơ đã sang Đang lưu / Không tiếp nhận nhưng kết quả vẫn tính từ đánh giá đã lưu
        private List<DossierResult> BuildDossierResults(int? accessionId)
        {
            if (accessionId == null)
            {
                return [];
            }
            var dossiers = _khoDbContext.ArchiveDossiers
                .Where(d => d.AccessionId == accessionId)
                .OrderBy(d => d.FileCode).ThenBy(d => d.Id)
                .Select(d => new DossierResult
                {
                    Id = d.Id,
                    FileCode = d.FileCode,
                    Title = d.Title,
                    AccessionPackageId = d.AccessionPackageId,
                    IsDuplicate = d.DuplicateOfId != null,
                    DuplicateDecision = d.DuplicateDecision,
                    DecisionNote = d.DecisionNote,
                    DocumentCount = _khoDbContext.ArchiveDocuments.Count(x => x.DossierId == d.Id),
                })
                .ToList();
            var dossierIds = dossiers.Select(d => d.Id).ToList();
            var reviews = _khoDbContext.SubmissionDocumentReviews.Where(r => dossierIds.Contains(r.DossierId))
                .Select(r => new { r.DossierId, r.DocumentId, r.Result, r.Reason })
                .ToList();
            var orderByDocument = (from x in _khoDbContext.ArchiveDocuments
                                   where dossierIds.Contains(x.DossierId)
                                   select new { x.Id, x.DocId }).ToDictionary(x => x.Id, x => x.DocId);
            foreach (var dossier in dossiers)
            {
                var documentReviews = reviews.Where(r => r.DossierId == dossier.Id && r.DocumentId != null).ToList();
                dossier.PassedDocumentCount = documentReviews.Count(r => r.Result == SubmissionConst.REVIEW_RESULT_PASSED);
                dossier.FailedDocumentCount = documentReviews.Count(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED);
                dossier.UnreviewedDocumentCount = Math.Max(0, dossier.DocumentCount - documentReviews.Count);
                dossier.DossierReason = reviews.FirstOrDefault(r => r.DossierId == dossier.Id && r.DocumentId == null)?.Reason;
                var failedReasons = new List<string>();
                if (dossier.DuplicateDecision == ArchiveConst.DUPLICATE_DECISION_REJECT)
                {
                    // Không tiếp nhận vì trùng: hồ sơ Không đạt, không cần đánh giá văn bản
                    dossier.UnreviewedDocumentCount = 0;
                    dossier.Result = SubmissionConst.REVIEW_RESULT_FAILED;
                    dossier.FailedReason = String.Format(SubmissionConst.REVIEW_DUPLICATE_REJECT_FORMAT, dossier.DecisionNote);
                    continue;
                }
                if (dossier.DossierReason != null)
                {
                    failedReasons.Add(dossier.DossierReason);
                }
                failedReasons.AddRange(documentReviews.Where(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED)
                    .Select(r => (DocId: orderByDocument.GetValueOrDefault(r.DocumentId!.Value, String.Empty), r.Reason))
                    .OrderBy(r => r.DocId, StringComparer.OrdinalIgnoreCase)
                    .Select(r => String.Format(SubmissionConst.REVIEW_DOCUMENT_REASON_FORMAT, r.DocId[(r.DocId.LastIndexOf('.') + 1)..], r.Reason)));
                dossier.FailedReason = failedReasons.Count > 0 ? String.Join(SubmissionConst.REVIEW_REASON_SEPARATOR, failedReasons) : null;
                // Chưa quyết trùng thì chưa có kết quả; Không đạt cả hồ sơ là Không đạt, miễn đánh giá các văn bản còn lại;
                // còn lại phải đánh giá hết văn bản, một văn bản Không đạt là hồ sơ Không đạt
                var waitingDocuments = dossier.UnreviewedDocumentCount > 0 && dossier.DossierReason == null;
                dossier.Result = waitingDocuments || (dossier.IsDuplicate && dossier.DuplicateDecision == null) ? null
                    : failedReasons.Count > 0 ? SubmissionConst.REVIEW_RESULT_FAILED
                    : SubmissionConst.REVIEW_RESULT_PASSED;
            }
            return dossiers;
        }

        private string? FindUserName(string? userId)
        {
            return userId == null ? null : _khoDbContext.Users.Where(u => u.Id == userId)
                .Select(u => u.FullName != null && u.FullName != String.Empty ? u.FullName : u.UserName).FirstOrDefault();
        }

        private ProcessReportDto BuildProcessReport(SubmissionRegistration registration)
        {
            var dossiers = BuildDossierResults(FindAccessionId(registration.Id));
            var failed = dossiers.Where(d => d.Result == SubmissionConst.REVIEW_RESULT_FAILED).ToList();
            return new ProcessReportDto
            {
                RegistrationCode = registration.Code,
                AgencyName = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => a.Name).First(),
                SubmissionNo = registration.SubmissionNo,
                ProposedCount = dossiers.Count,
                PassedCount = dossiers.Count(d => d.Result == SubmissionConst.REVIEW_RESULT_PASSED),
                FailedCount = failed.Count,
                FailedItems = failed.Select((d, i) => new ProcessReportFailedDto
                {
                    OrderNo = i + 1,
                    FileCode = d.FileCode,
                    Title = d.Title,
                    Reason = d.FailedReason ?? String.Empty,
                }).ToList(),
            };
        }

        // Cảnh báo kiểm gói của các gói, kèm số hồ sơ của gói: gói nhiều hồ sơ ghi cảnh báo dạng "<mã hồ sơ>: <nội dung>"
        private Dictionary<int, (List<string> Warnings, bool ManyDossiers)> FindPackageWarnings(List<int?> packageIds)
        {
            var ids = packageIds.Where(id => id != null).Select(id => id!.Value).Distinct().ToList();
            var dossierCounts = _khoDbContext.ArchiveDossiers.Where(d => d.AccessionPackageId != null && ids.Contains(d.AccessionPackageId.Value))
                .GroupBy(d => d.AccessionPackageId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(g => g.Key, g => g.Count);
            return _khoDbContext.AccessionPackages.Where(p => ids.Contains(p.Id) && p.WarningsJson != null)
                .Select(p => new { p.Id, p.WarningsJson })
                .AsEnumerable()
                .ToDictionary(p => p.Id, p => (JsonSerializer.Deserialize<List<string>>(p.WarningsJson!) ?? [], dossierCounts.GetValueOrDefault(p.Id) > 1));
        }

        // Cảnh báo của một hồ sơ: gói một hồ sơ thì mọi cảnh báo của gói, gói nhiều hồ sơ thì các cảnh báo mang tiền tố mã của hồ sơ (bỏ tiền tố)
        private static List<string> DossierWarnings(Dictionary<int, (List<string> Warnings, bool ManyDossiers)> packageWarnings, int? packageId, string fileCode, int? duplicateDecision)
        {
            if (packageId == null || !packageWarnings.TryGetValue(packageId.Value, out var package))
            {
                return [];
            }
            if (!package.ManyDossiers)
            {
                return package.Warnings;
            }
            var prefix = String.Format(SubmissionConst.PACKAGE_FOLDER_FORMAT, OriginalFileCode(fileCode, duplicateDecision), String.Empty);
            return package.Warnings.Where(w => w.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Select(w => w[prefix.Length..]).ToList();
        }

        // Mã đứng riêng trong câu cảnh báo: ".1" không khớp nhầm ".10", mã hồ sơ không khớp nhầm mã văn bản
        private static bool MentionsCode(string text, string code)
        {
            return Regex.IsMatch(text, $@"(?<![\w.]){Regex.Escape(code)}(?![\w.])", RegexOptions.IgnoreCase);
        }

        // Cảnh báo ghi mã lúc nộp; hồ sơ đã thêm phụ tố thì bỏ khúc phụ tố cuối để khớp
        private static string OriginalFileCode(string fileCode, int? duplicateDecision)
        {
            return duplicateDecision == ArchiveConst.DUPLICATE_DECISION_SUFFIX && fileCode.Contains('.') ? fileCode[..fileCode.LastIndexOf('.')] : fileCode;
        }

        private int? FindAccessionId(int registrationId)
        {
            return _khoDbContext.Accessions.Where(a => a.RegistrationId == registrationId).Select(a => (int?)a.Id).FirstOrDefault();
        }

        // Đăng ký trong danh sách Tiếp nhận (từ Chờ tiếp nhận trở đi); khác thì báo như không có
        private SubmissionRegistration GetReceiveRegistration(int registrationId)
        {
            return _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == registrationId && SubmissionConst.RECEIVE_STATUSES.Contains(r.Status))
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
        }

        // Hồ sơ của một đăng ký thu nộp (để xem: sau phê duyệt hồ sơ không còn Chờ duyệt)
        private ArchiveDossier GetReceiveDossier(int dossierId)
        {
            var dossier = _khoDbContext.ArchiveDossiers.FirstOrDefault(d => d.Id == dossierId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorReceiveDossierInvalid);
            var registrationId = _khoDbContext.Accessions.Where(a => a.Id == dossier.AccessionId).Select(a => a.RegistrationId).FirstOrDefault();
            if (registrationId == null || !_khoDbContext.SubmissionRegistrations.Any(r => r.Id == registrationId && SubmissionConst.RECEIVE_STATUSES.Contains(r.Status)))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorReceiveDossierInvalid);
            }
            return dossier;
        }

        // Đăng ký Đang xử lý chứa hồ sơ Chờ duyệt; đánh giá / quyết trùng chỉ làm khi Đang xử lý
        private SubmissionRegistration GetProcessingRegistrationOfDossier(ArchiveDossier dossier)
        {
            if (dossier.Status != ArchiveConst.STATUS_PENDING_APPROVAL)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorReceiveDossierInvalid);
            }
            var registration = (from a in _khoDbContext.Accessions
                                join r in _khoDbContext.SubmissionRegistrations on a.RegistrationId equals r.Id
                                where a.Id == dossier.AccessionId
                                select r).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorReceiveDossierInvalid);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_PROCESSING)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotProcessing);
            }
            return registration;
        }

        // Hồ sơ được đánh giá: Chờ duyệt của đăng ký Đang xử lý, chưa quyết Không tiếp nhận
        private ArchiveDossier GetReviewableDossier(int dossierId)
        {
            var dossier = _khoDbContext.ArchiveDossiers.FirstOrDefault(d => d.Id == dossierId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorReceiveDossierInvalid);
            GetProcessingRegistrationOfDossier(dossier);
            if (dossier.DuplicateDecision == ArchiveConst.DUPLICATE_DECISION_REJECT)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorDossierRejectedByDuplicate);
            }
            return dossier;
        }

        // Không đạt bắt buộc lý do, tối đa REVIEW_REASON_MAX_LENGTH; Đạt bỏ lý do
        private static string? CheckReviewReason(int result, string? reason)
        {
            if (result != SubmissionConst.REVIEW_RESULT_FAILED)
            {
                return null;
            }
            var trimmed = Normalize(reason) ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorReviewReasonRequired);
            if (trimmed.Length > SubmissionConst.REVIEW_REASON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(SubmissionConst.REVIEW_REASON_TOO_LONG_FORMAT, SubmissionConst.REVIEW_REASON_MAX_LENGTH));
            }
            return trimmed;
        }

        private static SaveProcessReportDto? ReadReport(SubmissionRegistration registration)
        {
            return String.IsNullOrEmpty(registration.ReportJson) ? null : JsonSerializer.Deserialize<SaveProcessReportDto>(registration.ReportJson);
        }

        // Ô bắt buộc của báo cáo (dấu * ở hộp Báo cáo); thiếu đề xuất với người phê duyệt có mã riêng
        private static void CheckReportComplete(SaveProcessReportDto report)
        {
            var missing = new List<string>();
            if (report.SymbolNo == null) missing.Add(SubmissionConst.REPORT_FIELD_SYMBOL);
            if (report.PlaceName == null) missing.Add(SubmissionConst.REPORT_FIELD_PLACE);
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationMissingFields,
                    String.Format(SubmissionConst.MISSING_FIELDS_FORMAT, String.Join(SubmissionConst.FIELD_SEPARATOR, missing)));
            }
            if (report.ApproverProposal == null)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorApproverProposalRequired);
            }
        }

        internal static string FormatSize(long totalSize)
        {
            var culture = CultureInfo.GetCultureInfo(SubmissionConst.HANDOVER_CULTURE);
            return totalSize >= SubmissionConst.BYTES_PER_GB
                ? String.Format(culture, SubmissionConst.HANDOVER_SIZE_GB_FORMAT, (double)totalSize / SubmissionConst.BYTES_PER_GB)
                : totalSize >= SubmissionConst.BYTES_PER_MB
                    ? String.Format(culture, SubmissionConst.HANDOVER_SIZE_MB_FORMAT, (double)totalSize / SubmissionConst.BYTES_PER_MB)
                    : String.Format(culture, SubmissionConst.HANDOVER_SIZE_KB_FORMAT, (double)totalSize / SubmissionConst.BYTES_PER_KB);
        }

        private static string? Normalize(string? value)
        {
            var trimmed = value?.Trim();
            return String.IsNullOrEmpty(trimmed) ? null : trimmed;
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

        // Tin tiếp nhận báo mọi tài khoản còn hoạt động của cơ quan nộp (TT05 Đ23.2)
        private async Task NotifyAgencyAsync(SubmissionRegistration registration)
        {
            // Xoá người dùng không gỡ dòng AgencyUser, AppUser lại không có query filter: phải bỏ tài khoản đã xoá ở đây
            var userIds = (from au in _khoDbContext.AgencyUsers
                           join u in _khoDbContext.Users on au.UserId equals u.Id
                           where au.AgencyId == registration.AgencyId && !u.Deleted
                           select au.UserId).ToList();
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_SUBMISSION_RECEIVED,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = userIds,
                IncludeAdmins = false,
                ActorUserId = getCurrentUserId(),
                ExcludeActor = true,
                SubjectName = registration.Code,
            });
        }

        // Lãnh đạo lưu trữ nhận tin trình: người có quyền phê duyệt thu nộp (kể cả được cấp qua key cha)
        private List<string> FindApproverUserIds()
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grantsByRole = (from r in _khoDbContext.Roles
                                join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                                select new { RoleId = r.Id, rp.PermissionKey }).ToList()
                .GroupBy(g => g.RoleId)
                .ToDictionary(g => g.Key, g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)));
            var userKeys = _khoDbContext.UserRoles.Select(ur => new { ur.UserId, ur.RoleId }).ToList()
                .GroupBy(ur => ur.UserId)
                .ToDictionary(g => g.Key, g => g.SelectMany(ur => grantsByRole.GetValueOrDefault(ur.RoleId) ?? []).ToHashSet());
            return userKeys.Where(u => u.Value.Contains(PermissionConstants.FUNCTION_SUBMISSION_APPROVE))
                .Select(u => u.Key)
                .ToList();
        }

        private class DossierResult
        {
            public int Id { get; set; }
            public string FileCode { get; set; } = String.Empty;
            public string Title { get; set; } = String.Empty;
            public int? AccessionPackageId { get; set; }
            public bool IsDuplicate { get; set; }
            public int? DuplicateDecision { get; set; }
            public string? DecisionNote { get; set; }
            public int DocumentCount { get; set; }
            public int PassedDocumentCount { get; set; }
            public int FailedDocumentCount { get; set; }
            public int UnreviewedDocumentCount { get; set; }
            public string? DossierReason { get; set; }
            public string? FailedReason { get; set; }
            public int? Result { get; set; }
        }
    }
}
