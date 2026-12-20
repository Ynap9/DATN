using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Submission;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Submission.Implements
{
    // Nhận bản lưu trữ đã ký của quyết định / biên bản phê duyệt thu nộp; runner ký số lưu chung một lần SaveChanges
    public class SubmissionMinutesSigningService : BaseService, ISystemSigningTargetService
    {
        private readonly IFileStorageExternal _fileStorageExternal;

        public SubmissionMinutesSigningService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionMinutesSigningService> logger,
            IRequestContext requestContext, TimeProvider timeProvider, IFileStorageExternal fileStorageExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
        }

        // Chép bản đã ký sang thư mục văn bản của đăng ký (xoá lô ký không mất bản đã ký), văn bản sang Lưu trữ đã ký. Lô không phải lô mới nhất
        // của văn bản (đã sinh lại hoặc tạo lô khác sau đó) hoặc biên bản hai bên đã ký thì không nhận, runner ghi lỗi
        public async Task ApplyAsync(int refId, SignedFileDto signedFile)
        {
            _logger.LogInformation($"{nameof(ApplyAsync)} minutesId={refId}, signingBatchFileId={signedFile.SigningBatchFileId}");
            var minutes = _khoDbContext.SubmissionMinutes.FirstOrDefault(m => m.Id == refId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotFound);
            if (minutes.Status == SubmissionApprovalConst.MINUTES_STATUS_BOTH_SIGNED)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesBothSigned);
            }
            if (minutes.SigningBatchId != signedFile.SigningBatchId)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesStaleBatch);
            }
            var objectKey = String.Format(SubmissionApprovalConst.MINUTES_SIGNED_OBJECT_KEY_FORMAT, minutes.RegistrationId, minutes.Kind, Guid.NewGuid().ToString("N"));
            var pdf = await _fileStorageExternal.DownloadAsync(signedFile.SignedObjectKey);
            using (var content = new MemoryStream(pdf))
            {
                await _fileStorageExternal.UploadPrivateAsync(content, objectKey, SigningBatchConst.PDF_CONTENT_TYPE);
            }
            minutes.SignedObjectKey = objectKey;
            minutes.Status = SubmissionApprovalConst.MINUTES_STATUS_ARCHIVE_SIGNED;
            minutes.ModifiedBy = signedFile.SignedBy;
            minutes.ModifiedDate = GetVietnamTime();
        }
    }
}
