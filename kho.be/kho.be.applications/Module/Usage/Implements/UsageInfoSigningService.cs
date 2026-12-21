using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace kho.be.applications.Module.Usage.Implements
{
    // Nhận bản đã ký của kết quả cung cấp thông tin (RefType UsageInfoResult) rồi trả kết quả. Không SaveChanges: runner lưu cùng dòng nối trong một lần
    public class UsageInfoSigningService : BaseService, ISystemSigningTargetService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IUsageInfoService _usageInfoService;
        private readonly IUsageCopyService _usageCopyService;

        public UsageInfoSigningService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageInfoSigningService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IFileStorageExternal fileStorageExternal, IUsageInfoService usageInfoService, IUsageCopyService usageCopyService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _usageInfoService = usageInfoService;
            _usageCopyService = usageCopyService;
        }

        // Chép bản đã ký sang khoá của phiếu để xoá lô ký không mất kết quả của độc giả
        public async Task ApplyAsync(int refId, SignedFileDto signedFile)
        {
            _logger.LogInformation($"{nameof(ApplyAsync)} requestId={refId}, signingBatchFileId={signedFile.SigningBatchFileId}");
            var request = _khoDbContext.UsageRequests.FirstOrDefault(r => r.Id == refId && r.Kind == UsageRequestConst.KIND_INFO)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotFound);
            if (request.Status != UsageRequestConst.STATUS_RESULT_PENDING || request.ResultApprovedDate == null || request.ResultSignedObjectKey != null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotSignable);
            }
            var key = String.Format(CultureInfo.InvariantCulture, UsageRequestConst.RESULT_SIGNED_OBJECT_KEY_FORMAT, request.Id);
            var pdf = await _fileStorageExternal.DownloadAsync(signedFile.SignedObjectKey);
            await using (var content = new MemoryStream(pdf))
            {
                await _fileStorageExternal.UploadPrivateAsync(content, key, UsageRequestConst.RESULT_PDF_CONTENT_TYPE);
            }
            request.ResultSignedObjectKey = key;
            request.ResultSigningBatchId = signedFile.SigningBatchId;
            var copy = _usageInfoService.FinishResult(request, signedFile.SignedBy);
            if (copy == null)
            {
                request.ModifiedBy = signedFile.SignedBy;
                request.ModifiedDate = GetVietnamTime();
                return;
            }
            copy.SignedBy = signedFile.SignedBy;
            copy.SignedDate = GetVietnamTime();
            // Chuông / thư ghi ở scope riêng nên có thể tới trước khi runner lưu; runner lưu lỗi thì độc giả thấy phiếu vẫn chờ
            await _usageCopyService.NotifyCopiesReady(request, [copy], signedFile.SignedBy);
        }
    }
}
