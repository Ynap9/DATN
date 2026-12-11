using sh.be.applications.Base.Dtos.DataReader;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.BackgroundJob;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using sh.be.applications.Module.DigitalSignature.Jobs;
using sh.be.applications.Module.DigitalSignature.Interfaces.Queries;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.Settings;
using System.Security.Cryptography;
using System.Text.Json;

namespace sh.be.applications.Module.DigitalSignature.Implements
{
    public class SigningBatchService : BaseService, ISigningBatchService
    {
        private readonly ISigningBatchRepository _signingBatchRepository;
        private readonly ISigningBatchQuery _signingBatchQuery;
        private readonly ITemplateRepository _templateRepository;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly ISigningQueueExternal _signingQueueExternal;
        private readonly ISigningRunner _signingRunner;
        private readonly IOptions<DigitalSignatureSettings> _digitalSignatureSettings;
        private readonly IRoleRepository _roleRepository;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly ISigningSourceQuery _signingSourceQuery;
        private readonly ISigningSourceService _signingSourceService;
        private readonly ProjectDomainService _projectDomainService;

        public SigningBatchService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SigningBatchService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISigningBatchRepository signingBatchRepository, ISigningBatchQuery signingBatchQuery, ITemplateRepository templateRepository, IFileStorageExternal fileStorageExternal,
            ICertificateValidatorExternal certificateValidatorExternal, ISigningQueueExternal signingQueueExternal, ISigningRunner signingRunner,
            IOptions<DigitalSignatureSettings> digitalSignatureSettings, IRoleRepository roleRepository, IBackgroundJobExternal backgroundJobExternal,
            ISigningSourceQuery signingSourceQuery, ISigningSourceService signingSourceService, ProjectDomainService projectDomainService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider, roleRepository, projectDomainService)
        {
            _signingBatchRepository = signingBatchRepository;
            _signingBatchQuery = signingBatchQuery;
            _templateRepository = templateRepository;
            _fileStorageExternal = fileStorageExternal;
            _certificateValidatorExternal = certificateValidatorExternal;
            _signingQueueExternal = signingQueueExternal;
            _signingRunner = signingRunner;
            _digitalSignatureSettings = digitalSignatureSettings;
            _roleRepository = roleRepository;
            _backgroundJobExternal = backgroundJobExternal;
            _signingSourceQuery = signingSourceQuery;
            _signingSourceService = signingSourceService;
            _projectDomainService = projectDomainService;
        }

        public async Task<FindSigningBatchByIdDto?> FindRunning()
        {
            _logger.LogInformation($"{nameof(FindRunning)}");
            return await _signingBatchQuery.FindRunning(getCurrentUserId());
        }

        // Admin xem mọi lô, người khác chỉ lô mình tạo
        public async Task<BaseResponsePagingDto<GetListSigningBatchDto>> FindPaging(FindPagingSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, dto={JsonSerializer.Serialize(dto)}");
            return await _signingBatchQuery.FindPaging(dto, await IsAdminAsync() ? null : getCurrentUserId());
        }

        public async Task<FindSigningBatchByIdDto> Find(int id)
        {
            _logger.LogInformation($"{nameof(Find)}, id={id}");
            await FindViewableSigningBatchAsync(id);
            return await FindById(id);
        }

        public async Task<List<GetListSigningBatchFileDto>> GetFiles(int id)
        {
            _logger.LogInformation($"{nameof(GetFiles)}, id={id}");
            await FindViewableSigningBatchAsync(id);
            return await _signingBatchQuery.GetFiles(id);
        }

        public async Task<FindSigningBatchByIdDto> Create(CreateSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(Create)}, dto={JsonSerializer.Serialize(dto)}");
            var template = await EnsureSigningTemplateAsync(dto.TemplateId);

            var signingBatch = SigningBatch.Create(template.Id, getCurrentUserId(), GetVietnamTime());
            signingBatch.NameSignedFolder(dto.SignedFolderName);

            _signingBatchRepository.Add(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo lô ký {signingBatch.SignedFolderName}",
                null, new { signingBatch.TemplateId, signingBatch.SignedFolderName });
            await _unitOfWork.SaveChangesAsync();

