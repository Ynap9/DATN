using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.SearchIndex;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Search;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class SearchIndexService : BaseService, ISearchIndexService
    {
        private readonly ISearchExternal _searchExternal;
        private readonly IPdfTextExternal _pdfTextExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackupService _backupService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly INotificationService _notificationService;

        public SearchIndexService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchIndexService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISearchExternal searchExternal, IPdfTextExternal pdfTextExternal, IFileStorageExternal fileStorageExternal, IBackupService backupService,
            IBackgroundTaskService backgroundTaskService, INotificationService notificationService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _searchExternal = searchExternal;
            _pdfTextExternal = pdfTextExternal;
            _fileStorageExternal = fileStorageExternal;
            _backupService = backupService;
            _backgroundTaskService = backgroundTaskService;
            _notificationService = notificationService;
        }

        // Không SaveChanges, người gọi lưu cùng thay đổi của hồ sơ: việc lỗi thì không có dòng thừa, việc xong thì không sót dòng
        public void Enqueue(int dossierId)
        {
            var now = GetVietnamTime();
            _khoDbContext.SearchOutboxes.Add(new SearchOutbox
            {
                DossierId = dossierId,
                CreatedDate = now,
                NextAttemptDate = now,
            });
        }

        // Xoá cứng ngay chữ của văn bản bị huỷ, không chờ lần lưu của người gọi: như tệp, chữ phải mất trước khi dòng được ghi là đã huỷ.
        // Máy chủ tìm kiếm hỏng thì không chặn việc huỷ, hồ sơ đã vào hàng đợi nên lượt sau gỡ tiếp
        public void RemoveDestroyedDocuments(List<int> documentIds)
        {
            _logger.LogInformation($"{nameof(RemoveDestroyedDocuments)} documentIds={JsonSerializer.Serialize(documentIds)}");
            _khoDbContext.DocumentPageTexts.Where(t => documentIds.Contains(t.DocumentId)).ExecuteDelete();
            if (!_searchExternal.IsConfigured)
            {
                return;
            }
            try
            {
                _searchExternal.DeleteDocumentPages(documentIds);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(RemoveDestroyedDocuments)} documentIds={JsonSerializer.Serialize(documentIds)}");
            }
        }

        // Mỗi hồ sơ lấy trạng thái mới nhất trong DB nên nhiều dòng chỉ làm một lần. Dừng khi đang sao lưu vì tác vụ này có ghi DB
        public async Task IndexQueuedDossiers()
        {
            if (!_searchExternal.IsConfigured || _backupService.IsWriteLocked())
            {
                return;
            }
            // Khoá theo phiên nên kết nối phải mở suốt lượt
            _khoDbContext.Database.OpenConnection();
            var locked = false;
            try
            {
                locked = TryLockQueue();
                if (!locked)
                {
                    var blockedSince = FindBlockedSince();
                    var notifiedFrom = GetVietnamTime().AddMinutes(-SearchIndexConst.BLOCKED_NOTIFY_INTERVAL_MINUTES);
                    if (blockedSince != null
                        && !_khoDbContext.UserNotifications.Any(n => n.Type == NotificationConst.TYPE_SEARCH_QUEUE_BLOCKED && n.CreatedDate > notifiedFrom))
                    {
                        _logger.LogWarning($"{nameof(IndexQueuedDossiers)} blockedSince={blockedSince}");
                        await _notificationService.NotifyAsync(new NotifyRequestDto
                        {
                            Type = NotificationConst.TYPE_SEARCH_QUEUE_BLOCKED,
                            IncludeAdmins = true,
                            Body = String.Format(CultureInfo.InvariantCulture, SearchIndexConst.BLOCKED_BODY_FORMAT,
                                _khoDbContext.SearchOutboxes.Select(o => o.DossierId).Distinct().Count(), blockedSince),
                        });
                    }
                    return;
                }
                try
                {
                    _searchExternal.Check();
                }
                catch (Exception ex)
                {
                    // Máy chủ tìm kiếm tắt thì hàng đợi nằm chờ, không tính là lần lỗi của hồ sơ
                    _logger.LogWarning(ex, $"{nameof(IndexQueuedDossiers)}");
                    return;
                }
                if (!_searchExternal.PageIndexExists())
                {
                    // Chỉ mục mới (lần đầu hoặc máy chủ mất dữ liệu) thì nạp mọi hồ sơ đang lưu. Ghi hàng đợi trước khi tạo: hỏng giữa
                    // chừng thì lượt sau làm lại, không sót
                    foreach (var dossierId in _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE).Select(d => d.Id).ToList())
                    {
                        Enqueue(dossierId);
                    }
                    _khoDbContext.SaveChanges();
                    _searchExternal.CreatePageIndex();
                }
                while (true)
                {
                    var now = GetVietnamTime();
                    var rows = _khoDbContext.SearchOutboxes.AsNoTracking().Where(o => o.NextAttemptDate <= now)
                        .OrderBy(o => o.Id).Take(SearchIndexConst.QUEUE_BATCH_SIZE).ToList();
                    if (rows.Count == 0)
                    {
                        return;
                    }
                    foreach (var dossierRows in rows.GroupBy(o => o.DossierId))
                    {
                        if (_backupService.IsWriteLocked())
                        {
                            return;
                        }
                        // Chỉ xoá đúng các dòng đã đọc: hồ sơ đổi tiếp trong lúc đang làm thì dòng mới còn lại cho lượt sau
                        var rowIds = dossierRows.Select(o => o.Id).ToList();
                        try
                        {
                            await IndexDossierAsync(dossierRows.Key);
                            _khoDbContext.SearchOutboxes.Where(o => rowIds.Contains(o.Id)).ExecuteDelete();
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"{nameof(IndexQueuedDossiers)} dossierId={dossierRows.Key}");
                            var attempts = dossierRows.Max(o => o.Attempts) + 1;
                            var nextAttemptDate = GetVietnamTime().AddMinutes(RetryDelayMinutes(attempts));
                            var error = ex is UserFriendlyException ? StringUtils.Truncate(ex.Message, SearchIndexConst.LAST_ERROR_MAX_LENGTH) : SearchIndexConst.ERROR_SAVE;
                            _khoDbContext.SearchOutboxes.Where(o => rowIds.Contains(o.Id)).ExecuteUpdate(s => s
                                .SetProperty(o => o.Attempts, attempts)
                                .SetProperty(o => o.NextAttemptDate, nextAttemptDate)
                                .SetProperty(o => o.LastError, error));
                        }
                        _khoDbContext.ChangeTracker.Clear();
                    }
                    _logger.LogInformation($"{nameof(IndexQueuedDossiers)} rows={rows.Count}");
                }
            }
            finally
            {
                if (locked)
                {
                    UnlockQueue();
                }
                _khoDbContext.Database.CloseConnection();
            }
        }

        // Bắt trường hợp có chỗ đổi hồ sơ mà không báo hàng đợi, hoặc chỉ mục bị sửa từ bên ngoài
        public void Reconcile()
        {
            if (!_searchExternal.IsConfigured || _backupService.IsWriteLocked() || !_searchExternal.PageIndexExists())
            {
                return;
            }
            var indexed = _searchExternal.FindDocumentStates().ToDictionary(state => state.Page.DocumentId);
            var pageCounts = _khoDbContext.DocumentPageTexts.GroupBy(t => t.DocumentId).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(g => g.Key, g => g.Count);
            var expected = (from x in _khoDbContext.ArchiveDocuments
                            join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                            join t in _khoDbContext.DocumentTypes.IgnoreQueryFilters() on x.DocumentTypeId equals t.Id into types
                            from t in types.DefaultIfEmpty()
                            where d.Status == ArchiveConst.STATUS_ACTIVE && d.Mode != ArchiveConst.MODE_SECRET && !FindSecretDocumentIds().Contains(x.Id)
                            select new
                            {
                                x.Id,
                                x.DossierId,
                                x.DocumentTypeId,
                                TypeName = t != null ? t.Name : null,
                                d.GroupId,
                                d.Status,
                                d.Mode,
                                d.PublishLevel,
                                d.PublishNationalityScope,
                                d.PublishOrganizationScope,
                                d.ModifiedDate,
                            }).ToList();

            var expectedIds = expected.Select(x => x.Id).ToHashSet();
            var dossierIds = indexed.Values.Where(state => !expectedIds.Contains(state.Page.DocumentId)).Select(state => state.Page.DossierId).ToHashSet();
            foreach (var document in expected)
            {
                var state = indexed.GetValueOrDefault(document.Id);
                var page = state?.Page;
                if (page == null || state!.PageCount != pageCounts.GetValueOrDefault(document.Id)
                    || page.DossierId != document.DossierId || page.GroupId != document.GroupId
                    || page.DocumentTypeId != document.DocumentTypeId || page.TypeName != document.TypeName
                    || page.Status != document.Status || page.Mode != document.Mode || page.PublishLevel != document.PublishLevel
                    || page.NationalityScope != document.PublishNationalityScope || page.OrganizationScope != document.PublishOrganizationScope
                    || page.SourceDate != document.ModifiedDate)
                {
                    dossierIds.Add(document.DossierId);
                }
            }
            dossierIds.ExceptWith(_khoDbContext.SearchOutboxes.Select(o => o.DossierId).Distinct().ToList());
            foreach (var dossierId in dossierIds)
            {
                Enqueue(dossierId);
            }
            _khoDbContext.SaveChanges();
            _logger.LogInformation($"{nameof(Reconcile)} documents={expected.Count}, indexed={indexed.Count}, dossierIds={JsonSerializer.Serialize(dossierIds)}");
        }

        public ViewSearchIndexStatusDto FindStatus()
        {
            _logger.LogInformation(nameof(FindStatus));
            var status = new ViewSearchIndexStatusDto
            {
                State = SearchIndexConst.STATE_NOT_CONFIGURED,
                BlockedSince = FindBlockedSince(),
                WaitingDossierCount = _khoDbContext.SearchOutboxes.Select(o => o.DossierId).Distinct().Count(),
                OcrPageCount = _khoDbContext.DocumentPageTexts.Count(t => t.Source == SearchIndexConst.TEXT_SOURCE_NONE || t.Source == SearchIndexConst.TEXT_SOURCE_BROKEN),
                Rebuild = _khoDbContext.BackgroundTasks.Where(t => t.Kind == BackgroundTaskConst.KIND_SEARCH_REBUILD)
                    .OrderByDescending(t => t.Id)
                    .Select(t => new ViewSearchRebuildDto
                    {
                        BackgroundTaskId = t.Id,
                        Status = t.Status,
                        Progress = t.Progress,
                        ProgressText = t.ProgressText,
                        ErrorMessage = t.ErrorMessage,
                        CreatedDate = t.CreatedDate,
                        FinishedDate = t.FinishedDate,
                    }).FirstOrDefault(),
            };
            if (!_searchExternal.IsConfigured)
            {
                return status;
            }
            try
            {
                status.State = SearchIndexConst.STATE_NO_INDEX;
                if (_searchExternal.PageIndexExists())
                {
                    var size = _searchExternal.CountPages();
                    status.DossierCount = size.DossierCount;
                    status.PageCount = size.PageCount;
                    status.State = SearchIndexConst.STATE_ACTIVE;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(FindStatus)}");
                status.State = SearchIndexConst.STATE_UNAVAILABLE;
            }
            return status;
        }

        // Mỗi hồ sơ một dòng, lấy dòng hàng đợi thử nhiều lần nhất
        public PagingResult<ViewSearchIndexErrorDto> FindErrorPaging(FindPagingSearchIndexErrorDto dto)
        {
            _logger.LogInformation($"{nameof(FindErrorPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = from o in _khoDbContext.SearchOutboxes
                        join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on o.DossierId equals d.Id into dossiers
                        from d in dossiers.DefaultIfEmpty()
                        where o.Attempts > 0
                            && !_khoDbContext.SearchOutboxes.Any(other => other.DossierId == o.DossierId
                                && (other.Attempts > o.Attempts || (other.Attempts == o.Attempts && other.Id > o.Id)))
                        orderby o.Attempts descending, o.Id
                        select new { o.DossierId, FileCode = d != null ? d.FileCode : null, o.LastError, o.Attempts, o.NextAttemptDate };
            var now = GetVietnamTime();
            return new PagingResult<ViewSearchIndexErrorDto>
            {
                Items = query.Paging(dto).AsEnumerable().Select(o => new ViewSearchIndexErrorDto
                {
                    DossierId = o.DossierId,
                    FileCode = o.FileCode,
                    ErrorMessage = o.LastError,
                    Attempts = o.Attempts,
                    LastAttemptDate = o.NextAttemptDate <= now ? null : o.NextAttemptDate.AddMinutes(-RetryDelayMinutes(o.Attempts)),
                }).ToList(),
                TotalItems = query.Count(),
            };
        }

        // Chỉ văn bản được đưa lên tìm kiếm: chữ của văn bản Mật có thể còn trong bảng nhưng không được hiện
        public PagingResult<ViewSearchIndexPageDto> FindPagePaging(FindPagingSearchIndexPageDto dto)
        {
            _logger.LogInformation($"{nameof(FindPagePaging)} source={dto.Source}, page={dto.PageNumber}, size={dto.PageSize}");
            var query = from t in _khoDbContext.DocumentPageTexts
                        join x in _khoDbContext.ArchiveDocuments on t.DocumentId equals x.Id
                        join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                        where d.Status == ArchiveConst.STATUS_ACTIVE && d.Mode != ArchiveConst.MODE_SECRET && !FindSecretDocumentIds().Contains(x.Id)
                            && (dto.Source == null || t.Source == dto.Source)
                            && (String.IsNullOrEmpty(dto.Keyword) || d.FileCode.Contains(dto.Keyword) || x.DocId.Contains(dto.Keyword))
                        orderby x.DossierId descending, x.Id, t.PageNumber
                        select new ViewSearchIndexPageDto
                        {
                            Id = t.Id,
                            DossierId = d.Id,
                            FileCode = d.FileCode,
                            DocumentId = x.Id,
                            DocId = x.DocId,
                            Subject = (from v in _khoDbContext.ArchiveDocumentDatas
                                       join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                       where v.DocumentId == x.Id && f.Code == ArchiveConst.ELEMENT_SUBJECT
                                       select v.Value).FirstOrDefault(),
                            PageNumber = t.PageNumber,
                            Text = t.Text,
                            Source = t.Source,
                            CreatedDate = t.CreatedDate,
                        };
            return new PagingResult<ViewSearchIndexPageDto>
            {
                Items = query.Paging(dto).ToList(),
                TotalItems = query.Count(),
            };
        }

        // Hồ sơ không Mật vẫn có thể có văn bản Mật
        private IQueryable<int> FindSecretDocumentIds()
        {
            return from v in _khoDbContext.ArchiveDocumentDatas
                   join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                   where f.Code == ArchiveConst.ELEMENT_MODE && v.Value == ArchiveConst.MODE_SECRET
                   select v.DocumentId;
        }

        // Chỉ dời giờ thử về hiện tại, tác vụ mỗi phút sẽ làm
        public void Retry(int dossierId)
        {
            _logger.LogInformation($"{nameof(Retry)} dossierId={dossierId}");
            var now = GetVietnamTime();
            _khoDbContext.SearchOutboxes.Where(o => o.DossierId == dossierId && o.NextAttemptDate > now)
                .ExecuteUpdate(s => s.SetProperty(o => o.NextAttemptDate, now));
        }

        public int StartRebuild(StartSearchRebuildDto dto)
        {
            _logger.LogInformation($"{nameof(StartRebuild)} dto={JsonSerializer.Serialize(dto)}");
            // Bấm lại cùng RequestId (lỗi mạng) trả lượt cũ, không ghi AuditLog lần nữa
            var currentUserId = getCurrentUserId();
            var existingTaskId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_SEARCH_REBUILD)
                .Select(t => (int?)t.Id)
                .FirstOrDefault();
            if (existingTaskId != null)
            {
                return existingTaskId.Value;
            }
            if (!_searchExternal.IsConfigured)
            {
                throw new UserFriendlyException(ErrorCodes.SearchIndexErrorUnavailable);
            }
            try
            {
                _searchExternal.Check();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(StartRebuild)}");
                throw new UserFriendlyException(ErrorCodes.SearchIndexErrorUnavailable);
            }
            var taskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SEARCH_REBUILD, SearchIndexConst.REF_TYPE_REBUILD,
                SearchIndexConst.REF_ID_ALL, dto.RequestId, new { }, SearchIndexConst.REBUILD_EXCLUSIVE_KEY);
            AddAuditLog(AuditLogConstants.ACTION_SEARCH_INDEX_REBUILD, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(SearchIndexConst.AUDIT_REBUILD_FORMAT, taskId), null, new { BackgroundTaskId = taskId });
            _khoDbContext.SaveChanges();
            return taskId;
        }

        // Nạp đủ vào bản mới rồi mới chuyển sang, trong lúc đó vẫn tìm trên bản cũ. Giữ khoá hàng đợi suốt lượt để hồ sơ đổi giữa chừng
        // được cập nhật vào bản mới. Không dừng khi đang sao lưu vì lượt sao lưu chờ tác vụ này xong
        public async Task<SearchRebuildResultDto> RebuildFromJob(IBackgroundTaskProgress progress)
        {
            _logger.LogInformation(nameof(RebuildFromJob));
            _khoDbContext.Database.OpenConnection();
            var locked = false;
            try
            {
                locked = TryLockQueue();
                while (!locked)
                {
                    await progress.ReportAsync(0, SearchIndexConst.PROGRESS_WAITING);
                    await Task.Delay(TimeSpan.FromSeconds(SearchIndexConst.LOCK_POLL_SECONDS));
                    locked = TryLockQueue();
                }
                // Bản dở của lượt trước bị ngắt giữa chừng
                _searchExternal.DeleteUnusedPageIndexes();
                var dossiers = _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE).OrderBy(d => d.Id)
                    .Select(d => new { d.Id, DocumentCount = _khoDbContext.ArchiveDocuments.Count(x => x.DossierId == d.Id) }).ToList();
                var result = new SearchRebuildResultDto { DossierCount = dossiers.Count };
                var total = dossiers.Sum(d => d.DocumentCount);
                var indexName = _searchExternal.CreateRebuildIndex(GetVietnamTime());
                foreach (var dossier in dossiers)
                {
                    try
                    {
                        await IndexDossierAsync(dossier.Id, indexName);
                    }
                    // Chỉ bỏ qua hồ sơ hỏng tệp. Lỗi khác (máy chủ tìm kiếm, DB) thì dừng cả lượt, không chuyển sang bản thiếu dữ liệu
                    catch (UserFriendlyException ex)
                    {
                        _logger.LogWarning(ex, $"{nameof(RebuildFromJob)} dossierId={dossier.Id}");
                        _khoDbContext.ChangeTracker.Clear();
                        result.ErrorCount++;
                        var now = GetVietnamTime();
                        _khoDbContext.SearchOutboxes.Add(new SearchOutbox
                        {
                            DossierId = dossier.Id,
                            CreatedDate = now,
                            Attempts = 1,
                            NextAttemptDate = now.AddMinutes(RetryDelayMinutes(1)),
                            LastError = StringUtils.Truncate(ex.Message, SearchIndexConst.LAST_ERROR_MAX_LENGTH),
                        });
                        _khoDbContext.SaveChanges();
                    }
                    _khoDbContext.ChangeTracker.Clear();
                    result.DocumentCount += dossier.DocumentCount;
                    await progress.ReportAsync(total == 0 ? 0 : result.DocumentCount * 100 / total,
                        String.Format(CultureInfo.GetCultureInfo("vi-VN"), SearchIndexConst.PROGRESS_FORMAT, result.DocumentCount, total));
                }
                _searchExternal.SwitchPageIndex(indexName);
                return result;
            }
            finally
            {
                if (locked)
                {
                    // Xong thì xoá bản cũ, hỏng thì xoá bản mới. Xoá không được thì lượt sau dọn
                    try
                    {
                        _searchExternal.DeleteUnusedPageIndexes();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, $"{nameof(RebuildFromJob)}");
                    }
                    UnlockQueue();
                }
                _khoDbContext.Database.CloseConnection();
            }
        }

        // Khoá theo phiên nên người gọi phải giữ kết nối mở tới khi nhả
        private bool TryLockQueue()
        {
            return _khoDbContext.Database.SqlQuery<int>($"""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = {SearchIndexConst.QUEUE_LOCK_NAME}, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0;
                SELECT @result AS [Value]
                """).AsEnumerable().First() >= 0;
        }

        private void UnlockQueue()
        {
            _khoDbContext.Database.ExecuteSql($"EXEC sp_releaseapplock @Resource = {SearchIndexConst.QUEUE_LOCK_NAME}, @LockOwner = 'Session'");
        }

        // Lượt đang chạy thật thì vẫn ghi chữ của trang mới đọc; đang dựng lại thì hàng đợi chờ là đúng
        private DateTime? FindBlockedSince()
        {
            var limit = GetVietnamTime().AddMinutes(-SearchIndexConst.BLOCKED_MINUTES);
            var waitingSince = _khoDbContext.SearchOutboxes.Min(o => (DateTime?)o.NextAttemptDate);
            if (waitingSince == null || waitingSince > limit
                || _khoDbContext.DocumentPageTexts.Any(t => t.CreatedDate > limit)
                || _khoDbContext.BackgroundTasks.Any(t => t.Kind == BackgroundTaskConst.KIND_SEARCH_REBUILD
                    && ((t.Status == BackgroundTaskConst.STATUS_RUNNING && t.ProgressText != SearchIndexConst.PROGRESS_WAITING) || t.FinishedDate > limit))
                || _khoDbContext.Database.SqlQuery<int>($"SELECT APPLOCK_TEST('public', {SearchIndexConst.QUEUE_LOCK_NAME}, 'Exclusive', 'Session') AS [Value]").Single() == 1)
            {
                return null;
            }
            return waitingSince;
        }

        private static double RetryDelayMinutes(int attempts)
        {
            return Math.Min(Math.Pow(2, attempts), SearchIndexConst.MAX_RETRY_DELAY_MINUTES);
        }

        // indexName trống thì cập nhật chỉ mục đang dùng; có thì chỉ nạp vào bản mới, vốn chưa có gì để gỡ
        private async Task IndexDossierAsync(int dossierId, string? indexName = null)
        {
            var dossier = _khoDbContext.ArchiveDossiers.IgnoreQueryFilters().AsNoTracking().FirstOrDefault(d => d.Id == dossierId);
            var documents = _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().AsNoTracking().Where(x => x.DossierId == dossierId).OrderBy(x => x.OrderNo).ToList();
            var documentIds = documents.Select(x => x.Id).ToList();
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where documentIds.Contains(v.DocumentId) && SearchIndexConst.DOCUMENT_ELEMENTS.Contains(f.Code)
                          select new { v.DocumentId, f.Code, v.Value, v.DateValue })
                .AsEnumerable().ToLookup(v => (v.DocumentId, v.Code));

            // Chữ của văn bản đã huỷ hoặc Mật không được giữ. Xoá lại ở đây vì lượt đang tách chữ có thể ghi sau khi việc huỷ đã xoá
            var destroyed = dossier == null || dossier.Deleted || dossier.Status == ArchiveConst.STATUS_DESTROYED;
            var forbiddenIds = documents.Where(x => destroyed || x.Deleted || dossier!.Mode == ArchiveConst.MODE_SECRET
                    || values[(x.Id, ArchiveConst.ELEMENT_MODE)].Any(v => v.Value == ArchiveConst.MODE_SECRET))
                .Select(x => x.Id).ToList();
            _khoDbContext.DocumentPageTexts.Where(t => forbiddenIds.Contains(t.DocumentId)).ExecuteDelete();

            // Hồ sơ Xem xét hủy, Chờ duyệt... không ra ở tìm kiếm nên cũng gỡ khỏi chỉ mục, như danh sách văn bản lưu trữ
            var searchable = dossier?.Status == ArchiveConst.STATUS_ACTIVE ? documents.Where(x => !forbiddenIds.Contains(x.Id)).ToList() : [];
            var typeIds = searchable.Select(x => x.DocumentTypeId).Distinct().ToList();
            var typeNames = _khoDbContext.DocumentTypes.IgnoreQueryFilters().Where(t => typeIds.Contains(t.Id)).ToDictionary(t => t.Id, t => t.Name);
            // Một tệp hỏng không chặn các văn bản còn lại của hồ sơ, báo lỗi sau khi làm hết
            string? unreadableDocId = null;
            foreach (var document in searchable)
            {
                var texts = _khoDbContext.DocumentPageTexts.AsNoTracking().Where(t => t.DocumentId == document.Id).OrderBy(t => t.PageNumber).ToList();
                if (texts.Count == 0)
                {
                    byte[] pdf;
                    try
                    {
                        pdf = await _fileStorageExternal.DownloadAsync(document.ObjectKey);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"{nameof(IndexDossierAsync)} documentId={document.Id}");
                        unreadableDocId ??= document.DocId;
                        continue;
                    }
                    var pages = _pdfTextExternal.ReadPages(pdf);
                    var now = GetVietnamTime();
                    texts = pages.Select((text, index) => new DocumentPageText
                    {
                        DocumentId = document.Id,
                        PageNumber = index + 1,
                        Text = text,
                        Source = String.IsNullOrWhiteSpace(text) ? SearchIndexConst.TEXT_SOURCE_NONE
                            : VietnameseTextUtils.IsBroken(text) ? SearchIndexConst.TEXT_SOURCE_BROKEN : SearchIndexConst.TEXT_SOURCE_PDF,
                        CreatedDate = now,
                    }).ToList();
                    if (texts.Count == 0)
                    {
                        // PDF không mở được vẫn có một trang để văn bản tìm được theo đặc tả
                        texts.Add(new DocumentPageText { DocumentId = document.Id, PageNumber = 1, Source = SearchIndexConst.TEXT_SOURCE_BROKEN, CreatedDate = now });
                    }
                    _khoDbContext.DocumentPageTexts.AddRange(texts);
                    _khoDbContext.SaveChanges();
                }
                string? FindValue(string code) => values[(document.Id, code)].Select(v => v.Value).FirstOrDefault(v => v.Length > 0);
                _searchExternal.SavePages(texts.Select(text => new SearchPageDto
                {
                    DocumentId = document.Id,
                    DossierId = dossierId,
                    PageNumber = text.PageNumber,
                    Content = text.Source is SearchIndexConst.TEXT_SOURCE_PDF or SearchIndexConst.TEXT_SOURCE_OCR ? text.Text : null,
                    TextSource = text.Source,
                    DocId = document.DocId,
                    FileCode = dossier!.FileCode,
                    CodeNumber = FindValue(ArchiveConst.ELEMENT_CODE_NUMBER),
                    CodeNotation = FindValue(ArchiveConst.ELEMENT_CODE_NOTATION),
                    IssuedDate = values[(document.Id, ArchiveConst.ELEMENT_ISSUED_DATE)].Select(v => v.DateValue).FirstOrDefault(),
                    Subject = FindValue(ArchiveConst.ELEMENT_SUBJECT),
                    OrganName = FindValue(ArchiveConst.ELEMENT_ORGAN_NAME),
                    TypeName = typeNames.GetValueOrDefault(document.DocumentTypeId),
                    Keyword = FindValue(ArchiveConst.ELEMENT_KEYWORD),
                    DossierTitle = dossier.Title,
                    DossierKeyword = dossier.Keyword,
                    FondsId = dossier.FondsId,
                    GroupId = dossier.GroupId,
                    DocumentTypeId = document.DocumentTypeId,
                    Status = dossier.Status,
                    Mode = dossier.Mode,
                    PublishLevel = dossier.PublishLevel,
                    NationalityScope = dossier.PublishNationalityScope,
                    OrganizationScope = dossier.PublishOrganizationScope,
                    SourceDate = dossier.ModifiedDate,
                }).ToList(), indexName);
            }
            if (indexName == null)
            {
                _searchExternal.DeleteDossierPages(dossierId, searchable.Select(x => x.Id).ToList());
            }
            if (unreadableDocId != null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorDownloadFileFailed, String.Format(SearchIndexConst.ERROR_PDF_FORMAT, unreadableDocId));
            }
        }
    }
}
