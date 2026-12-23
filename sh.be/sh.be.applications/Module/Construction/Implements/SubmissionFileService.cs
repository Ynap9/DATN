using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.Storage;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Http;
using sh.be.shared.Constants.Storage;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.applications.Module.Construction.Implements
{
    public class SubmissionFileService : BaseService, ISubmissionFileService
    {
        private readonly SubmissionDomainService _submissionDomainService;
        private readonly IFileDownloadExternal _fileDownloadExternal;
        private readonly ISubmissionAssignmentService _submissionAssignmentService;
        private readonly IFileStorageExternal _fileStorageExternal;

        public SubmissionFileService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SubmissionFileService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            SubmissionDomainService submissionDomainService, IFileDownloadExternal fileDownloadExternal, ISubmissionAssignmentService submissionAssignmentService,
            IFileStorageExternal fileStorageExternal
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _submissionDomainService = submissionDomainService;
            _fileDownloadExternal = fileDownloadExternal;
            _submissionAssignmentService = submissionAssignmentService;
            _fileStorageExternal = fileStorageExternal;
        }

        // Mở PDF của văn bản khi người gọi được xem ít nhất một văn bản gắn file đó
        public async Task<FileStreamDto> OpenPdf(string fileUrl, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(OpenPdf)}, fileUrl={fileUrl}");
            var submissions = await _submissionDomainService.EnsureFileUrlExistsAsync(fileUrl);
            var currentUserId = getCurrentUserId();

            // Luật xem như chi tiết văn bản; qua một văn bản là đủ, không qua văn bản nào thì ném lỗi của văn bản đầu tiên
            UserFriendlyException? firstError = null;
            Submission? viewableSubmission = null;
            foreach (var submission in submissions)
            {
                try
                {
                    await _submissionAssignmentService.EnsureCanViewAsync(submission, currentUserId);
                    viewableSubmission = submission;
                    break;
                }
                catch (UserFriendlyException ex)
                {
                    firstError ??= ex;
                }
            }
            if (viewableSubmission == null)
            {
                throw firstError!;
            }
            // File gốc đã giải phóng kho thì bản ký là bản duy nhất còn lại
            if (viewableSubmission.SourceReleasedDate != null)
            {
                var signedObjectKey = viewableSubmission.GetSignedObjectKey();
                return new FileStreamDto
                {
                    Content = new MemoryStream(await _fileStorageExternal.DownloadAsync(signedObjectKey, cancellationToken)),
                    ContentType = HttpConst.CONTENT_TYPE_PDF,
                    FileName = Path.GetFileName(signedObjectKey),
                };
            }
            // File nằm trên kho của hệ thống thì đọc qua S3 có ký để bucket không phải mở công khai; link ngoài mới tải HTTP
            var objectKey = _fileStorageExternal.TryGetObjectKey(fileUrl);
            if (objectKey != null)
            {
                // Qua file tạm tự xoá khi trả xong: bản vẽ quét có file hàng trăm MB, nhiều người mở cùng lúc sẽ đầy RAM
                var content = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, StorageConst.TEMP_FILE_BUFFER_BYTES,
                    FileOptions.DeleteOnClose | FileOptions.Asynchronous);
                try
                {
                    await _fileStorageExternal.DownloadToAsync(objectKey, content, cancellationToken);
                    content.Position = 0;
                }
                catch
                {
                    await content.DisposeAsync();
                    throw;
                }
                return new FileStreamDto { Content = content, ContentType = HttpConst.CONTENT_TYPE_PDF, FileName = Path.GetFileName(objectKey) };
            }
            return await _fileDownloadExternal.OpenPdfAsync(fileUrl, cancellationToken);
        }
    }
}
