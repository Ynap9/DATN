using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Disposal.Dtos.DisposalProposal;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.domain.Module.Disposal.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace kho.be.applications.Module.Disposal.Implements
{
    // Đề nghị huỷ tài liệu hết giá trị (TT05 Đ50): viên chức lập và gửi, cơ quan quản lý nhà nước thẩm định từng dòng, lãnh đạo nhập quyết định
    public class DisposalProposalService : BaseService, IDisposalProposalService
    {
        private static readonly byte[] PdfSignature = Encoding.ASCII.GetBytes("%PDF-");

        private readonly IDisposalListService _disposalListService;
        private readonly INotificationService _notificationService;
        private readonly IFormTemplateService _formTemplateService;
        private readonly IFileStorageExternal _fileStorageExternal;

        public DisposalProposalService(KhoDbContext khoDbContext, IMapper mapper, ILogger<DisposalProposalService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IDisposalListService disposalListService, INotificationService notificationService, IFormTemplateService formTemplateService, IFileStorageExternal fileStorageExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _disposalListService = disposalListService;
            _notificationService = notificationService;
            _formTemplateService = formTemplateService;
            _fileStorageExternal = fileStorageExternal;
        }

        // Phân trang đề nghị huỷ, lọc trạng thái / năm danh mục, tìm theo mã hoặc số quyết định, mới → cũ
        public PagingResult<GetListDisposalProposalDto> FindPaging(FindPagingDisposalProposalDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = _khoDbContext.DisposalProposals.AsNoTracking()
                .Where(p => (dto.Status == null || p.Status == dto.Status) && (dto.Year == null || p.ListYear == dto.Year)
                    && (String.IsNullOrEmpty(dto.Keyword) || p.Code.Contains(dto.Keyword) || (p.DecisionNo != null && p.DecisionNo.Contains(dto.Keyword))))
                .OrderByDescending(p => p.Id);
            var proposals = query.Paging(dto).ToList();
            var total = query.Count();
            var proposalIds = proposals.Select(p => p.Id).ToList();
            var itemsByProposal = _khoDbContext.DisposalProposalItems.AsNoTracking().Where(i => proposalIds.Contains(i.ProposalId)).ToLookup(i => i.ProposalId);
            var userNames = FindUserNames(proposals.SelectMany(p => new[] { p.CreatedBy, p.ProposedBy }));
            return new PagingResult<GetListDisposalProposalDto>
            {
                Items = proposals.Select(p => FillSummary(new GetListDisposalProposalDto(), p, itemsByProposal[p.Id].ToList(), userNames)).ToList(),
                TotalItems = total,
            };
        }

        // Chi tiết đề nghị: từng dòng kèm cảnh báo, ý kiến thẩm định, kết quả huỷ; lịch sử đọc nhật ký theo mã đề nghị, cũ → mới
        public FindDisposalProposalByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var proposal = GetProposal(id);
            var items = _khoDbContext.DisposalProposalItems.AsNoTracking().Where(i => i.ProposalId == id).ToList();
            var auditPrefix = String.Format(DisposalProposalConst.AUDIT_PREFIX_FORMAT, proposal.Code);
            var logs = _khoDbContext.AuditLogs.Where(l => l.Action == AuditLogConstants.ACTION_DISPOSAL_PROPOSAL && l.Content.StartsWith(auditPrefix))
                .OrderBy(l => l.Id).Select(l => new { l.Content, l.UserId, l.CreatedDate }).ToList();
            var userNames = FindUserNames(new[] { proposal.CreatedBy, proposal.ProposedBy, proposal.AppraisedBy, proposal.ExecutedBy }.Concat(logs.Select(l => l.UserId)));
            string? NameOf(string? userId) => userId == null ? null : userNames.GetValueOrDefault(userId);
            var task = _khoDbContext.BackgroundTasks.AsNoTracking().Where(t => t.Id == proposal.BackgroundTaskId)
                .Select(t => new { t.Status, t.Progress, t.ProgressText }).FirstOrDefault();
            var result = new FindDisposalProposalByIdDto
            {
                Note = proposal.Note,
                AppraisedByName = NameOf(proposal.AppraisedBy),
                AppraisalOpinion = proposal.AppraisalOpinion,
                ReturnReason = proposal.ReturnReason,
                DecisionSigner = proposal.DecisionSigner,
                HasDecisionFile = proposal.DecisionObjectKey != null,
                ExecutedByName = NameOf(proposal.ExecutedBy),
                ExecutedDate = proposal.ExecutedDate,
                BackgroundTaskId = proposal.BackgroundTaskId,
                IsTaskRunning = task != null && task.Status != BackgroundTaskConst.STATUS_SUCCEEDED && task.Status != BackgroundTaskConst.STATUS_FAILED,
                TaskProgress = task?.Progress ?? 0,
                TaskProgressText = task?.ProgressText,
                ExecutionNotes = BuildExecutionNotes(items),
                Items = BuildItemViews(items),
                Histories = logs.Select(l => new DisposalProposalHistoryDto { Content = l.Content[auditPrefix.Length..], UserName = NameOf(l.UserId), CreatedDate = l.CreatedDate }).ToList(),
            };
            return FillSummary(result, proposal, items, userNames);
        }

        // Lập đề nghị Nháp từ các dòng Xem xét hủy của một năm danh mục, cấp mã HUY-<năm>-<số>
        public CreateDisposalProposalResultDto Create(CreateDisposalProposalDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var note = NormalizeText(dto.Note, DisposalProposalConst.LABEL_NOTE, DisposalProposalConst.TEXT_MAX_LENGTH);
            var selections = NormalizeSelections(dto.Items);
            if (selections.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNoItem);
            }
            // Transaction giữ khoá chọn dòng tới lúc lưu: một dòng không vào hai đề nghị chưa xong, số mã không trùng
            using var transaction = _khoDbContext.Database.BeginTransaction();
            _khoDbContext.Database.ExecuteSqlRaw(DisposalProposalConst.ITEM_LOCK_SQL);
            var listItems = EnsureSelectable(selections, dto.ListYear, null);
            var now = GetVietnamTime();
            var prefix = String.Format(CultureInfo.InvariantCulture, DisposalProposalConst.CODE_PREFIX_FORMAT, now.Year);
            var proposal = new DisposalProposal
            {
                Code = String.Format(CultureInfo.InvariantCulture, DisposalProposalConst.CODE_FORMAT, now.Year,
                    _khoDbContext.DisposalProposals.IgnoreQueryFilters().Count(p => p.Code.StartsWith(prefix)) + 1),
                ListYear = dto.ListYear,
                Status = DisposalProposalConst.STATUS_DRAFT,
                Note = note,
                CreatedBy = userId,
                CreatedDate = now,
            };
            _khoDbContext.DisposalProposals.Add(proposal);
            _khoDbContext.SaveChanges();
            _khoDbContext.DisposalProposalItems.AddRange(listItems.Select(i => BuildItem(proposal.Id, i, selections[i.Id])));
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(DisposalProposalConst.AUDIT_CREATE_FORMAT, proposal.Code, listItems.Count), null,
                new { proposal.Status, proposal.ListYear, proposal.Note, ListItemIds = listItems.Select(i => i.Id) });
            _khoDbContext.SaveChanges();
            transaction.Commit();
            return new CreateDisposalProposalResultDto { Id = proposal.Id, Code = proposal.Code };
        }

        // Sửa ghi chú và danh sách dòng của đề nghị Nháp / Trả lại; gỡ dòng nào thì dòng đó chọn được vào đề nghị khác, gia hạn, giữ lại
        public void Update(int id, UpdateDisposalProposalDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Update)} id={id}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var note = NormalizeText(dto.Note, DisposalProposalConst.LABEL_NOTE, DisposalProposalConst.TEXT_MAX_LENGTH);
            var selections = NormalizeSelections(dto.Items);
            // Transaction giữ khoá chọn dòng (như lúc lập) và khoá dòng đề nghị để không sửa chen vào lúc đang gửi
            using var transaction = _khoDbContext.Database.BeginTransaction();
            _khoDbContext.Database.ExecuteSqlRaw(DisposalProposalConst.ITEM_LOCK_SQL);
            var proposal = LockProposal(id, DisposalProposalConst.EDITABLE_STATUSES, ErrorCodes.DisposalErrorProposalNotEditable);
            var listItems = EnsureSelectable(selections, proposal.ListYear, proposal.Id);
            var oldItems = _khoDbContext.DisposalProposalItems.Where(i => i.ProposalId == id).ToList();
            var oldListItemIds = oldItems.Select(i => i.ListItemId).ToHashSet();
            var oldData = new { proposal.Note, ListItemIds = oldListItemIds };
            _khoDbContext.DisposalProposalItems.RemoveRange(oldItems.Where(i => !selections.ContainsKey(i.ListItemId)));
            foreach (var item in oldItems.Where(i => selections.ContainsKey(i.ListItemId)))
            {
                item.WarningAcknowledged = selections[item.ListItemId];
            }
            _khoDbContext.DisposalProposalItems.AddRange(listItems.Where(i => !oldListItemIds.Contains(i.Id)).Select(i => BuildItem(id, i, selections[i.Id])));
            proposal.Note = note;
            proposal.ModifiedBy = userId;
            proposal.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DisposalProposalConst.AUDIT_UPDATE_FORMAT, proposal.Code, listItems.Count), oldData,
                new { proposal.Note, ListItemIds = listItems.Select(i => i.Id) });
            _khoDbContext.SaveChanges();
            transaction.Commit();
        }

        // Gửi thẩm định đề nghị Nháp / Trả lại (TT05 Đ50.1): kiểm lại mọi dòng rồi báo người vai trò cơ quan quản lý nhà nước
        public async Task Submit(int id)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Submit)} id={id}, userId={userId}");
            DisposalProposal proposal;
            int itemCount;
            // Transaction giữ khoá dòng đề nghị: hai người bấm gửi cùng lúc thì người sau thấy trạng thái đã đổi
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                _khoDbContext.Database.ExecuteSqlRaw(DisposalProposalConst.ITEM_LOCK_SQL);
                proposal = LockProposal(id, DisposalProposalConst.EDITABLE_STATUSES, ErrorCodes.DisposalErrorProposalNotEditable);
                var selections = _khoDbContext.DisposalProposalItems.Where(i => i.ProposalId == id).ToDictionary(i => i.ListItemId, i => i.WarningAcknowledged);
                itemCount = selections.Count;
                if (itemCount == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNoItem);
                }
                // Cảnh báo có thể phát sinh sau lúc lập nên kiểm lại
                EnsureSelectable(selections, proposal.ListYear, proposal.Id);
                var oldStatus = proposal.Status;
                var now = GetVietnamTime();
                proposal.Status = DisposalProposalConst.STATUS_PENDING_APPRAISAL;
                proposal.ProposedBy = userId;
                proposal.ProposedDate = now;
                proposal.ModifiedBy = userId;
                proposal.ModifiedDate = now;
                AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(DisposalProposalConst.AUDIT_SUBMIT_FORMAT, proposal.Code, itemCount), new { Status = oldStatus }, new { proposal.Status });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            var appraiserIds = (from ur in _khoDbContext.UserRoles
                                join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                                join u in _khoDbContext.Users on ur.UserId equals u.Id
                                where r.Name == RoleConstants.ROLE_STATE_MANAGER
                                select ur.UserId).Distinct().ToList();
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_DISPOSAL_PROPOSAL_SUBMITTED,
                RefType = DisposalProposalConst.REF_TYPE,
                RefId = proposal.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = appraiserIds,
                ActorUserId = userId,
                Body = String.Format(DisposalProposalConst.NOTIFY_SUBMITTED_FORMAT, proposal.Code, itemCount, proposal.ListYear,
                    FindUserNames([userId]).GetValueOrDefault(userId)),
            });
        }

        // Cơ quan quản lý nhà nước trả lại đề nghị Chờ thẩm định cho viên chức sửa, lý do bắt buộc
        public void Return(int id, ReturnDisposalProposalDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Return)} id={id}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var reason = NormalizeText(dto.Reason, DisposalProposalConst.LABEL_REASON, DisposalProposalConst.TEXT_MAX_LENGTH)
                ?? throw new UserFriendlyException(ErrorCodes.DisposalErrorReasonRequired);
            // Transaction giữ khoá dòng đề nghị: trả lại và thẩm định cùng lúc chỉ một bên thành công
            using var transaction = _khoDbContext.Database.BeginTransaction();
            var proposal = LockProposal(id, [DisposalProposalConst.STATUS_PENDING_APPRAISAL], ErrorCodes.DisposalErrorProposalNotPendingAppraisal);
            proposal.Status = DisposalProposalConst.STATUS_RETURNED;
            proposal.ReturnReason = reason;
            proposal.ModifiedBy = userId;
            proposal.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DisposalProposalConst.AUDIT_RETURN_FORMAT, proposal.Code, reason),
                new { Status = DisposalProposalConst.STATUS_PENDING_APPRAISAL }, new { proposal.Status, proposal.ReturnReason });
            _khoDbContext.SaveChanges();
            transaction.Commit();
        }

        // Nhập kết quả thẩm định (TT05 Đ50.2): ý kiến cho mọi dòng và ý kiến chung; dòng Không đồng ý → Giữ lại ngay với lý do là ý kiến của dòng
        public void Appraise(int id, AppraiseDisposalProposalDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Appraise)} id={id}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var opinion = NormalizeText(dto.Opinion, DisposalProposalConst.LABEL_OPINION, DisposalProposalConst.TEXT_MAX_LENGTH)
                ?? throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalAppraisalIncomplete);
            var results = (dto.Items ?? []).GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.Last());
            // Transaction giữ khoá dòng đề nghị; ý kiến từng dòng, dòng danh mục Giữ lại và trạng thái hồ sơ cùng lưu
            using var transaction = _khoDbContext.Database.BeginTransaction();
            var proposal = LockProposal(id, [DisposalProposalConst.STATUS_PENDING_APPRAISAL], ErrorCodes.DisposalErrorProposalNotPendingAppraisal);
            var items = _khoDbContext.DisposalProposalItems.Where(i => i.ProposalId == id).ToList();
            if (items.Count != results.Count || items.Any(i => !results.TryGetValue(i.Id, out var r) || !DisposalProposalConst.APPRAISAL_NAMES.ContainsKey(r.Result)))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalAppraisalIncomplete);
            }
            foreach (var item in items)
            {
                item.AppraisalResult = results[item.Id].Result;
                item.AppraisalNote = NormalizeText(results[item.Id].Note, DisposalProposalConst.LABEL_OPINION, DisposalConst.HANDLE_NOTE_MAX_LENGTH);
            }
            var disagreed = items.Where(i => i.AppraisalResult == DisposalProposalConst.APPRAISAL_DISAGREED).ToList();
            if (disagreed.Any(i => i.AppraisalNote == null))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalAppraisalNoteRequired);
            }
            // Huỷ cả hồ sơ là huỷ mọi tài liệu bên trong nên không giữ riêng tài liệu của hồ sơ được đồng ý huỷ
            var agreedDossierIds = items.Where(i => i.DocumentId == null && i.AppraisalResult == DisposalProposalConst.APPRAISAL_AGREED).Select(i => i.DossierId).ToHashSet();
            if (disagreed.Any(i => i.DocumentId != null && agreedDossierIds.Contains(i.DossierId)))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalAppraisalConflict);
            }
            var listItemIds = items.Select(i => i.ListItemId).ToList();
            var listItems = _khoDbContext.DisposalListItems.Where(i => listItemIds.Contains(i.Id)).ToDictionary(i => i.Id);
            if (listItems.Count != items.Count || listItems.Values.Any(i => i.Status != DisposalConst.STATUS_REVIEW))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalItemInvalid);
            }
            foreach (var item in disagreed)
            {
                _disposalListService.RetainByAppraisal(listItems[item.ListItemId], item.AppraisalNote!);
            }
            var now = GetVietnamTime();
            proposal.Status = DisposalProposalConst.STATUS_APPRAISED;
            proposal.AppraisedBy = userId;
            proposal.AppraisedDate = now;
            proposal.AppraisalOpinion = opinion;
            proposal.ModifiedBy = userId;
            proposal.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DisposalProposalConst.AUDIT_APPRAISE_FORMAT, proposal.Code, items.Count - disagreed.Count, disagreed.Count),
                new { Status = DisposalProposalConst.STATUS_PENDING_APPRAISAL },
                new { proposal.Status, proposal.AppraisalOpinion, Items = items.Select(i => new { i.ListItemId, i.AppraisalResult, i.AppraisalNote }) });
            _khoDbContext.SaveChanges();
            transaction.Commit();
        }

        // Kết xuất kết quả thẩm định ra DOCX (TT05 Đ50.2), dựng mỗi lần tải, không lưu tệp
        public ExportFileDto ExportAppraisal(int id)
        {
            _logger.LogInformation($"{nameof(ExportAppraisal)} id={id}");
            var proposal = GetProposal(id);
            if (!DisposalProposalConst.APPRAISED_STATUSES.Contains(proposal.Status))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNoAppraisalResult);
            }
            var items = BuildItemViews(_khoDbContext.DisposalProposalItems.AsNoTracking().Where(i => i.ProposalId == id).ToList());
            string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
            var data = new Dictionary<string, object?>
            {
                ["MaDeNghi"] = proposal.Code,
                ["NamDanhMuc"] = Text(proposal.ListYear),
                ["NgayThamDinh"] = proposal.AppraisedDate?.ToString(DisposalProposalConst.EXPORT_DATE_FORMAT, CultureInfo.InvariantCulture),
                ["NguoiThamDinh"] = proposal.AppraisedBy == null ? null : FindUserNames([proposal.AppraisedBy]).GetValueOrDefault(proposal.AppraisedBy),
                ["YKienChung"] = proposal.AppraisalOpinion,
                ["SoDongDongY"] = Text(items.Count(i => i.AppraisalResult == DisposalProposalConst.APPRAISAL_AGREED)),
                ["SoDongKhongDongY"] = Text(items.Count(i => i.AppraisalResult == DisposalProposalConst.APPRAISAL_DISAGREED)),
                ["KetQuaThamDinh"] = items.Select((i, index) => new[]
                {
                    Text(index + 1), i.ListItem.Code, i.ListItem.Title, i.ListItem.ReasonText, i.AppraisalResultName ?? String.Empty, i.AppraisalNote ?? String.Empty,
                }).ToList(),
            };
            return new ExportFileDto
            {
                FileName = String.Format(DisposalProposalConst.APPRAISAL_FILE_NAME_FORMAT, proposal.Code),
                ContentType = FormPdfConst.DOCX_CONTENT_TYPE,
                Content = _formTemplateService.RenderDocx(FormTemplateConst.CODE_KQ_THAMDINH, data),
            };
        }

        // Nhập căn cứ quyết định huỷ ban hành ngoài hệ thống (TT05 Đ50.3): số, ngày, người ký, tệp PDF; phải còn dòng được đồng ý huỷ
        public async Task Decide(int id, DecideDisposalProposalDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Decide)} id={id}, decisionNo={dto.DecisionNo}, decisionDate={dto.DecisionDate}, fileName={dto.File?.FileName}, size={dto.File?.Length}, userId={userId}");
            var decisionNo = NormalizeText(dto.DecisionNo, DisposalProposalConst.LABEL_DECISION_NO, DisposalProposalConst.DECISION_NO_MAX_LENGTH);
            var decisionSigner = NormalizeText(dto.DecisionSigner, DisposalProposalConst.LABEL_DECISION_SIGNER, DisposalProposalConst.DECISION_SIGNER_MAX_LENGTH);
            if (decisionNo == null || decisionSigner == null || dto.DecisionDate == null || dto.DecisionDate.Value.Date > GetVietnamTime().Date)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDecisionInvalid);
            }
            if (!await IsPdfAsync(dto.File))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDecisionFileNotPdf);
            }
            // Kiểm trước để không tải tệp lên cho đề nghị sai trạng thái; kiểm lại trạng thái dưới khoá dòng lúc lưu
            if (GetProposal(id).Status != DisposalProposalConst.STATUS_APPRAISED)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNotAppraised);
            }
            if (!_khoDbContext.DisposalProposalItems.Any(i => i.ProposalId == id && i.AppraisalResult == DisposalProposalConst.APPRAISAL_AGREED))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNoAgreedItem);
            }
            var objectKey = String.Format(DisposalProposalConst.DECISION_OBJECT_KEY_FORMAT, id, Guid.NewGuid().ToString("N"));
            await using (var content = dto.File!.OpenReadStream())
            {
                await _fileStorageExternal.UploadPrivateAsync(content, objectKey, ArchiveConst.PDF_MIME_TYPE);
            }
            try
            {
                // Transaction giữ khoá dòng đề nghị: hai người nhập quyết định cùng lúc chỉ một người thành công
                using var transaction = _khoDbContext.Database.BeginTransaction();
                var proposal = LockProposal(id, [DisposalProposalConst.STATUS_APPRAISED], ErrorCodes.DisposalErrorProposalNotAppraised);
                proposal.Status = DisposalProposalConst.STATUS_DECIDED;
                proposal.DecisionNo = decisionNo;
                proposal.DecisionDate = dto.DecisionDate.Value.Date;
                proposal.DecisionSigner = decisionSigner;
                proposal.DecisionObjectKey = objectKey;
                proposal.ModifiedBy = userId;
                proposal.ModifiedDate = GetVietnamTime();
                AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(CultureInfo.InvariantCulture, DisposalProposalConst.AUDIT_DECIDE_FORMAT, proposal.Code, decisionNo, proposal.DecisionDate),
                    new { Status = DisposalProposalConst.STATUS_APPRAISED },
                    new { proposal.Status, proposal.DecisionNo, proposal.DecisionDate, proposal.DecisionSigner, proposal.DecisionObjectKey });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                await DeleteObjectQuietlyAsync(objectKey);
                throw;
            }
        }

        // URL tạm mở tệp quyết định huỷ ngay trên trình duyệt
        public ViewDisposalDecisionFileDto FindDecisionFileUrl(int id)
        {
            _logger.LogInformation($"{nameof(FindDecisionFileUrl)} id={id}");
            var proposal = GetProposal(id);
            if (proposal.DecisionObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDecisionFileNotFound);
            }
            var fileName = String.Format(DisposalProposalConst.DECISION_FILE_NAME_FORMAT, proposal.Code);
            return new ViewDisposalDecisionFileDto
            {
                Url = _fileStorageExternal.GetTemporaryUrl(proposal.DecisionObjectKey, fileName, TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                FileName = fileName,
            };
        }

        // Bản sao còn lại sau khi huỷ: bản .bak, ZIP gói nộp còn hồ sơ chưa huỷ, và hồ sơ chưa dựng lại được AIP
        private List<string> BuildExecutionNotes(List<DisposalProposalItem> items)
        {
            var destroyed = items.Where(i => i.ExecuteStatus == DisposalProposalConst.EXECUTE_DESTROYED).ToList();
            if (destroyed.Count == 0)
            {
                return [];
            }
            var dossierIds = destroyed.Select(i => i.DossierId).Distinct().ToList();
            var documentDossierIds = destroyed.Where(i => i.DocumentId != null).Select(i => i.DossierId).Distinct().ToList();
            var notes = new List<string> { Char.ToUpper(DisposalProposalConst.NOTE_DATABASE_BACKUP[0]) + DisposalProposalConst.NOTE_DATABASE_BACKUP[1..] };
            var packages = (from d in _khoDbContext.ArchiveDossiers
                            from p in _khoDbContext.AccessionPackages
                            where dossierIds.Contains(d.Id) && (p.Id == d.AccessionPackageId || p.DossierId == d.Id) && p.ObjectKey != String.Empty
                            select new { p.Id, p.FileName, d.FileCode }).ToList();
            notes.AddRange(packages.GroupBy(p => new { p.Id, p.FileName })
                .Select(g => String.Format(DisposalProposalConst.NOTE_PACKAGE_KEPT_FORMAT, g.Key.FileName, JoinCodes(g.Select(p => p.FileCode).Distinct()))));
            var missingAipCodes = _khoDbContext.ArchiveDossiers
                .Where(d => documentDossierIds.Contains(d.Id) && d.Status == ArchiveConst.STATUS_ACTIVE && d.AipObjectKey == null).Select(d => d.FileCode).ToList();
            if (missingAipCodes.Count > 0)
            {
                notes.Add(String.Format(DisposalProposalConst.NOTE_AIP_FORMAT, JoinCodes(missingAipCodes)));
            }
            return notes;
        }

        private DisposalProposal GetProposal(int id)
        {
            return _khoDbContext.DisposalProposals.AsNoTracking().FirstOrDefault(p => p.Id == id) ?? throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNotFound);
        }

        // Khoá dòng đề nghị tới hết transaction của người gọi rồi kiểm trạng thái
        private DisposalProposal LockProposal(int id, IReadOnlyList<int> allowedStatuses, int errorCode)
        {
            var proposal = _khoDbContext.DisposalProposals
                .FromSqlInterpolated($"SELECT * FROM [huy].[DisposalProposal] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNotFound);
            if (!allowedStatuses.Contains(proposal.Status))
            {
                throw new UserFriendlyException(errorCode);
            }
            return proposal;
        }

        // Dòng chọn phải thuộc năm danh mục, còn Xem xét hủy, không nằm ở đề nghị khác chưa xong, có cảnh báo thì đã tích xem; báo lỗi kèm mã các dòng vướng
        private List<DisposalListItem> EnsureSelectable(Dictionary<int, bool> selections, int listYear, int? proposalId)
        {
            var listItemIds = selections.Keys.ToList();
            var listItems = _khoDbContext.DisposalListItems.AsNoTracking().Where(i => listItemIds.Contains(i.Id)).OrderBy(i => i.Id).ToList();
            if (listItems.Count != listItemIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorItemNotFound);
            }
            var invalid = listItems.Where(i => i.ListYear != listYear || i.Status != DisposalConst.STATUS_REVIEW).ToList();
            if (invalid.Count > 0)
            {
                ThrowWithCodes(ErrorCodes.DisposalErrorProposalItemInvalid, FindCodes(invalid).Values);
            }
            var takenCodes = (from i in _khoDbContext.DisposalProposalItems
                              join p in _khoDbContext.DisposalProposals on i.ProposalId equals p.Id
                              where listItemIds.Contains(i.ListItemId) && p.Id != proposalId && p.Status != DisposalProposalConst.STATUS_COMPLETED
                              select new { i.ListItemId, p.Code }).ToDictionary(t => t.ListItemId, t => t.Code);
            if (takenCodes.Count > 0)
            {
                ThrowWithCodes(ErrorCodes.DisposalErrorItemInProposal, FindCodes(listItems.Where(i => takenCodes.ContainsKey(i.Id)).ToList())
                    .Select(c => String.Format(DisposalProposalConst.CODE_IN_PROPOSAL_FORMAT, c.Value, takenCodes[c.Key])));
            }
            var warnings = _disposalListService.FindWarnings(listItems);
            var unacknowledged = listItems.Where(i => warnings.ContainsKey(i.Id) && !selections[i.Id]).ToList();
            if (unacknowledged.Count > 0)
            {
                ThrowWithCodes(ErrorCodes.DisposalErrorProposalWarningNotAcknowledged, FindCodes(unacknowledged).Values);
            }
            return listItems;
        }

        private Dictionary<int, string> FindCodes(List<DisposalListItem> listItems)
        {
            return _disposalListService.FindItemViews(listItems).ToDictionary(v => v.Id, v => v.Code);
        }

        private static void ThrowWithCodes(int errorCode, IEnumerable<string> codes)
        {
            throw new UserFriendlyException(errorCode, String.Format(DisposalProposalConst.CODE_LIST_FORMAT, ErrorMessages.GetMessage(errorCode), JoinCodes(codes)));
        }

        private static string JoinCodes(IEnumerable<string> codes)
        {
            var sorted = codes.Order(StringComparer.Ordinal).ToList();
            var shown = String.Join(DisposalProposalConst.LIST_SEPARATOR, sorted.Take(DisposalProposalConst.MESSAGE_CODE_LIMIT));
            return sorted.Count > DisposalProposalConst.MESSAGE_CODE_LIMIT
                ? String.Format(DisposalProposalConst.CODE_MORE_FORMAT, shown, sorted.Count - DisposalProposalConst.MESSAGE_CODE_LIMIT)
                : shown;
        }

        private static Dictionary<int, bool> NormalizeSelections(List<DisposalProposalSelectionDto>? items)
        {
            return (items ?? []).GroupBy(i => i.ListItemId).ToDictionary(g => g.Key, g => g.Any(i => i.WarningAcknowledged));
        }

        private static DisposalProposalItem BuildItem(int proposalId, DisposalListItem listItem, bool warningAcknowledged) => new()
        {
            ProposalId = proposalId,
            ListItemId = listItem.Id,
            DossierId = listItem.DossierId,
            DocumentId = listItem.DocumentId,
            WarningAcknowledged = warningAcknowledged,
        };

        // Dòng của đề nghị xếp theo mã; mã tài liệu bắt đầu bằng mã hồ sơ nên nằm ngay dưới hồ sơ của nó
        private List<DisposalProposalItemDto> BuildItemViews(List<DisposalProposalItem> items)
        {
            var listItemIds = items.Select(i => i.ListItemId).ToList();
            var listItems = _khoDbContext.DisposalListItems.AsNoTracking().Where(i => listItemIds.Contains(i.Id)).ToList();
            var views = _disposalListService.FindItemViews(listItems).ToDictionary(v => v.Id);
            return items.Select(i => new DisposalProposalItemDto
            {
                Id = i.Id,
                ListItem = views[i.ListItemId],
                WarningAcknowledged = i.WarningAcknowledged,
                AppraisalResult = i.AppraisalResult,
                AppraisalResultName = i.AppraisalResult == null ? null : DisposalProposalConst.APPRAISAL_NAMES.GetValueOrDefault(i.AppraisalResult.Value),
                AppraisalNote = i.AppraisalNote,
                ExecuteStatus = i.ExecuteStatus,
                ExecuteStatusName = i.ExecuteStatus == null ? null : DisposalProposalConst.EXECUTE_NAMES.GetValueOrDefault(i.ExecuteStatus.Value),
                ExecuteError = i.ExecuteError,
                ExecutedDate = i.ExecutedDate,
            }).OrderBy(i => i.ListItem.Code, StringComparer.Ordinal).ThenBy(i => i.Id).ToList();
        }

        private static T FillSummary<T>(T view, DisposalProposal proposal, List<DisposalProposalItem> items, Dictionary<string, string> userNames) where T : GetListDisposalProposalDto
        {
            view.Id = proposal.Id;
            view.Code = proposal.Code;
            view.ListYear = proposal.ListYear;
            view.Status = proposal.Status;
            view.StatusName = DisposalProposalConst.STATUS_NAMES.GetValueOrDefault(proposal.Status, String.Empty);
            view.DossierItemCount = items.Count(i => i.DocumentId == null);
            view.DocumentItemCount = items.Count(i => i.DocumentId != null);
            view.AgreedCount = items.Count(i => i.AppraisalResult == DisposalProposalConst.APPRAISAL_AGREED);
            view.DestroyedCount = items.Count(i => i.ExecuteStatus == DisposalProposalConst.EXECUTE_DESTROYED);
            view.CreatedDate = proposal.CreatedDate;
            view.CreatedByName = proposal.CreatedBy == null ? null : userNames.GetValueOrDefault(proposal.CreatedBy);
            view.ProposedDate = proposal.ProposedDate;
            view.ProposedByName = proposal.ProposedBy == null ? null : userNames.GetValueOrDefault(proposal.ProposedBy);
            view.AppraisedDate = proposal.AppraisedDate;
            view.DecisionNo = proposal.DecisionNo;
            view.DecisionDate = proposal.DecisionDate;
            return view;
        }

        // Tên người dùng theo Id, kể cả tài khoản đã xoá mềm (lưu vết giữ vĩnh viễn)
        private Dictionary<string, string> FindUserNames(IEnumerable<string?> userIds)
        {
            var ids = userIds.OfType<string>().Distinct().ToList();
            return _khoDbContext.Users.IgnoreQueryFilters().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.FullName }).ToDictionary(u => u.Id, u => u.FullName);
        }

        // Cắt khoảng trắng, trống thành null, quá dài thì báo kèm tên ô
        private static string? NormalizeText(string? text, string label, int maxLength)
        {
            var value = text?.Trim();
            if (value != null && value.Length > maxLength)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(DisposalProposalConst.TEXT_TOO_LONG_FORMAT, label, maxLength));
            }
            return String.IsNullOrEmpty(value) ? null : value;
        }

        private static async Task<bool> IsPdfAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0 || file.Length > ArchiveConst.MAX_UPLOAD_BYTES
                || !String.Equals(Path.GetExtension(file.FileName), ArchiveConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            await using var stream = file.OpenReadStream();
            var buffer = new byte[PdfSignature.Length];
            var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false);
            return read == buffer.Length && buffer.SequenceEqual(PdfSignature);
        }

        private async Task DeleteObjectQuietlyAsync(string objectKey)
        {
            try
            {
                await _fileStorageExternal.DeleteAsync(objectKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(DeleteObjectQuietlyAsync)} objectKey={objectKey}");
            }
        }
    }
}
