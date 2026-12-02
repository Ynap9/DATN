using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.shared.Constants.DigitalSignature;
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

            await using var zipStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920,
                FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var file in files)
                {
                    // PDF đã nén sẵn nên không nén thêm cho nhanh
                    var entry = archive.CreateEntry(file.FileName, CompressionLevel.NoCompression);
                    await using var entryStream = entry.Open();
                    await _fileStorageExternal.DownloadToAsync(file.SignedObjectKey!, entryStream);
                }
            }

            zipStream.Position = 0;
            await _fileStorageExternal.UploadPrivateAsync(zipStream, objectKey, SigningBatchConst.ZIP_CONTENT_TYPE);
        }
    }
}
