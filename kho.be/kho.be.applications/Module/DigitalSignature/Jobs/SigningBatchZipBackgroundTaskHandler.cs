using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.IO.Compression;
using System.Text.Json;

namespace kho.be.applications.Module.DigitalSignature.Jobs
{
    // Kind SIGNING_BATCH_ZIP: nén các file đã ký của một lô thành một ZIP trên kho file
    public class SigningBatchZipBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly KhoDbContext _khoDbContext;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ILogger<SigningBatchZipBackgroundTaskHandler> _logger;

        public SigningBatchZipBackgroundTaskHandler(KhoDbContext khoDbContext, IFileStorageExternal fileStorageExternal, ILogger<SigningBatchZipBackgroundTaskHandler> logger)
        {
            _khoDbContext = khoDbContext;
            _fileStorageExternal = fileStorageExternal;
            _logger = logger;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Nén ra file tạm trên đĩa (lô có thể hàng nghìn file, không dồn vào RAM) rồi đưa lên kho file
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SigningBatchZipParametersDto>(backgroundTask.ParametersJson)!;
            _logger.LogInformation($"{nameof(ExecuteAsync)} signingBatchId={parameters.SigningBatchId}, objectKey={parameters.ObjectKey}");
            var files = _khoDbContext.SigningBatchFiles.AsNoTracking()
                .Where(sbf => sbf.SigningBatchId == parameters.SigningBatchId && sbf.Status == SigningBatchFileConst.DONE && sbf.SignedObjectKey != null)
                .OrderBy(sbf => sbf.Order)
                .ToList();

            await using var zipStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, SigningBatchConst.SOURCE_READ_CHUNK_BYTES,
                FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                for (var index = 0; index < files.Count; index++)
                {
                    // PDF đã nén sẵn nên không nén thêm cho nhanh
                    var entry = archive.CreateEntry(files[index].FileName, CompressionLevel.NoCompression);
                    await using (var entryStream = entry.Open())
                    {
                        await _fileStorageExternal.DownloadToAsync(files[index].SignedObjectKey!, entryStream);
                    }
                    await progress.ReportAsync((index + 1) * 100 / files.Count, null);
                }
            }

            zipStream.Position = 0;
            await _fileStorageExternal.UploadPrivateAsync(zipStream, parameters.ObjectKey, SigningBatchConst.ZIP_CONTENT_TYPE);
            return parameters;
        }
    }
}
