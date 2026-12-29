using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace kho.be.applications.Module.Usage.Implements
{
    // Nhận bản đã ký của bản sao có xác thực / tệp xác thực DIP (RefType UsageCopy). Không SaveChanges: runner lưu cùng dòng nối trong một lần
    public class UsageCopySigningService : BaseService, ISystemSigningTargetService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IUsageCopyService _usageCopyService;

        public UsageCopySigningService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageCopySigningService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IFileStorageExternal fileStorageExternal, IBusinessRuleService businessRuleService, IUsageCopyService usageCopyService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _businessRuleService = businessRuleService;
            _usageCopyService = usageCopyService;
        }

        // Chép bản đã ký sang khoá của bản cấp để xoá lô ký không mất bản của độc giả; người tạo lô là người ký xác thực (sổ TT06 PL VIII mẫu 3)
        public async Task ApplyAsync(int refId, SignedFileDto signedFile)
        {
            _logger.LogInformation($"{nameof(ApplyAsync)} copyId={refId}, signingBatchFileId={signedFile.SigningBatchFileId}");
            var copy = _khoDbContext.UsageCopies.FirstOrDefault(c => c.Id == refId)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotFound);
            if (copy.Kind is not (UsageCopyConst.KIND_CERTIFIED or UsageCopyConst.KIND_DIP))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotSignable);
            }
            // Bản đã cấp lại hoặc trình lô khác: lô cũ ký xong không được ghi đè
            if (copy.Status != UsageCopyConst.STATUS_WAITING_SIGN || copy.SigningBatchId != signedFile.SigningBatchId)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyBatchReplaced);
            }
            var key = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.SIGNED_OBJECT_KEY_FORMAT, copy.Id);
            var pdf = await _fileStorageExternal.DownloadAsync(signedFile.SignedObjectKey);
            await using (var content = new MemoryStream(pdf))
            {
                await _fileStorageExternal.UploadPrivateAsync(content, key, UsageCopyConst.PDF_CONTENT_TYPE);
            }
            var now = GetVietnamTime();
            copy.SignedObjectKey = key;
            copy.SignedBy = signedFile.SignedBy;
            copy.SignedDate = now;
            copy.SigningBatchId = signedFile.SigningBatchId;
            copy.ErrorText = null;
            copy.ModifiedBy = signedFile.SignedBy;
            copy.ModifiedDate = now;
            if (copy.Kind == UsageCopyConst.KIND_DIP)
            {
                copy.Status = UsageCopyConst.STATUS_WAITING_PACKAGE;
                return;
            }
            var approvedDate = _khoDbContext.UsageRequestItems.Where(i => i.Id == copy.RequestItemId).Select(i => i.ApprovedDate).First()!.Value;
            copy.DownloadUntil = approvedDate.Date.AddDays(GetRule(BusinessRuleConst.CODE_COPY_DOWNLOAD_DURATION));
            copy.PurgeDate = copy.DownloadUntil.Value.AddDays(GetRule(BusinessRuleConst.CODE_READING_COPY_PURGE));
            copy.Status = UsageCopyConst.STATUS_READY;
            // Chuông / thư ghi ở scope riêng nên có thể tới trước khi runner lưu; runner lưu lỗi thì độc giả thấy bản vẫn Chờ ký
            var request = _khoDbContext.UsageRequests.AsNoTracking().First(r => r.Id == copy.RequestId);
            await _usageCopyService.NotifyCopiesReady(request, [copy], signedFile.SignedBy);
        }

        private int GetRule(string code)
        {
            return (int)(_businessRuleService.GetValue(code) ?? 0);
        }
    }
}
