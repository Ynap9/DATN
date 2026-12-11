using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.DigitalSignature.Interfaces.Queries;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.applications.Module.Construction.Implements
{
    // Luật phía văn bản khi lô ký theo dự án đọc PDF nguồn và ký xong một file
    public class SigningSourceService : ISigningSourceService
    {
        private readonly ISubmissionRepository _submissionRepository;
        private readonly ISigningSourceQuery _signingSourceQuery;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IFileDownloadExternal _fileDownloadExternal;
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;
        private readonly ILogger<SigningSourceService> _logger;

        public SigningSourceService(ISubmissionRepository submissionRepository, ISigningSourceQuery signingSourceQuery, IFileStorageExternal fileStorageExternal,
            IFileDownloadExternal fileDownloadExternal, IBackgroundTaskRepository backgroundTaskRepository, ILogger<SigningSourceService> logger)
        {
            _backgroundTaskRepository = backgroundTaskRepository;
            _submissionRepository = submissionRepository;
            _signingSourceQuery = signingSourceQuery;
            _fileStorageExternal = fileStorageExternal;
            _fileDownloadExternal = fileDownloadExternal;
            _logger = logger;
        }

        // Đánh dấu đã ký mọi văn bản cùng dự án và cùng link PDF với văn bản đại diện, chỉ khi dự án còn đang nghiệm thu / đã xong
        public Task<int> MarkSigned(int representativeSubmissionId, int signingBatchId, string signedObjectKey, DateTime signedDate)
        {
            _logger.LogInformation($"{nameof(MarkSigned)}, submissionId={representativeSubmissionId}, signingBatchId={signingBatchId}");
            return _submissionRepository.MarkSignedByFileUrlAsync(representativeSubmissionId, signingBatchId, signedObjectKey, signedDate, ProjectConst.SIGNABLE_STATUSES);
        }

        // Lô bị xoá thì bản ký bị xoá theo, văn bản không còn được coi là đã ký
        public Task<int> ClearSigned(int signingBatchId)
        {
            _logger.LogInformation($"{nameof(ClearSigned)}, signingBatchId={signingBatchId}");
            return _submissionRepository.ClearSignedBySigningBatchAsync(signingBatchId);
        }

        // Xoá lô sẽ xoá bản ký: lô có văn bản đã giải phóng file gốc, hoặc dự án của lô đang giải phóng kho, thì bản ký là bản duy nhất nên chặn
        public async Task EnsureBatchDeletable(int signingBatchId)
        {
            if (await _submissionRepository.AnySourceReleasedBySigningBatchAsync(signingBatchId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSigningBatchSourceReleased);
            }
            foreach (var projectId in await _submissionRepository.GetProjectIdsBySigningBatchAsync(signingBatchId))
            {
                if (await _backgroundTaskRepository.FindIdByExclusiveKeyAsync(String.Format(ProjectStorageReleaseConst.EXCLUSIVE_KEY_FORMAT, projectId)) != null)
                {
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorSigningBatchSourceReleased);
                }
            }
        }

        // Đọc PDF của văn bản: link trỏ về kho của hệ thống thì đọc thẳng object, link ngoài thì tải qua HTTP và cắt ngay khi vượt trần
        public async Task<byte[]> ReadPdf(int submissionId, long maxBytes, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(ReadPdf)}, submissionId={submissionId}");
            var fileUrl = await _signingSourceQuery.FindFileUrl(submissionId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
            // File gốc đã xoá khi giải phóng kho: lô bỏ qua văn bản này, giữ bản ký cũ
            if (await _submissionRepository.IsSourceReleasedAsync(submissionId))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, ProjectStorageReleaseConst.SOURCE_RELEASED_MESSAGE);
            }
            byte[] pdf;
            var objectKey = _fileStorageExternal.TryGetObjectKey(fileUrl);
            if (objectKey != null)
            {
                pdf = await _fileStorageExternal.DownloadAsync(objectKey, cancellationToken);
            }
            else
            {
                await using var source = (await _fileDownloadExternal.OpenPdfAsync(fileUrl, cancellationToken)).Content;
                using var buffer = new MemoryStream();
                var chunk = new byte[SigningBatchConst.SOURCE_READ_CHUNK_BYTES];
                int read;
                while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
                {
                    buffer.Write(chunk, 0, read);
                    if (buffer.Length > maxBytes)
                    {
                        break;
                    }
                }
                pdf = buffer.ToArray();
            }
            if (pdf.Length > maxBytes)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, string.Format(SigningBatchConst.SKIP_REASON_TOO_LARGE, maxBytes / SigningBatchConst.BYTES_PER_MEGABYTE));
            }
            return pdf;
        }
    }
}
