using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace kho.be.applications.Module.Archive.Implements
{
    // Nhận bản đã ký của văn bản lưu trữ: bản đã ký thành bản hiện hành, tệp cũ vào ArchiveDocumentVersion, hồ sơ cần dựng lại AIP
    public class ArchiveDocumentSigningService : BaseService, ISystemSigningTargetService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IPermissionService _permissionService;

        public ArchiveDocumentSigningService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveDocumentSigningService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IFileStorageExternal fileStorageExternal, IPreservationEventService preservationEventService,
            IPermissionService permissionService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _preservationEventService = preservationEventService;
            _permissionService = permissionService;
        }

        // Chép bản đã ký sang cạnh tệp gốc (xoá lô ký không mất tệp lưu trữ), lần ký đầu là Ký số, các lần sau là Ký lại
        public async Task ApplyAsync(int refId, SignedFileDto signedFile)
        {
            _logger.LogInformation($"{nameof(ApplyAsync)} documentId={refId}, signingBatchFileId={signedFile.SigningBatchFileId}");
            var document = _khoDbContext.ArchiveDocuments.FirstOrDefault(x => x.Id == refId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == document.DossierId);
            // Lô ký lập khi hồ sơ còn lưu có thể ký xong sau lúc huỷ: không ghi lại tệp cho hồ sơ đã huỷ
            _permissionService.EnsureDossierNotDestroyed(dossier.Id);
            var versions = _khoDbContext.ArchiveDocumentVersions.Where(v => v.DocumentId == document.Id).OrderBy(v => v.VersionNo).ToList();
            var versionNo = versions.Count == 0 ? 1 : versions[^1].VersionNo + 1;
            var originalKey = versions.Count == 0 ? document.ObjectKey : versions[0].ObjectKey;
            var baseKey = originalKey.EndsWith(SigningBatchConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase)
                ? originalKey[..^SigningBatchConst.PDF_EXTENSION.Length]
                : originalKey;
            var newKey = baseKey + String.Format(SystemSigningConst.VERSION_FILE_SUFFIX_FORMAT, versionNo + 1);

            var pdf = await _fileStorageExternal.DownloadAsync(signedFile.SignedObjectKey);
            using (var content = new MemoryStream(pdf))
            {
                await _fileStorageExternal.UploadPrivateAsync(content, newKey, SigningBatchConst.PDF_CONTENT_TYPE);
            }

            var now = GetVietnamTime();
            _khoDbContext.ArchiveDocumentVersions.Add(new ArchiveDocumentVersion
            {
                DocumentId = document.Id,
                VersionNo = versionNo,
                ObjectKey = document.ObjectKey,
                FileSize = document.FileSize,
                Sha256 = document.Sha256,
                Reason = versions.Any(v => v.Reason == SystemSigningConst.VERSION_REASON_SIGN)
                    ? SystemSigningConst.VERSION_REASON_RESIGN
                    : SystemSigningConst.VERSION_REASON_SIGN,
                SigningBatchFileId = signedFile.SigningBatchFileId,
                CreatedBy = signedFile.SignedBy,
                CreatedDate = now,
            });
            document.ObjectKey = newKey;
            document.FileSize = pdf.Length;
            document.Sha256 = Convert.ToHexStringLower(SHA256.HashData(pdf));
            document.ModifiedBy = signedFile.SignedBy;
            document.ModifiedDate = now;
            dossier.AipOutdated = true;
            _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOCUMENT, document.Id, PreservationEventConst.TYPE_DIGITAL_SIGNATURE_GENERATION,
                String.Format(SystemSigningConst.EVENT_SIGNED_FORMAT, signedFile.CertificateSubject, signedFile.SigningBatchId),
                PreservationEventConst.OUTCOME_SUCCESS, signedFile.SignedBy);
            _khoDbContext.SaveChanges();
        }
    }
}
