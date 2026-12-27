using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Search;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class SearchIndexService : BaseService, ISearchIndexService
    {
        private readonly ISearchExternal _searchExternal;
        private readonly IPdfTextExternal _pdfTextExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackupService _backupService;

        public SearchIndexService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SearchIndexService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISearchExternal searchExternal, IPdfTextExternal pdfTextExternal, IFileStorageExternal fileStorageExternal, IBackupService backupService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _searchExternal = searchExternal;
            _pdfTextExternal = pdfTextExternal;
            _fileStorageExternal = fileStorageExternal;
            _backupService = backupService;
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

        // Đưa các hồ sơ trong hàng đợi lên máy chủ tìm kiếm, từng lô tới khi hết; mỗi hồ sơ lấy trạng thái mới nhất trong DB nên nhiều dòng
        // của một hồ sơ chỉ làm một lần. Dừng khi đang sao lưu vì tác vụ này có ghi DB
        public async Task ProcessQueueAsync()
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
                locked = _khoDbContext.Database.SqlQuery<int>($"""
                    DECLARE @result int;
                    EXEC @result = sp_getapplock @Resource = {SearchIndexConst.QUEUE_LOCK_NAME}, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0;
                    SELECT @result AS [Value]
                    """).AsEnumerable().First() >= 0;
                if (!locked)
                {
                    return;
                }
                try
                {
                    _searchExternal.Check();
                }
                catch (Exception ex)
                {
                    // Máy chủ tìm kiếm tắt thì hàng đợi nằm chờ, không tính là lần lỗi của hồ sơ
                    _logger.LogWarning(ex, $"{nameof(ProcessQueueAsync)}");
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
                            _logger.LogError(ex, $"{nameof(ProcessQueueAsync)} dossierId={dossierRows.Key}");
                            var attempts = dossierRows.Max(o => o.Attempts) + 1;
                            var nextAttemptDate = GetVietnamTime().AddMinutes(Math.Min(Math.Pow(2, attempts), SearchIndexConst.MAX_RETRY_DELAY_MINUTES));
                            var error = StringUtils.Truncate(ex.Message, SearchIndexConst.LAST_ERROR_MAX_LENGTH);
                            _khoDbContext.SearchOutboxes.Where(o => rowIds.Contains(o.Id)).ExecuteUpdate(s => s
                                .SetProperty(o => o.Attempts, attempts)
                                .SetProperty(o => o.NextAttemptDate, nextAttemptDate)
                                .SetProperty(o => o.LastError, error));
                        }
                        _khoDbContext.ChangeTracker.Clear();
                    }
                    _logger.LogInformation($"{nameof(ProcessQueueAsync)} rows={rows.Count}");
                }
            }
            finally
            {
                if (locked)
                {
                    _khoDbContext.Database.ExecuteSql($"EXEC sp_releaseapplock @Resource = {SearchIndexConst.QUEUE_LOCK_NAME}, @LockOwner = 'Session'");
                }
                _khoDbContext.Database.CloseConnection();
            }
        }

        private async Task IndexDossierAsync(int dossierId)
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
            foreach (var document in searchable)
            {
                var texts = _khoDbContext.DocumentPageTexts.AsNoTracking().Where(t => t.DocumentId == document.Id).OrderBy(t => t.PageNumber).ToList();
                if (texts.Count == 0)
                {
                    var pages = _pdfTextExternal.ReadPages(await _fileStorageExternal.DownloadAsync(document.ObjectKey));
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
                }).ToList());
            }
            _searchExternal.DeleteDossierPages(dossierId, searchable.Select(x => x.Id).ToList());
        }
    }
}
