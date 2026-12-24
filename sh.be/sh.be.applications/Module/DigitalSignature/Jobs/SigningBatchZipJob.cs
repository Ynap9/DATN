using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.Constants.Storage;
using System.IO.Compression;

namespace sh.be.applications.Module.DigitalSignature.Jobs
{
    public class SigningBatchZipJob
    {
        private readonly ISigningBatchRepository _signingBatchRepository;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ILogger<SigningBatchZipJob> _logger;

        public SigningBatchZipJob(ISigningBatchRepository signingBatchRepository, IFileStorageExternal fileStorageExternal, ILogger<SigningBatchZipJob> logger)
        {
            _signingBatchRepository = signingBatchRepository;
            _fileStorageExternal = fileStorageExternal;
            _logger = logger;
        }

        // Nén các file đã ký ra file tạm trên đĩa (lô có thể hàng nghìn file, không dồn vào RAM) rồi đưa lên kho
        public async Task ExecuteAsync(int signingBatchId, string objectKey)
        {
            _logger.LogInformation($"{nameof(ExecuteAsync)}, signingBatchId={signingBatchId}, objectKey={objectKey}");
            var files = await _signingBatchRepository.GetSignedFilesAsync(signingBatchId);

            await using var zipStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, StorageConst.TEMP_FILE_BUFFER_BYTES,
                FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            // Tải trước một cửa sổ file song song, ghi vào ZIP đúng thứ tự lô
            var downloads = new Queue<Task<FileStream>>();
            try
            {
                using var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true);
                var next = 0;
                while (next < files.Count || downloads.Count > 0)
                {
                    while (next < files.Count && downloads.Count < SigningBatchConst.ZIP_PARALLEL_DOWNLOADS)
                    {
                        downloads.Enqueue(DownloadToTempAsync(files[next++].SignedObjectKey!));
                    }
                    var fileName = files[next - downloads.Count].FileName;
                    await using var fileStream = await downloads.Dequeue();

                    // PDF đã nén sẵn nên không nén thêm cho nhanh
                    var entry = archive.CreateEntry(fileName, CompressionLevel.NoCompression);
                    await using var entryStream = entry.Open();
                    await fileStream.CopyToAsync(entryStream);
                }
            }
            finally
            {
                // Lỗi giữa chừng: chờ các lượt tải còn dở rồi đóng để file tạm được xoá
                while (downloads.Count > 0)
                {
                    try
                    {
                        await (await downloads.Dequeue()).DisposeAsync();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"{nameof(ExecuteAsync)}, signingBatchId={signingBatchId}: bỏ lượt tải dở, {ex.Message}");
                    }
                }
            }

            zipStream.Position = 0;
            await _fileStorageExternal.UploadPrivateAsync(zipStream, objectKey, SigningBatchConst.ZIP_CONTENT_TYPE);
        }

        // Tải ra file tạm vì luồng entry ZIP không tua lại được, đứt giữa chừng thì kho không thử lại được
        private async Task<FileStream> DownloadToTempAsync(string objectKey)
        {
            var fileStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, StorageConst.TEMP_FILE_BUFFER_BYTES,
                FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            try
            {
                await _fileStorageExternal.DownloadToAsync(objectKey, fileStream);
                fileStream.Position = 0;
                return fileStream;
            }
            catch
            {
                await fileStream.DisposeAsync();
                throw;
            }
        }
    }
}