            return await FindById(signingBatch.Id);
        }

        // Dự án đang nghiệm thu / đã xong mà người gọi được ký: Admin thấy mọi dự án, Leader chỉ dự án mình quản lý
        public async Task<List<GetListSignableProjectDto>> FindSignableProjects()
        {
            _logger.LogInformation($"{nameof(FindSignableProjects)}");
            return await _signingSourceQuery.FindSignableProjects(await IsAdminAsync() ? null : getCurrentUserId());
        }

        // Tạo lô ký cho văn bản chưa ký của dự án: mỗi link PDF một file, bản nguồn đọc từ văn bản lúc runner chuẩn bị file
        public async Task<FindSigningBatchByIdDto> CreateFromProject(CreateProjectSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(CreateFromProject)}, dto={JsonSerializer.Serialize(dto)}");
            var template = await EnsureSigningTemplateAsync(dto.TemplateId);
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            var project = await _projectDomainService.EnsureSignableProjectAsync(dto.ProjectId);

            var projectFiles = SigningBatchDomainService.BuildProjectFiles((await _signingSourceQuery.FindUnsignedDocuments(project.Id))
                .Select(document => new ProjectSigningCandidate(document.SubmissionId, document.FileName, document.FileUrl, document.Box, document.ProfileRange))
                .ToList());
            if (projectFiles.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorProjectNoFileToSign);
            }

            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var signingBatch = SigningBatch.Create(template.Id, currentUserId, now);
            signingBatch.NameSignedFolder(dto.SignedFolderName ?? project.Name);
            signingBatch.LinkProject(project.Id, project.Name, signingBatch.SignedFolderName!);

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Khoá dự án rồi mới xét lô chưa xong, để hai lần tạo lô cùng lúc không cùng lấy các văn bản chưa ký
                await _projectDomainService.LockProjectAsync(project.Id);
                var openBatchId = await _signingBatchRepository.FindUnfinishedProjectBatchIdAsync(project.Id);
                if (openBatchId.HasValue)
                {
                    throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorProjectHasOpenBatch, $"Dự án đang có lô ký chưa xong (lô #{openBatchId.Value}), hãy ký xong hoặc hủy lô đó trước");
                }

                _signingBatchRepository.Add(signingBatch);
                await _unitOfWork.SaveChangesAsync();

                var files = projectFiles
                    .Select((projectFile, index) => signingBatch.CreateFile(index + 1, projectFile.FileName, String.Empty, null, projectFile.SubmissionId.ToString(), currentUserId, now))
                    .ToList();
                _signingBatchRepository.AddFiles(files);
                _signingBatchRepository.Update(signingBatch);
                AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo lô ký {signingBatch.SignedFolderName} từ dự án {project.Name}",
                    null, new { signingBatch.TemplateId, signingBatch.SignedFolderName, ProjectId = project.Id, Files = files.Count });
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(CreateFromProject)}, projectId={dto.ProjectId}");
                await transaction.RollbackAsync();
                throw;
            }

            return await FindById(signingBatch.Id);
        }

        // Thêm file PDF vào lô, file không nhận được thì trả kèm lý do
        public async Task<FindSigningBatchByIdDto> AddFiles(int id, AddFilesSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(AddFiles)}, id={id}, fileCount={dto.Files.Count}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();

            var signingBatch = await FindOwnedSigningBatchAsync(id);
            signingBatch.EnsureAcceptUpload();
            SigningBatchDomainService.EnsureUploadCount(dto.Files.Count);

            var fileNames = (await _signingBatchRepository.GetFileNamesAsync(id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var order = await _signingBatchRepository.GetLastFileOrderAsync(id);
            var maxFileBytes = _digitalSignatureSettings.Value.Files.MaxMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE;
            var skippedFiles = new List<SkippedFileDto>();
            var accepted = new List<(IFormFile FormFile, int Order, string SourceObjectKey)>();
            foreach (var formFile in dto.Files)
            {
                var rejectReason = SigningBatchDomainService.FindRejectReason(formFile.FileName, formFile.Length, maxFileBytes, fileNames);
                if (rejectReason != null)
                {
                    skippedFiles.Add(new SkippedFileDto { FileName = formFile.FileName, Reason = rejectReason });
                    continue;
                }
                order++;
                accepted.Add((formFile, order, SigningBatchDomainService.BuildSourceObjectKey(id, order)));
            }

            // Băm file nguồn ngay lúc nhận để hồ sơ bằng chứng chứng minh được file đã ký là file đã tải lên
            var sourceHashes = new string[accepted.Count];
            await Parallel.ForEachAsync(Enumerable.Range(0, accepted.Count), new ParallelOptions { MaxDegreeOfParallelism = SigningBatchConst.UPLOAD_PARALLELISM },
                async (index, token) =>
                {
                    await using var content = accepted[index].FormFile.OpenReadStream();
                    sourceHashes[index] = Convert.ToHexString(await SHA256.HashDataAsync(content, token));
                    content.Position = 0;
                    await _fileStorageExternal.UploadPrivateAsync(content, accepted[index].SourceObjectKey, SigningBatchConst.PDF_CONTENT_TYPE);
                });

            var files = accepted
                .Select((upload, index) => signingBatch.CreateFile(upload.Order, upload.FormFile.FileName, upload.SourceObjectKey, sourceHashes[index], null, currentUserId, now))
                .ToList();
            _signingBatchRepository.AddFiles(files);
            _signingBatchRepository.Update(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_ADD_FILES, AuditLogConstants.ACTION_TYPE_CREATE, $"Thêm {files.Count} file vào lô ký {signingBatch.SignedFolderName}",
                null, new { signingBatch.Id, AddedFiles = files.Count, signingBatch.TotalFiles });
            await _unitOfWork.SaveChangesAsync();

            var result = await FindById(id);
            result.SkippedFiles = skippedFiles;
            return result;
        }

        public async Task<FindSigningBatchByIdDto> RemoveFile(int id, int fileId)
        {
            _logger.LogInformation($"{nameof(RemoveFile)}, id={id}, fileId={fileId}");
            var signingBatch = await FindOwnedSigningBatchAsync(id);
            var file = await _signingBatchRepository.FindFileAsync(id, fileId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotFound);

            signingBatch.RemoveFile(file, getCurrentUserId(), GetVietnamTime());

            _signingBatchRepository.Update(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_REMOVE_FILE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa file {file.FileName} khỏi lô ký {signingBatch.SignedFolderName}",
                new { signingBatch.Id, FileId = file.Id, file.FileName }, null);
            await _unitOfWork.SaveChangesAsync();

            if (!file.HasProjectSource())
            {
                await _fileStorageExternal.DeleteAsync(file.SourceObjectKey);
            }
            return await FindById(id);
        }

        // Mở phiên ký: người mở đã xác nhận chủ chứng thư, chỉ một lô còn phiên mỗi người, chứng thư phải tin cậy, đúng quyền ký và chưa bị thu hồi
        public async Task<FindSigningBatchByIdDto> OpenSession(int id, OpenSessionSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(OpenSession)}, id={id}");
            SigningBatchDomainService.EnsureOwnerConfirmed(dto.IsOwnerConfirmed);
            var signingBatch = await FindOwnedSigningBatchAsync(id);
            await EnsureSigningTemplateAsync(signingBatch.TemplateId);
            var otherBatchIds = await _signingBatchRepository.GetSessionCapableBatchIdsAsync(getCurrentUserId(), id);
            if (otherBatchIds.Any(_signingQueueExternal.IsSessionAlive))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorOtherBatchSigning);
            }

            var verificationTimeUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var certificate = _certificateValidatorExternal.LoadTrusted(dto.CertificateBase64, verificationTimeUtc);
            CertificateCheckDto check;
            try
            {
                check = await _certificateValidatorExternal.CheckForSigningAsync(certificate, verificationTimeUtc, CancellationToken.None);
            }
            catch
            {
                certificate.Dispose();
                throw;
            }
            var oldData = new { signingBatch.Id, signingBatch.CertificateThumbprint };

            signingBatch.ChangeCertificate(certificate.Thumbprint, certificate.SerialNumber, certificate.Subject, certificate.Issuer, getCurrentUserId(), GetVietnamTime());
            _signingQueueExternal.OpenSession(id, certificate, check.NextCheckAtUtc);

            _signingBatchRepository.Update(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_OPEN_SESSION, AuditLogConstants.ACTION_TYPE_UPDATE, $"Mở phiên ký lô {signingBatch.SignedFolderName}",
                oldData, new { signingBatch.Id, signingBatch.CertificateThumbprint, certificate.Subject, dto.IsOwnerConfirmed });
            await _unitOfWork.SaveChangesAsync();

            return await FindById(id);
        }

        public async Task CloseSession(int id)
        {
            _logger.LogInformation($"{nameof(CloseSession)}, id={id}");
            await FindOwnedSigningBatchAsync(id);
            _signingQueueExternal.CloseSession(id);
        }

        public async Task<FindSigningBatchByIdDto> Start(int id)
        {
            _logger.LogInformation($"{nameof(Start)}, id={id}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var signingBatch = await FindOwnedSigningBatchAsync(id);
            _signingRunner.EnsureNotRunning(id);
            await EnsureProjectStillSignableAsync(signingBatch);
            var oldData = new { signingBatch.Id, signingBatch.Status, signingBatch.FailedFiles };

            var failedFiles = await _signingBatchRepository.GetFailedFilesAsync(id);
            failedFiles.ForEach(file => file.Retry(currentUserId, now));
            signingBatch.RequeueFailedFiles(failedFiles.Count);
            var pendingFiles = await _signingBatchRepository.CountPendingFilesAsync(id) + failedFiles.Count;
            signingBatch.Start(_signingQueueExternal.GetSessionThumbprint(id), pendingFiles, currentUserId, now);

            _signingBatchRepository.Update(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_START, AuditLogConstants.ACTION_TYPE_UPDATE, $"Bắt đầu ký lô {signingBatch.SignedFolderName}",
                oldData, new { signingBatch.Id, signingBatch.Status, RequeuedFiles = failedFiles.Count, PendingFiles = pendingFiles });
            await _unitOfWork.SaveChangesAsync();

            _signingRunner.Start(signingBatch);
            return await FindById(id);
        }

        public async Task<FindSigningBatchByIdDto> Pause(int id)
        {
            _logger.LogInformation($"{nameof(Pause)}, id={id}");
            var signingBatch = await FindOwnedSigningBatchAsync(id);
            signingBatch.Pause(SigningBatchConst.PAUSED_BY_USER_REASON, getCurrentUserId(), GetVietnamTime());

            _signingBatchRepository.Update(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_PAUSE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Tạm dừng lô ký {signingBatch.SignedFolderName}",
                null, new { signingBatch.Id, signingBatch.SignedFiles, signingBatch.FailedFiles });
            await _unitOfWork.SaveChangesAsync();

            _signingRunner.Stop(id);
            // Lô tạm dừng không giữ phiên, để người ký mở được lô khác ngay
            _signingQueueExternal.CloseSession(id);
            return await FindById(id);
        }

        public async Task<FindSigningBatchByIdDto> Cancel(int id)
        {
            _logger.LogInformation($"{nameof(Cancel)}, id={id}");
            var signingBatch = await FindOwnedSigningBatchAsync(id);
            var oldData = new { signingBatch.Id, signingBatch.Status };
            signingBatch.Cancel(getCurrentUserId(), GetVietnamTime());

            _signingBatchRepository.Update(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE, $"Hủy lô ký {signingBatch.SignedFolderName}",
                oldData, new { signingBatch.Id, signingBatch.Status, signingBatch.SignedFiles, signingBatch.FailedFiles });
            await _unitOfWork.SaveChangesAsync();

            _signingRunner.Stop(id);
            _signingQueueExternal.CloseSession(id);
            // Lô đã hủy không ký tiếp được nên file nguồn hết tác dụng; file đã ký vẫn giữ để tải
            await _fileStorageExternal.DeleteByPrefixAsync(SigningBatchDomainService.BuildSourceObjectKeyPrefix(id));
            return await FindById(id);
        }

        // Xóa mềm lô cùng file của lô, rồi dọn file nguồn và file đã ký trên kho
        public async Task Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)}, id={id}");
            var signingBatch = await FindOwnedSigningBatchAsync(id);
            await _signingSourceService.EnsureBatchDeletable(id);
            var now = GetVietnamTime();
            var oldData = new { signingBatch.Id, signingBatch.Status, signingBatch.TotalFiles, signingBatch.SignedFiles };
            signingBatch.Delete(getCurrentUserId(), now);

            // Xoá file và gỡ dấu đã ký chạy thẳng xuống DB, phải chung transaction để lỗi giữa chừng không để lô nửa vời
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                _signingBatchRepository.Update(signingBatch);
                await _signingBatchRepository.DeleteFilesAsync(id, getCurrentUserId(), now);
                await _signingSourceService.ClearSigned(id);
                AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa lô ký {signingBatch.SignedFolderName}", oldData, null);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Delete)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            // Kho không rollback được nên chỉ dọn sau khi DB đã chốt
            await _fileStorageExternal.DeleteByPrefixAsync(SigningBatchDomainService.BuildBatchObjectKeyPrefix(id));
        }

        public async Task<SigningBatchProgressDto> GetProgress(int id)
        {
            return _signingRunner.GetProgress(id, getCurrentUserId())
                ?? _mapper.Map<SigningBatchProgressDto>(await FindOwnedSigningBatchAsync(id));
        }

        public async Task<List<SignatureRequestDto>> TakeRequests(int id, CancellationToken cancellationToken)
        {
            await FindOwnedSigningBatchAsync(id);
            return await _signingQueueExternal.TakeRequestsAsync(id, cancellationToken);
        }

        public async Task<List<SignatureRequestDto>> SubmitSignatures(int id, List<SignatureResultDto> results, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(SubmitSignatures)}, id={id}, resultCount={results.Count}");
            await FindOwnedSigningBatchAsync(id);
            _signingQueueExternal.SubmitSignatures(id, results);
            return await _signingQueueExternal.TakeRequestsAsync(id, cancellationToken);
        }

        public async Task<string> GetSignedFileUrl(int id, int fileId)
        {
            _logger.LogInformation($"{nameof(GetSignedFileUrl)}, id={id}, fileId={fileId}");
            await FindViewableSigningBatchAsync(id);
            var file = await _signingBatchRepository.FindFileAsync(id, fileId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotFound);
            return _fileStorageExternal.GetTemporaryUrl(file.GetSignedObjectKey(), file.FileName, TimeSpan.FromMinutes(SigningBatchConst.SIGNED_URL_MINUTES));
        }

        // Đọc PDF nguồn của một file trong lô để người ký xem trước khối chữ ký trước khi mở phiên
        public async Task<ExportFileDto> GetSourceFile(int id, int fileId, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(GetSourceFile)}, id={id}, fileId={fileId}");
            await FindViewableSigningBatchAsync(id);
            var file = await _signingBatchRepository.FindFileAsync(id, fileId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotFound);
            var content = file.HasProjectSource()
                ? await _signingSourceService.ReadPdf(int.Parse(file.DocumentId!), _digitalSignatureSettings.Value.Files.MaxMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE, cancellationToken)
                : await _fileStorageExternal.DownloadAsync(file.SourceObjectKey, cancellationToken);
            return new ExportFileDto { Content = content, ContentType = SigningBatchConst.PDF_CONTENT_TYPE, FileName = file.FileName };
        }

        // Xếp job nền nén các file đã ký của lô thành một file ZIP, trả jobId để hỏi tiến độ
        public async Task<ViewSigningBatchZipJobDto> CreateZipJob(int id)
        {
            _logger.LogInformation($"{nameof(CreateZipJob)}, id={id}");
            var signingBatch = await FindViewableSigningBatchAsync(id);
            if ((await _signingBatchRepository.GetSignedFilesAsync(id)).Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorZipNoSignedFile);
            }
            if (!_backgroundJobExternal.HasServerForQueue(BackgroundJobConst.QUEUE_EXPORT))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }

            var fileName = $"{signingBatch.SignedFolderName}{SigningBatchConst.ZIP_EXTENSION}";
            var objectKey = $"{SigningBatchDomainService.BuildBatchObjectKeyPrefix(id)}{SigningBatchConst.ZIP_FOLDER}/{Guid.NewGuid():N}{SigningBatchConst.ZIP_EXTENSION}";
            var jobId = _backgroundJobExternal.Enqueue<SigningBatchZipJob>(job => job.ExecuteAsync(id, objectKey), BackgroundJobConst.QUEUE_EXPORT,
                new Dictionary<string, string>
                {
                    [BackgroundJobConst.PARAMETER_JOB_TYPE] = SigningBatchConst.ZIP_JOB_TYPE,
                    [BackgroundJobConst.PARAMETER_USER_ID] = getCurrentUserId(),
                    [BackgroundJobConst.PARAMETER_FILE_NAME] = fileName,
                    [BackgroundJobConst.PARAMETER_OBJECT_KEY] = objectKey,
                });

            return new ViewSigningBatchZipJobDto { JobId = jobId, Status = BackgroundJobConst.STATUS_WAITING, FileName = fileName };
        }

        public Task<ViewSigningBatchZipJobDto> FindZipJob(string jobId)
        {
            _logger.LogInformation($"{nameof(FindZipJob)}, jobId={jobId}");
            var job = _backgroundJobExternal.FindJob(jobId, [BackgroundJobConst.PARAMETER_JOB_TYPE, BackgroundJobConst.PARAMETER_USER_ID,
                BackgroundJobConst.PARAMETER_FILE_NAME, BackgroundJobConst.PARAMETER_OBJECT_KEY]);
            if (job == null
                || job.Parameters[BackgroundJobConst.PARAMETER_JOB_TYPE] != SigningBatchConst.ZIP_JOB_TYPE
                || job.Parameters[BackgroundJobConst.PARAMETER_USER_ID] != getCurrentUserId())
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorZipJobNotFound);
            }

            var fileName = job.Parameters[BackgroundJobConst.PARAMETER_FILE_NAME]!;
            return Task.FromResult(new ViewSigningBatchZipJobDto
            {
                JobId = job.JobId,
                Status = job.Status,
                FileName = fileName,
                DownloadUrl = job.Status == BackgroundJobConst.STATUS_SUCCEEDED
                    ? _fileStorageExternal.GetTemporaryUrl(job.Parameters[BackgroundJobConst.PARAMETER_OBJECT_KEY]!, fileName, TimeSpan.FromMinutes(SigningBatchConst.ZIP_URL_MINUTES))
                    : null,
                ErrorMessage = job.Status == BackgroundJobConst.STATUS_FAILED ? job.ErrorMessage ?? SigningBatchConst.ZIP_FAILED_MESSAGE : null,
            });
        }

        // Mẫu dùng để ký phải còn tồn tại và cho ra khối chữ ký nhìn thấy được
        private async Task<Template> EnsureSigningTemplateAsync(int templateId)
        {
            var template = await _templateRepository.FindByIdAsync(templateId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotFound);
            TemplateDomainService.EnsureConfigured(template, await _templateRepository.GetPositionsAsync(template.Id));
            return template;
        }

        // Lô dự án có thể tạm dừng lâu: dự án có thể đã rời trạng thái ký được, người ký có thể đã thôi làm Leader
        private async Task EnsureProjectStillSignableAsync(SigningBatch signingBatch)
        {
            if (!signingBatch.ProjectId.HasValue)
            {
                return;
            }

            await EnsureAdminOrProjectLeaderAsync(signingBatch.ProjectId.Value);
            await _projectDomainService.EnsureSignableProjectAsync(signingBatch.ProjectId.Value);
        }

        private async Task<FindSigningBatchByIdDto> FindById(int id)
        {
            return await _signingBatchQuery.FindById(id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotFound);
        }

        private async Task<bool> IsAdminAsync()
        {
            return PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(getCurrentUserId()));
        }

        // Chỉ đọc và tải: chủ lô hoặc Admin; thao tác ghi vẫn qua FindOwnedSigningBatchAsync
        private async Task<SigningBatch> FindViewableSigningBatchAsync(int id)
        {
            var signingBatch = await _signingBatchRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotFound);
            if (signingBatch.CreatedBy != getCurrentUserId() && !await IsAdminAsync())
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotOwned);
            }
            return signingBatch;
        }

        private async Task<SigningBatch> FindOwnedSigningBatchAsync(int id)
        {
            var signingBatch = await _signingBatchRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotFound);
            signingBatch.EnsureOwnedBy(getCurrentUserId());
            return signingBatch;
        }
    }
}
