using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Disposal.Dtos.DisposalProposal;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Disposal.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Disposal.Implements
{
    // Thực hiện huỷ theo quyết định (TT05 Đ50.3, NĐ 113 Đ20.3): xoá tệp ở kho file chính và mọi lượt sao lưu còn giữ, giữ dòng dữ liệu để lưu vết.
    // Tệp xoá trước, dữ liệu lưu sau: đứt giữa chừng thì dòng vẫn chưa huỷ, chạy lại xoá tiếp được (xoá tệp không còn không phải lỗi)
    public class DisposalExecutionService : BaseService, IDisposalExecutionService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackupStorageExternal _backupStorageExternal;
        private readonly IBackupService _backupService;
        private readonly IArchiveAipService _archiveAipService;
        private readonly IDocumentFileLinkService _documentFileLinkService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly ISearchIndexService _searchIndexService;

        public DisposalExecutionService(KhoDbContext khoDbContext, IMapper mapper, ILogger<DisposalExecutionService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, IBackupStorageExternal backupStorageExternal, IBackupService backupService, IArchiveAipService archiveAipService,
            IDocumentFileLinkService documentFileLinkService, IPreservationEventService preservationEventService, IBackgroundTaskService backgroundTaskService,
            ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _backupStorageExternal = backupStorageExternal;
            _backupService = backupService;
            _archiveAipService = archiveAipService;
            _documentFileLinkService = documentFileLinkService;
            _preservationEventService = preservationEventService;
            _backgroundTaskService = backgroundTaskService;
            _searchIndexService = searchIndexService;
        }

        // Đưa việc huỷ vào tác vụ nền sau khi gõ lại đúng mã đề nghị; đề nghị Đang huỷ còn dòng lỗi thì chạy lại chỉ các dòng chưa huỷ
        public int Execute(int id, ExecuteDisposalProposalDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Execute)} id={id}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var existingTaskId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == userId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_DISPOSAL_EXECUTE)
                .Select(t => (int?)t.Id).FirstOrDefault();
            if (existingTaskId != null)
            {
                return existingTaskId.Value;
            }
            var proposal = _khoDbContext.DisposalProposals.AsNoTracking().FirstOrDefault(p => p.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNotFound);
            if (!DisposalProposalConst.EXECUTABLE_STATUSES.Contains(proposal.Status))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorProposalNotDecided);
            }
            if (!String.Equals(dto.ConfirmCode?.Trim(), proposal.Code, StringComparison.Ordinal))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorConfirmCodeMismatch);
            }
            if (_khoDbContext.BackupRuns.Any(r => r.Status == BackupConst.STATUS_RUNNING))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunning);
            }
            // Còn lượt sao lưu giữ tệp mà không nối được bộ thứ hai thì huỷ xong vẫn còn bản sao: không cho chạy
            if (!_backupStorageExternal.IsConfigured && _khoDbContext.BackupRuns.Any(r => r.PurgedDate == null && r.BackupPrefix != null))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorSecondaryNotConfigured);
            }
            // Chung khoá độc quyền với phục hồi tệp: phục hồi chạy cùng lúc có thể chép lại tệp vừa huỷ. Khoá này cũng chặn hai lượt huỷ cùng lúc
            // cùng ghi lại manifest của một lượt sao lưu
            var taskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_DISPOSAL_EXECUTE, DisposalProposalConst.REF_TYPE,
                id.ToString(CultureInfo.InvariantCulture), dto.RequestId, new DisposalExecuteTaskParametersDto { ProposalId = id }, BackupConst.EXCLUSIVE_KEY_RESTORE);
            // Tác vụ có thể đã chạy và ghi cùng dòng đề nghị nên chỉ đổi đúng cột này
            _khoDbContext.DisposalProposals.Where(p => p.Id == id).ExecuteUpdate(s => s.SetProperty(p => p.BackgroundTaskId, taskId));
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DisposalProposalConst.AUDIT_EXECUTE_FORMAT, proposal.Code), null, new { BackgroundTaskId = taskId });
            _khoDbContext.SaveChanges();
            return taskId;
        }

        // Huỷ từng dòng Đồng ý chưa huỷ, mỗi dòng một SaveChanges, lỗi một dòng không chặn dòng khác; hồ sơ trước tài liệu lẻ. Xong thì dựng lại
        // AIP của hồ sơ còn lưu có tài liệu bị huỷ; mọi dòng đã huỷ thì đề nghị Đã huỷ xong, còn dòng lỗi thì ở Đang huỷ
        public async Task<DisposalExecuteResultDto> RunFromTask(int proposalId, string userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(RunFromTask)} proposalId={proposalId}, userId={userId}");
            var proposal = _khoDbContext.DisposalProposals.AsNoTracking().First(p => p.Id == proposalId);
            var result = new DisposalExecuteResultDto { ProposalId = proposalId };
            if (!DisposalProposalConst.EXECUTABLE_STATUSES.Contains(proposal.Status))
            {
                return result;
            }
            var startedDate = GetVietnamTime();
            _khoDbContext.DisposalProposals.Where(p => p.Id == proposalId).ExecuteUpdate(s => s
                .SetProperty(p => p.Status, DisposalProposalConst.STATUS_EXECUTING)
                .SetProperty(p => p.ExecutedBy, userId)
                .SetProperty(p => p.ModifiedBy, userId)
                .SetProperty(p => p.ModifiedDate, startedDate));
            var itemIds = _khoDbContext.DisposalProposalItems
                .Where(i => i.ProposalId == proposalId && i.AppraisalResult == DisposalProposalConst.APPRAISAL_AGREED
                    && (i.ExecuteStatus == null || i.ExecuteStatus != DisposalProposalConst.EXECUTE_DESTROYED))
                .OrderBy(i => i.DocumentId == null ? 0 : 1).ThenBy(i => i.Id).Select(i => i.Id).ToList();
            for (var index = 0; index < itemIds.Count; index++)
            {
                var itemId = itemIds[index];
                try
                {
                    var item = _khoDbContext.DisposalProposalItems.First(i => i.Id == itemId);
                    var listItem = _khoDbContext.DisposalListItems.First(i => i.Id == item.ListItemId);
                    var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == item.DossierId);
                    var document = item.DocumentId == null ? null : _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().First(x => x.Id == item.DocumentId);
                    var detail = String.Format(CultureInfo.InvariantCulture, DisposalProposalConst.DESTROY_DETAIL_FORMAT, proposal.DecisionNo, proposal.DecisionDate, proposal.Code);
                    // Tài liệu đã mất theo hồ sơ chứa nó (huỷ ở dòng trước hoặc đề nghị khác): chỉ ghi kết quả dòng
                    if (document == null || (dossier.Status != ArchiveConst.STATUS_DESTROYED && !document.Deleted))
                    {
                        if (listItem.Status != DisposalConst.STATUS_REVIEW || (document == null && dossier.Status != ArchiveConst.STATUS_DISPOSAL_REVIEW))
                        {
                            throw new UserFriendlyException(ErrorCodes.DisposalErrorItemNotReview);
                        }
                        // Lần dựng đang chạy sẽ ghi một gói AIP mới sau khi đã xoá
                        if (_archiveAipService.IsBuildTaskRunning(dossier.Id))
                        {
                            throw new UserFriendlyException(ErrorCodes.DisposalErrorAipBuilding);
                        }
                        AccessionPackage? package = null;
                        if (document == null)
                        {
                            // ZIP gói nộp chứa hồ sơ: chỉ xoá khi mọi hồ sơ khác của gói đã huỷ / không tiếp nhận; ObjectKey trống là đã xoá
                            package = _khoDbContext.AccessionPackages
                                .Where(p => p.ObjectKey != String.Empty && (p.Id == dossier.AccessionPackageId || p.DossierId == dossier.Id)).FirstOrDefault();
                            if (package != null && _khoDbContext.ArchiveDossiers.Any(d => d.Id != dossier.Id && (d.AccessionPackageId == package.Id || d.Id == package.DossierId)
                                && d.Status != ArchiveConst.STATUS_DESTROYED && d.Status != ArchiveConst.STATUS_REJECTED))
                            {
                                package = null;
                            }
                        }
                        // Xoá tệp hiện hành + mọi phiên bản của văn bản, bản đã ký trong lô ký lại, bản sao đã cấp, mọi bản AIP của hồ sơ (gói AIP chứa cả
                        // tệp của tài liệu lẻ), ZIP gói nộp nếu cả gói đã huỷ; ở kho file chính và các lượt sao lưu cũ, lượt mới nhất giữ một bản
                        var documents = _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().AsNoTracking()
                            .Where(x => x.DossierId == dossier.Id && (document == null || x.Id == document.Id)).Select(x => new { x.Id, x.ObjectKey }).ToList();
                        var documentIds = documents.Select(x => x.Id).ToList();
                        var keys = documents.Select(x => x.ObjectKey)
                            .Concat(_khoDbContext.ArchiveDocumentVersions.Where(v => documentIds.Contains(v.DocumentId)).Select(v => v.ObjectKey).ToList())
                            .Concat((from si in _khoDbContext.SystemSigningItems
                                     join f in _khoDbContext.SigningBatchFiles.IgnoreQueryFilters() on si.SigningBatchFileId equals f.Id
                                     where si.RefType == SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT && documentIds.Contains(si.RefId)
                                     select f.SignedObjectKey).ToList())
                            .Where(k => !String.IsNullOrEmpty(k)).Select(k => k!).Distinct().ToList();
                        var usageCopies = _khoDbContext.UsageCopies.IgnoreQueryFilters()
                            .Where(c => c.PurgedDate == null && ((c.DocumentId != null && documentIds.Contains(c.DocumentId.Value))
                                || (document == null && c.DocumentId == null && c.DossierId == dossier.Id)))
                            .ToList();
                        keys.AddRange(usageCopies.SelectMany(c => new[] { c.ObjectKey, c.SignedObjectKey, c.PackageObjectKey })
                            .Where(k => !String.IsNullOrEmpty(k) && !keys.Contains(k)).Select(k => k!).Distinct());
                        // Mỗi văn bản có tệp riêng; phòng dữ liệu cũ trỏ chung một tệp thì không xoá tệp mà văn bản khác còn dùng
                        var otherDocuments = from x in _khoDbContext.ArchiveDocuments
                                             join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                                             where !documentIds.Contains(x.Id) && d.Status != ArchiveConst.STATUS_DESTROYED
                                             select x;
                        var sharedKeys = otherDocuments.Where(x => keys.Contains(x.ObjectKey)).Select(x => x.ObjectKey)
                            .Concat(from v in _khoDbContext.ArchiveDocumentVersions
                                    join x in otherDocuments on v.DocumentId equals x.Id
                                    where keys.Contains(v.ObjectKey)
                                    select v.ObjectKey)
                            .ToHashSet();
                        keys.RemoveAll(sharedKeys.Contains);
                        if (package != null)
                        {
                            keys.Add(package.ObjectKey);
                        }
                        var aipPrefix = String.Format(ArchiveConst.AIP_PREFIX_FORMAT, dossier.Id);

                        foreach (var key in keys)
                        {
                            await _fileStorageExternal.DeleteAsync(key);
                        }
                        await _fileStorageExternal.DeleteByPrefixAsync(aipPrefix);
                        // Hàm xoá của kho file chỉ ghi log khi lỗi nên phải hỏi lại: còn tệp thì dòng chưa được coi là đã huỷ
                        foreach (var key in keys)
                        {
                            if (await _fileStorageExternal.ExistsAsync(key))
                            {
                                throw new UserFriendlyException(ErrorCodes.DisposalErrorFileNotDeleted);
                            }
                        }
                        await foreach (var _ in _fileStorageExternal.ListAsync(aipPrefix))
                        {
                            throw new UserFriendlyException(ErrorCodes.DisposalErrorFileNotDeleted);
                        }
                        _searchIndexService.RemoveDestroyedDocuments(documentIds);
                        var keptBackupCount = await _backupService.RemoveObjectsExceptLatestAsync(keys, aipPrefix);
                        var now = GetVietnamTime();
                        foreach (var copy in usageCopies)
                        {
                            copy.Status = UsageCopyConst.STATUS_PURGED;
                            copy.PurgedDate = now;
                            copy.ModifiedBy = userId;
                            copy.ModifiedDate = now;
                        }
                        if (document == null)
                        {
                            // Giữ dòng đặc tả và dòng văn bản để lưu vết (TT05 Đ50.3b). Dòng tài liệu lẻ của hồ sơ còn Xem xét hủy thì đóng theo, trừ dòng đang ở
                            // đề nghị chưa xong (đề nghị đó tự ghi kết quả)
                            var withDossierNote = String.Format(DisposalProposalConst.DESTROY_WITH_DOSSIER_FORMAT, dossier.FileCode);
                            var openDocumentItems = _khoDbContext.DisposalListItems
                                .Where(i => i.DossierId == dossier.Id && i.DocumentId != null && i.Status == DisposalConst.STATUS_REVIEW
                                    && !(from p in _khoDbContext.DisposalProposals
                                         join pi in _khoDbContext.DisposalProposalItems on p.Id equals pi.ProposalId
                                         where pi.ListItemId == i.Id && p.Status != DisposalProposalConst.STATUS_COMPLETED
                                         select pi.Id).Any())
                                .ToList();
                            foreach (var openItem in openDocumentItems)
                            {
                                MarkDestroyed(openItem, withDossierNote, userId);
                            }
                            dossier.Status = ArchiveConst.STATUS_DESTROYED;
                            dossier.AipObjectKey = null;
                            dossier.AipSha256 = null;
                            dossier.AipSealedDate = null;
                            dossier.AipOutdated = false;
                            dossier.ModifiedBy = userId;
                            dossier.ModifiedDate = GetVietnamTime();
                        }
                        else
                        {
                            // Xoá mềm văn bản, trừ số văn bản và số trang của hồ sơ để đặc tả khớp phần còn lại (kiểm toàn vẹn so hai số này); gói AIP phải dựng lại
                            var pageText = (from v in _khoDbContext.ArchiveDocumentDatas
                                            join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                            where v.DocumentId == document.Id && f.Code == ArchiveConst.ELEMENT_NUMBER_OF_PAGE
                                            select v.Value).FirstOrDefault();
                            var pages = int.TryParse(pageText, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;
                            document.Deleted = true;
                            document.DeletedBy = userId;
                            document.DeletedDate = now;
                            dossier.TotalDoc = Math.Max(0, dossier.TotalDoc - 1);
                            dossier.NumberOfPage = Math.Max(0, dossier.NumberOfPage - pages);
                            dossier.AipObjectKey = null;
                            dossier.AipSha256 = null;
                            dossier.AipSealedDate = null;
                            dossier.AipOutdated = true;
                            dossier.ModifiedBy = userId;
                            dossier.ModifiedDate = now;
                        }
                        if (package != null)
                        {
                            package.ObjectKey = String.Empty;
                            package.ModifiedBy = userId;
                            package.ModifiedDate = GetVietnamTime();
                        }
                        _documentFileLinkService.RemoveByDestroyed(dossier.Id, document?.Id, userId);
                        _searchIndexService.Enqueue(dossier.Id);
                        _preservationEventService.Add(dossier.Id, document == null ? PreservationEventConst.OBJECT_DOSSIER : PreservationEventConst.OBJECT_DOCUMENT,
                            document?.Id ?? dossier.Id, PreservationEventConst.TYPE_DELETION, String.Format(DisposalProposalConst.EVENT_DESTROY_FORMAT, detail, keys.Count, keptBackupCount),
                            PreservationEventConst.OUTCOME_SUCCESS, userId);
                    }
                    MarkDestroyed(listItem, detail, userId);
                    item.ExecuteStatus = DisposalProposalConst.EXECUTE_DESTROYED;
                    item.ExecuteError = null;
                    item.ExecutedDate = GetVietnamTime();
                    _khoDbContext.SaveChanges();
                    result.DestroyedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(RunFromTask)} proposalId={proposalId}, itemId={itemId}");
                    // Bỏ thay đổi dở của dòng lỗi để lần lưu của dòng sau không ghi theo
                    _khoDbContext.ChangeTracker.Clear();
                    var message = ex is UserFriendlyException ? ex.Message : DisposalProposalConst.EXECUTE_ERROR_MESSAGE;
                    _khoDbContext.DisposalProposalItems.Where(i => i.Id == itemId).ExecuteUpdate(s => s
                        .SetProperty(i => i.ExecuteStatus, DisposalProposalConst.EXECUTE_ERROR)
                        .SetProperty(i => i.ExecuteError, message));
                    result.ErrorCount++;
                }
                await progress.ReportAsync((index + 1) * 100 / itemIds.Count,
                    String.Format(DisposalProposalConst.PROGRESS_EXECUTE_FORMAT, index + 1, itemIds.Count, result.ErrorCount));
            }
            // Dựng lại AIP của hồ sơ Đang lưu có tài liệu đã huỷ theo đề nghị mà gói chưa có. Dựng lỗi không làm hỏng việc huỷ: hồ sơ còn cờ
            // AipOutdated để cập nhật AIP sau
            var dossierIds = (from i in _khoDbContext.DisposalProposalItems
                              join d in _khoDbContext.ArchiveDossiers on i.DossierId equals d.Id
                              where i.ProposalId == proposalId && i.DocumentId != null && i.ExecuteStatus == DisposalProposalConst.EXECUTE_DESTROYED
                                  && d.Status == ArchiveConst.STATUS_ACTIVE && d.AipOutdated && d.AipObjectKey == null
                              select d.Id).Distinct().ToList();
            foreach (var dossierId in dossierIds.Where(dossierId => !_archiveAipService.IsBuildTaskRunning(dossierId)))
            {
                try
                {
                    await _archiveAipService.BuildAsync(dossierId, userId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(RunFromTask)} proposalId={proposalId}, dossierId={dossierId}");
                    _khoDbContext.ChangeTracker.Clear();
                    result.AipErrorCount++;
                }
            }

            var finishedDate = GetVietnamTime();
            var isCompleted = !_khoDbContext.DisposalProposalItems.Any(i => i.ProposalId == proposalId && i.AppraisalResult == DisposalProposalConst.APPRAISAL_AGREED
                && (i.ExecuteStatus == null || i.ExecuteStatus != DisposalProposalConst.EXECUTE_DESTROYED));
            if (isCompleted)
            {
                _khoDbContext.DisposalProposals.Where(p => p.Id == proposalId).ExecuteUpdate(s => s
                    .SetProperty(p => p.Status, DisposalProposalConst.STATUS_COMPLETED)
                    .SetProperty(p => p.ExecutedDate, finishedDate)
                    .SetProperty(p => p.ModifiedDate, finishedDate));
            }
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_PROPOSAL, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(DisposalProposalConst.AUDIT_EXECUTED_FORMAT, proposal.Code, result.DestroyedCount, result.ErrorCount)
                    + (result.DestroyedCount > 0 ? DisposalProposalConst.NOTE_SEPARATOR + DisposalProposalConst.NOTE_DATABASE_BACKUP : String.Empty),
                new { proposal.Status }, new { Status = isCompleted ? DisposalProposalConst.STATUS_COMPLETED : DisposalProposalConst.STATUS_EXECUTING, Result = result }, userId);
            _khoDbContext.SaveChanges();
            return result;
        }

        private void MarkDestroyed(DisposalListItem listItem, string note, string userId)
        {
            var now = GetVietnamTime();
            listItem.Status = DisposalConst.STATUS_DESTROYED;
            listItem.HandledBy = userId;
            listItem.HandledDate = now;
            listItem.HandleNote = note;
            listItem.ModifiedBy = userId;
            listItem.ModifiedDate = now;
        }
    }
}
