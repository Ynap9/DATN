using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Implements;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.DigitalSignature.Jobs
{
    // Kind SYSTEM_SIGNING_PREPARE: kiểm từng tệp văn bản của một lần nạp, tệp đã có chữ ký số giữ nguyên, tệp chưa ký đưa vào lô ký
    public class SystemSigningPrepareBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly KhoDbContext _khoDbContext;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IPdfSignerExternal _pdfSignerExternal;
        private readonly ILogger<SystemSigningPrepareBackgroundTaskHandler> _logger;

        public SystemSigningPrepareBackgroundTaskHandler(KhoDbContext khoDbContext, IFileStorageExternal fileStorageExternal, IPdfSignerExternal pdfSignerExternal,
            ILogger<SystemSigningPrepareBackgroundTaskHandler> logger)
        {
            _khoDbContext = khoDbContext;
            _fileStorageExternal = fileStorageExternal;
            _pdfSignerExternal = pdfSignerExternal;
            _logger = logger;
        }

        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Chạy lại sau lỗi tạm thời thì bỏ qua văn bản đã có trong lô; mỗi tệp một lần lưu để tiến độ không mất
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SystemSigningPrepareParametersDto>(backgroundTask.ParametersJson)!;
            _logger.LogInformation($"{nameof(ExecuteAsync)} signingBatchId={parameters.SigningBatchId}, accessionId={parameters.AccessionId}");
            var signingBatch = _khoDbContext.SigningBatches.First(sb => sb.Id == parameters.SigningBatchId);
            var queuedIds = _khoDbContext.SystemSigningItems
                .Where(x => x.SigningBatchId == signingBatch.Id && x.RefType == SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT)
                .Select(x => x.RefId)
                .ToHashSet();
            var documents = SystemSigningService.FindSignableDocuments(_khoDbContext, parameters.AccessionId)
                .AsNoTracking()
                .OrderBy(x => x.DossierId).ThenBy(x => x.OrderNo)
                .Select(x => new { x.Id, x.DocId, x.ObjectKey })
                .ToList();
            var order = _khoDbContext.SigningBatchFiles.IgnoreQueryFilters().Where(f => f.SigningBatchId == signingBatch.Id).Max(f => (int?)f.Order) ?? 0;
            var alreadySigned = 0;
            var unreadable = 0;
            for (var index = 0; index < documents.Count; index++)
            {
                var document = documents[index];
                if (!queuedIds.Contains(document.Id))
                {
                    byte[]? pdf = null;
                    try
                    {
                        pdf = await _fileStorageExternal.DownloadAsync(document.ObjectKey);
                    }
                    catch (Exception ex)
                    {
                        // Một tệp mất hoặc hỏng không chặn cả lần nạp: bỏ qua, báo số tệp không đọc được (Kiểm tra toàn vẹn chỉ ra tệp nào)
                        _logger.LogWarning(ex, $"{nameof(ExecuteAsync)} documentId={document.Id}, objectKey={document.ObjectKey}");
                        unreadable++;
                    }
                    if (pdf != null && _pdfSignerExternal.HasSignature(pdf))
                    {
                        alreadySigned++;
                    }
                    else if (pdf != null)
                    {
                        // Mã định danh văn bản là duy nhất nên dùng làm tên file trong lô (tên tệp gốc trùng nhau giữa các hồ sơ)
                        var file = SystemSigningService.NewSourceFile(signingBatch.Id, ++order, $"{document.DocId}{SigningBatchConst.PDF_EXTENSION}", pdf);
                        file.CreatedBy = signingBatch.CreatedBy;
                        await SystemSigningService.UploadSourceAsync(_fileStorageExternal, file.SourceObjectKey, pdf);
                        _khoDbContext.SigningBatchFiles.Add(file);
                        _khoDbContext.SaveChanges();
                        var item = SystemSigningService.NewItem(file, SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT, document.Id);
                        item.CreatedBy = signingBatch.CreatedBy;
                        _khoDbContext.SystemSigningItems.Add(item);
                        signingBatch.TotalFiles++;
                        _khoDbContext.SaveChanges();
                        queuedIds.Add(document.Id);
                    }
                }
                await progress.ReportAsync((index + 1) * 100 / documents.Count,
                    String.Format(SystemSigningConst.PREPARE_PROGRESS_FORMAT, index + 1, documents.Count, queuedIds.Count, unreadable));
            }

            string? message = null;
            if (signingBatch.TotalFiles == 0)
            {
                // Không còn gì để ký: bỏ lô rỗng để danh sách lô không có lô treo
                signingBatch.Deleted = true;
                signingBatch.DeletedBy = AuditLogConstants.SYSTEM_USER;
                signingBatch.DeletedDate = DateTimeUtils.GetVietnamTime();
                _khoDbContext.SaveChanges();
                message = unreadable == 0 ? SystemSigningConst.NO_UNSIGNED_MESSAGE : String.Format(SystemSigningConst.NO_READABLE_UNSIGNED_FORMAT, unreadable);
            }
            return new SystemSigningPrepareResultDto
            {
                SigningBatchId = signingBatch.Id,
                FileCount = signingBatch.TotalFiles,
                AlreadySignedCount = alreadySigned,
                UnreadableCount = unreadable,
                Message = message,
            };
        }
    }
}
