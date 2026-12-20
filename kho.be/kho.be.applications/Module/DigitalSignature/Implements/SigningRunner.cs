using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace kho.be.applications.Module.DigitalSignature.Implements
{
    public class SigningRunner : ISigningRunner
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly IPdfSignerExternal _pdfSignerExternal;
        private readonly ITimestampExternal _timestampExternal;
        private readonly ISigningQueueExternal _signingQueueExternal;
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly ISignatureValidatorExternal _signatureValidatorExternal;
        private readonly ISigningEvidenceExternal _signingEvidenceExternal;
        private readonly IOptions<DigitalSignatureSettings> _digitalSignatureSettings;
        private readonly ILogger<SigningRunner> _logger;
        private readonly TimeProvider _timeProvider;
        private readonly ConcurrentDictionary<int, RunningBatch> _runningBatches = new();
        private readonly SemaphoreSlim _batchSlots = new(SigningBatchConst.MAX_RUNNING_BATCHES);
        private readonly SemaphoreSlim _prepareSlots = new(Environment.ProcessorCount);
        private readonly SemaphoreSlim _timestampSlots = new(SigningBatchConst.TSA_CONNECTIONS);
        private readonly SemaphoreSlim _finishSlots = new(SigningBatchConst.FINISH_SLOTS);

        public SigningRunner(IServiceScopeFactory serviceScopeFactory, IPdfSignerExternal pdfSignerExternal, ITimestampExternal timestampExternal, ISigningQueueExternal signingQueueExternal,
            ICertificateValidatorExternal certificateValidatorExternal, ISignatureValidatorExternal signatureValidatorExternal, ISigningEvidenceExternal signingEvidenceExternal,
            IOptions<DigitalSignatureSettings> digitalSignatureSettings, ILogger<SigningRunner> logger, TimeProvider timeProvider)
        {
            _signingEvidenceExternal = signingEvidenceExternal;
            _certificateValidatorExternal = certificateValidatorExternal;
            _signatureValidatorExternal = signatureValidatorExternal;
            _digitalSignatureSettings = digitalSignatureSettings;
            _serviceScopeFactory = serviceScopeFactory;
            _pdfSignerExternal = pdfSignerExternal;
            _timestampExternal = timestampExternal;
            _signingQueueExternal = signingQueueExternal;
            _logger = logger;
            _timeProvider = timeProvider;
        }

        // Khởi chạy lô ký ở nền với ngân sách RAM riêng của lô
        public void Start(SigningBatch signingBatch)
        {
            _logger.LogInformation($"{nameof(Start)}, id={signingBatch.Id}");
            var budgetBytes = _digitalSignatureSettings.Value.Files.InflightMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE / SigningBatchConst.MAX_RUNNING_BATCHES;
            var running = new RunningBatch(signingBatch, budgetBytes);
            if (_runningBatches.TryAdd(signingBatch.Id, running))
            {
                _ = Task.Run(() => RunAsync(running));
            }
        }

        public void Stop(int signingBatchId)
        {
            _logger.LogInformation($"{nameof(Stop)}, id={signingBatchId}");
            if (_runningBatches.TryGetValue(signingBatchId, out var running))
            {
                running.Cancellation.Cancel();
            }
        }

        public void EnsureNotRunning(int signingBatchId)
        {
            if (_runningBatches.ContainsKey(signingBatchId))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchRunning);
            }
        }

        public SigningBatchProgressDto? GetProgress(int signingBatchId)
        {
            if (!_runningBatches.TryGetValue(signingBatchId, out var running))
            {
                return null;
            }

            return new SigningBatchProgressDto
            {
                Id = signingBatchId,
                Status = SigningBatchConst.SIGNING,
                TotalFiles = running.TotalFiles,
                SignedFiles = running.SignedFiles,
                FailedFiles = running.FailedFiles,
                IsRunning = true,
            };
        }

        public async Task RecoverAsync()
        {
            _logger.LogInformation($"{nameof(RecoverAsync)}");
            using var scope = _serviceScopeFactory.CreateScope();
            var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
            var now = GetVietnamTime();
            await khoDbContext.SigningBatchFiles
                .Where(sbf => sbf.Status == SigningBatchFileConst.SIGNING)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.PENDING)
                    .SetProperty(sbf => sbf.ModifiedDate, now));
            await khoDbContext.SigningBatches
                .Where(sb => sb.Status == SigningBatchConst.SIGNING)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(sb => sb.Status, SigningBatchConst.PAUSED)
                    .SetProperty(sb => sb.StopReason, SigningBatchConst.PAUSED_BY_RESTART_REASON)
                    .SetProperty(sb => sb.ModifiedDate, now));
        }

        private async Task RunAsync(RunningBatch running)
        {
            try
            {
                await _batchSlots.WaitAsync(running.Cancellation.Token);
                try
                {
                    await RunPipelineAsync(running);
                }
                finally
                {
                    _batchSlots.Release();
                }
            }
            catch (OperationCanceledException) when (running.Cancellation.IsCancellationRequested)
            {
                _logger.LogInformation($"{nameof(RunAsync)}, id={running.Id}, cancelled before start");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(RunAsync)}, id={running.Id}");
                await ReturnSigningFilesAsync(running);
                _signingQueueExternal.CloseSession(running.Id);
                await StopBatchAsync(running, signingBatch => FailBatch(signingBatch, SigningBatchConst.FAILED_BY_SYSTEM_REASON, running.CreatedBy, GetVietnamTime()));
            }
            finally
            {
                _runningBatches.TryRemove(running.Id, out _);
                running.Cancellation.Dispose();
            }
        }

        private async Task RunPipelineAsync(RunningBatch running)
        {
            using var storageScope = _serviceScopeFactory.CreateScope();
            var fileStorageExternal = storageScope.ServiceProvider.GetRequiredService<IFileStorageExternal>();
            PdfSigningContextDto context;
            try
            {
                context = await CreateContextAsync(running, fileStorageExternal);
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning(ex, $"{nameof(RunPipelineAsync)}, id={running.Id}, cannot create context");
                _signingQueueExternal.CloseSession(running.Id);
                await StopBatchAsync(running, signingBatch => StopByError(signingBatch, running, ex));
                return;
            }

            using var certificate = context.Certificate;
            var token = running.Cancellation.Token;
            var claimed = Channel.CreateBounded<SigningBatchFile>(SigningBatchConst.REQUEST_BATCH_SIZE);
            var prepared = Channel.CreateBounded<PreparedFile>(SigningBatchConst.PREFETCH_FILES);
            var signed = Channel.CreateBounded<SignedFile>(SigningBatchConst.REQUEST_BATCH_SIZE);

            var prepareTasks = StartWorkers(SigningBatchConst.PREPARE_WORKERS, () => PrepareAsync(running, context, fileStorageExternal, claimed.Reader, prepared.Writer, token), running);
            var signTasks = StartWorkers(SigningBatchConst.REQUEST_BATCH_SIZE, () => SignAsync(running, prepared.Reader, signed.Writer, token), running);
            var finishTasks = StartWorkers(SigningBatchConst.TSA_CONNECTIONS, () => FinishAsync(running, context, fileStorageExternal, signed.Reader, token), running);
            var tasks = new List<Task>
            {
                Guard(() => ClaimAsync(running, claimed.Writer, token), running),
                CompleteWhenDone(prepareTasks, prepared.Writer),
                CompleteWhenDone(signTasks, signed.Writer),
            };
            tasks.AddRange(prepareTasks);
            tasks.AddRange(signTasks);
            tasks.AddRange(finishTasks);

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (Exception)
            {
            }

            var failure = tasks.Where(t => t.IsFaulted).SelectMany(t => t.Exception!.InnerExceptions).FirstOrDefault(e => e is not OperationCanceledException);
            if (failure != null)
            {
                throw failure;
            }

            if (token.IsCancellationRequested)
            {
                await ReturnSigningFilesAsync(running);
                if (running.PauseReason != null)
                {
                    // Đóng phiên khi lô còn SIGNING: lúc này chưa ai mở được phiên mới cho lô, nên không đóng nhầm phiên của lần ký tiếp
                    _signingQueueExternal.CloseSession(running.Id);
                    await StopBatchAsync(running, signingBatch => PauseBatch(signingBatch, running.PauseReason, running.CreatedBy, GetVietnamTime()));
                }
                return;
            }

            await StopBatchAsync(running, signingBatch => CompleteBatch(signingBatch, running.CreatedBy, GetVietnamTime()));
            _signingQueueExternal.CloseSession(running.Id);
        }

        private async Task<PdfSigningContextDto> CreateContextAsync(RunningBatch running, IFileStorageExternal fileStorageExternal)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
            var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
            var template = await khoDbContext.Templates.AsNoTracking().FirstOrDefaultAsync(t => t.Id == running.TemplateId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotFound);

            var options = mapper.Map<PdfSigningOptionsDto>(template);
            options.Positions = mapper.Map<List<PdfSigningPositionDto>>(await khoDbContext.TemplatePositions.AsNoTracking()
                .Where(tp => tp.TemplateId == template.Id).ToListAsync());
            options.StampImage = await DownloadTemplateImageAsync(fileStorageExternal, template.StampImageObjectKey);
            options.WetSignatureImage = await DownloadTemplateImageAsync(fileStorageExternal, template.WetSignatureImageObjectKey);
            running.AllowSigningSignedPdf = template.AllowSigningSignedPdf;
            var certificate = _signingQueueExternal.CopySessionCertificate(running.Id);
            return _pdfSignerExternal.CreateContext(certificate, _certificateValidatorExternal.BuildTrustedChain(certificate, _timeProvider.GetUtcNow().UtcDateTime), options);
        }

        private static async Task<byte[]?> DownloadTemplateImageAsync(IFileStorageExternal fileStorageExternal, string? objectKey)
        {
            if (string.IsNullOrWhiteSpace(objectKey))
            {
                return null;
            }
            try
            {
                return await fileStorageExternal.DownloadAsync(objectKey);
            }
            catch (UserFriendlyException)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateImageUnreadable);
            }
        }

        // Lấy từng đợt file chờ ký; tới hạn thì kiểm lại trạng thái chứng thư, lỗi thì tạm dừng lô
        private async Task ClaimAsync(RunningBatch running, ChannelWriter<SigningBatchFile> writer, CancellationToken token)
        {
            try
            {
                while (true)
                {
                    var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                    try
                    {
                        if (nowUtc >= _signingQueueExternal.GetNextCheckAtUtc(running.Id))
                        {
                            using var sessionCertificate = _signingQueueExternal.CopySessionCertificate(running.Id);
                            var check = await _certificateValidatorExternal.CheckForSigningAsync(sessionCertificate, nowUtc, token);
                            _signingQueueExternal.SetNextCheckAtUtc(running.Id, check.NextCheckAtUtc);
                        }
                    }
                    catch (UserFriendlyException ex)
                    {
                        running.Pause(SigningBatchService.ToErrorMessage(ex));
                        return;
                    }

                    var files = await ClaimFilesAsync(running);
                    if (files.Count == 0)
                    {
                        return;
                    }
                    foreach (var file in files)
                    {
                        await writer.WriteAsync(file, token);
                    }
                }
            }
            finally
            {
                writer.TryComplete();
            }
        }

        // Chặng chuẩn bị: tải nguồn, xin RAM theo cỡ file, dựng bản nối chờ chữ ký
        private async Task PrepareAsync(RunningBatch running, PdfSigningContextDto context, IFileStorageExternal fileStorageExternal, ChannelReader<SigningBatchFile> reader,
            ChannelWriter<PreparedFile> writer, CancellationToken token)
        {
            await foreach (var file in reader.ReadAllAsync(token))
            {
                PdfPreparedSignatureDto preparedSignature;
                long grantedBytes = 0;
                long heldBytes;
                try
                {
                    var pdf = await fileStorageExternal.DownloadAsync(file.SourceObjectKey, token);
                    var evidence = await CollectEvidenceBeforeSigningAsync(running, context, file, token);
                    grantedBytes = await running.Budget.AcquireAsync(pdf.Length * SigningBatchConst.PREPARE_BYTES_FACTOR, token);
                    heldBytes = Math.Min(grantedBytes, pdf.Length);
                    await _prepareSlots.WaitAsync(token);
                    try
                    {
                        if (_pdfSignerExternal.HasSignature(pdf) && !running.AllowSigningSignedPdf)
                        {
                            throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorPdfAlreadySigned);
                        }
                        var now = _timeProvider.GetUtcNow();
                        preparedSignature = _pdfSignerExternal.Prepare(pdf, context, TimeZoneInfo.ConvertTime(now, BaseService.VietnamTimeZone).DateTime, evidence);
                    }
                    finally
                    {
                        _prepareSlots.Release();
                    }
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    running.Budget.Release(grantedBytes);
                    await MarkFailedAsync(running, file, ex);
                    continue;
                }
                running.Budget.Release(grantedBytes - heldBytes);
                await writer.WriteAsync(new PreparedFile(file, preparedSignature, heldBytes), token);
            }
        }

        // Dữ liệu kiểm tra dài hạn lấy trước để ghi vào phần được ký; không lấy được thì file vẫn ký, bổ sung sau khi có dấu thời gian
        private async Task<DssEvidenceDto?> CollectEvidenceBeforeSigningAsync(RunningBatch running, PdfSigningContextDto context, SigningBatchFile file, CancellationToken token)
        {
            try
            {
                return await _signingEvidenceExternal.CollectBeforeSigningAsync(context.Certificate, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _logger.LogWarning(ex, $"{nameof(CollectEvidenceBeforeSigningAsync)}, id={running.Id}, fileId={file.Id}, chưa lấy được dữ liệu kiểm tra dài hạn");
                return null;
            }
        }

        // Chặng ký: đưa signedAttributes cho plugin ký, file lỗi thì trả RAM đã giữ
        private async Task SignAsync(RunningBatch running, ChannelReader<PreparedFile> reader, ChannelWriter<SignedFile> writer, CancellationToken token)
        {
            await foreach (var item in reader.ReadAllAsync(token))
            {
                byte[] signature;
                try
                {
                    signature = await _signingQueueExternal.RequestSignatureAsync(running.Id, item.Prepared.SignedAttributes, token);
                }
                catch (UserFriendlyException ex) when (ResolveSignPauseReason(ex.ErrorCode) is { } pauseReason)
                {
                    running.Pause(pauseReason);
                    return;
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    running.Budget.Release(item.HeldBytes);
                    await MarkFailedAsync(running, item.File, ex);
                    continue;
                }
                await writer.WriteAsync(new SignedFile(item.File, item.Prepared, signature, item.HeldBytes), token);
            }
        }

        // Chặng hoàn tất: xin dấu thời gian, ghép CMS, lưu bản ký rồi trả RAM của file
        private async Task FinishAsync(RunningBatch running, PdfSigningContextDto context, IFileStorageExternal fileStorageExternal, ChannelReader<SignedFile> reader, CancellationToken token)
        {
            await foreach (var item in reader.ReadAllAsync(token))
            {
                byte[] timestampToken;
                DateTime timestampReceivedUtc;
                try
                {
                    timestampToken = await RequestTimestampAsync(item.Signature, token);
                    timestampReceivedUtc = _timeProvider.GetUtcNow().UtcDateTime;
                    running.ResetTimestampFailures();
                }
                catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.DigitalSignatureErrorTimestampFailed)
                {
                    running.Budget.Release(item.HeldBytes);
                    await MarkFailedAsync(running, item.File, ex);
                    if (running.CountTimestampFailure() >= SigningBatchConst.TSA_FAILURES_TO_PAUSE)
                    {
                        running.Pause(SigningBatchConst.PAUSED_BY_TSA_REASON);
                    }
                    continue;
                }

                try
                {
                    await _finishSlots.WaitAsync(token);
                    try
                    {
                        await SaveSignedFileAsync(running, context, fileStorageExternal, item, timestampToken, timestampReceivedUtc);
                    }
                    finally
                    {
                        _finishSlots.Release();
                    }
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    await MarkFailedAsync(running, item.File, ex);
                }
                running.Budget.Release(item.HeldBytes);
            }
        }

        private async Task<SignatureReportDto?> ValidateSignedAsync(byte[] signedPdf)
        {
            return (await _signatureValidatorExternal.ValidateAsync(signedPdf, false, true, CancellationToken.None)).LastOrDefault();
        }

        private async Task<byte[]> RequestTimestampAsync(byte[] signature, CancellationToken token)
        {
            await _timestampSlots.WaitAsync(token);
            try
            {
                return await _timestampExternal.RequestTokenAsync(signature, token);
            }
            finally
            {
                _timestampSlots.Release();
            }
        }

        private async Task SaveSignedFileAsync(RunningBatch running, PdfSigningContextDto context, IFileStorageExternal fileStorageExternal, SignedFile item, byte[] timestampToken,
            DateTime timestampReceivedUtc)
        {
            var signedPdf = _pdfSignerExternal.Complete(item.Prepared, item.Signature, timestampToken, context);
            var embedded = item.Prepared.Evidence;
            var ocspProducedAtUtc = embedded?.SignerOcspProducedAtUtc;
            var report = await ValidateSignedAsync(signedPdf);
            // Dữ liệu ghi trước lúc ký đã cũ, thiếu hoặc không khớp máy TSA: lấy lại và nối sau chữ ký để không mất dữ liệu kiểm lâu dài.
            // Lấy lỗi thì file giữ mức đang có, không làm hỏng chữ ký đã có dấu thời gian
            if (embedded == null || report?.PadesLevel == SignatureValidationConst.PADES_B_T || !_signingEvidenceExternal.CoversTimestamp(embedded, timestampToken))
            {
                try
                {
                    var evidence = await _signingEvidenceExternal.CollectAsync(context.Certificate, timestampToken, timestampReceivedUtc, CancellationToken.None);
                    signedPdf = _pdfSignerExternal.AppendDss(signedPdf, evidence);
                    ocspProducedAtUtc = evidence.SignerOcspProducedAtUtc;
                    report = await ValidateSignedAsync(signedPdf);
                    _logger.LogWarning($"{nameof(SaveSignedFileAsync)}, id={running.Id}, fileId={item.File.Id}, phải nối dữ liệu kiểm tra sau chữ ký");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"{nameof(SaveSignedFileAsync)}, id={running.Id}, fileId={item.File.Id}, không bổ sung được dữ liệu kiểm tra dài hạn");
                }
            }

            if (report == null || report.Conclusion == SignatureValidationConst.CONCLUSION_INVALID)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSignatureInvalid);
            }
            var signedObjectKey = SigningBatchService.BuildSignedObjectKey(running.Id, item.File.Id);
            using (var content = new MemoryStream(signedPdf))
            {
                await fileStorageExternal.UploadPrivateAsync(content, signedObjectKey, SigningBatchConst.PDF_CONTENT_TYPE);
            }

            var timestampedAtUtc = _timestampExternal.ReadTimeUtc(timestampToken);
            DateTime? timestampedAt = timestampedAtUtc.HasValue ? TimeZoneInfo.ConvertTimeFromUtc(timestampedAtUtc.Value, BaseService.VietnamTimeZone) : null;
            var signedSha256 = Convert.ToHexString(SHA256.HashData(signedPdf));
            DateTime? ocspProducedAt = ocspProducedAtUtc.HasValue ? TimeZoneInfo.ConvertTimeFromUtc(ocspProducedAtUtc.Value, BaseService.VietnamTimeZone) : null;
            var now = GetVietnamTime();
            // Chốt file Đã ký và cộng số file đã ký của lô cùng một transaction để số liệu lô luôn khớp số file
            using (var scope = _serviceScopeFactory.CreateScope())
            {
                var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
                await using var transaction = await khoDbContext.Database.BeginTransactionAsync();
                await khoDbContext.SigningBatchFiles
                    .Where(sbf => sbf.Id == item.File.Id)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(sbf => sbf.Status, SigningBatchFileConst.DONE)
                        .SetProperty(sbf => sbf.SignedObjectKey, signedObjectKey)
                        .SetProperty(sbf => sbf.SignedSha256, signedSha256)
                        .SetProperty(sbf => sbf.PadesLevel, report.PadesLevel)
                        .SetProperty(sbf => sbf.OcspProducedAt, ocspProducedAt)
                        .SetProperty(sbf => sbf.SignedAt, item.Prepared.SignedAt)
                        .SetProperty(sbf => sbf.TimestampedAt, timestampedAt)
                        .SetProperty(sbf => sbf.IsSignatureValid, true)
                        .SetProperty(sbf => sbf.SignatureValidationMessage, (string?)null)
                        .SetProperty(sbf => sbf.ErrorMessage, (string?)null)
                        .SetProperty(sbf => sbf.ModifiedBy, running.CreatedBy)
                        .SetProperty(sbf => sbf.ModifiedDate, now));
                await khoDbContext.SigningBatches
                    .Where(sb => sb.Id == running.Id)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(sb => sb.SignedFiles, sb => sb.SignedFiles + 1)
                        .SetProperty(sb => sb.ModifiedDate, now));
                await transaction.CommitAsync();
            }
            running.CountSigned();
            await ApplySystemSigningAsync(running, item.File.Id);
            // File đã chốt Đã ký: dọn bản nguồn lỗi thì chỉ ghi log, bản nguồn còn sót được dọn khi xoá lô
            try
            {
                await fileStorageExternal.DeleteAsync(item.File.SourceObjectKey);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(SaveSignedFileAsync)}, id={running.Id}, fileId={item.File.Id}, không xoá được file nguồn");
            }
        }

        // File của lô ký văn bản trên kho: giao bản đã ký cho đối tượng nghiệp vụ; lỗi chỉ ghi log, file vẫn Đã ký và lỗi lưu ở dòng nối
        private async Task ApplySystemSigningAsync(RunningBatch running, int signingBatchFileId)
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISystemSigningService>().ApplySignedFile(signingBatchFileId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ApplySystemSigningAsync)}, id={running.Id}, fileId={signingBatchFileId}");
            }
        }

        private async Task MarkFailedAsync(RunningBatch running, SigningBatchFile file, Exception exception)
        {
            _logger.LogWarning(exception, $"{nameof(MarkFailedAsync)}, id={running.Id}, fileId={file.Id}");
            var errorMessage = SigningBatchService.ToErrorMessage(exception);
            var now = GetVietnamTime();
            using var scope = _serviceScopeFactory.CreateScope();
            var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
            // Đánh lỗi file và cộng số file lỗi của lô cùng một transaction để số liệu lô luôn khớp số file
            await using var transaction = await khoDbContext.Database.BeginTransactionAsync();
            await khoDbContext.SigningBatchFiles
                .Where(sbf => sbf.Id == file.Id)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.FAILED)
                    .SetProperty(sbf => sbf.ErrorMessage, errorMessage)
                    .SetProperty(sbf => sbf.ModifiedBy, running.CreatedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, now));
            await khoDbContext.SigningBatches
                .Where(sb => sb.Id == running.Id)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(sb => sb.FailedFiles, sb => sb.FailedFiles + 1)
                    .SetProperty(sb => sb.ModifiedDate, now));
            await transaction.CommitAsync();
            running.CountFailed();
        }

        private async Task ReturnSigningFilesAsync(RunningBatch running)
        {
            var now = GetVietnamTime();
            using var scope = _serviceScopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<KhoDbContext>().SigningBatchFiles
                .Where(sbf => sbf.SigningBatchId == running.Id && sbf.Status == SigningBatchFileConst.SIGNING)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.PENDING)
                    .SetProperty(sbf => sbf.ModifiedBy, running.CreatedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, now));
        }

        // Chốt trạng thái cuối của lô; lô đã rời trạng thái đang ký (người dùng tạm dừng / huỷ) thì giữ nguyên
        private async Task StopBatchAsync(RunningBatch running, Action<SigningBatch> stop)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
            var signingBatch = await khoDbContext.SigningBatches.FirstOrDefaultAsync(sb => sb.Id == running.Id);
            if (signingBatch == null)
            {
                return;
            }
            if (signingBatch.Status != SigningBatchConst.SIGNING)
            {
                _logger.LogInformation($"{nameof(StopBatchAsync)}, id={running.Id}, status={signingBatch.Status}");
                return;
            }
            stop(signingBatch);
            await khoDbContext.SaveChangesAsync();
        }

        private void StopByError(SigningBatch signingBatch, RunningBatch running, UserFriendlyException exception)
        {
            if (exception.ErrorCode == ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen)
            {
                PauseBatch(signingBatch, SigningBatchConst.PAUSED_BY_SESSION_REASON, running.CreatedBy, GetVietnamTime());
                return;
            }
            FailBatch(signingBatch, SigningBatchService.ToErrorMessage(exception), running.CreatedBy, GetVietnamTime());
        }

        private static void PauseBatch(SigningBatch signingBatch, string? stopReason, string? modifiedBy, DateTime modifiedDate)
        {
            signingBatch.Status = SigningBatchConst.PAUSED;
            signingBatch.StopReason = stopReason;
            signingBatch.ModifiedBy = modifiedBy;
            signingBatch.ModifiedDate = modifiedDate;
        }

        private static void FailBatch(SigningBatch signingBatch, string stopReason, string? modifiedBy, DateTime modifiedDate)
        {
            signingBatch.Status = SigningBatchConst.FAILED;
            signingBatch.StopReason = stopReason;
            signingBatch.FinishedAt = modifiedDate;
            signingBatch.ModifiedBy = modifiedBy;
            signingBatch.ModifiedDate = modifiedDate;
        }

        // Ký hết: còn file lỗi thì lô Lỗi để người dùng ký lại các file lỗi, không thì Xong
        private static void CompleteBatch(SigningBatch signingBatch, string? modifiedBy, DateTime modifiedDate)
        {
            if (signingBatch.FailedFiles > 0)
            {
                FailBatch(signingBatch, SigningBatchConst.FAILED_FILES_REASON, modifiedBy, modifiedDate);
                return;
            }
            signingBatch.Status = SigningBatchConst.DONE;
            signingBatch.FinishedAt = modifiedDate;
            signingBatch.ModifiedBy = modifiedBy;
            signingBatch.ModifiedDate = modifiedDate;
        }

        // Lấy một đợt file chờ ký theo thứ tự rồi chuyển sang đang ký; chỉ runner của lô lấy file nên không tranh nhau
        private async Task<List<SigningBatchFile>> ClaimFilesAsync(RunningBatch running)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
            var files = await khoDbContext.SigningBatchFiles
                .AsNoTracking()
                .Where(sbf => sbf.SigningBatchId == running.Id && sbf.Status == SigningBatchFileConst.PENDING)
                .OrderBy(sbf => sbf.Order)
                .Take(SigningBatchConst.REQUEST_BATCH_SIZE)
                .ToListAsync();
            var ids = files.Select(sbf => sbf.Id).ToList();
            var now = GetVietnamTime();
            await khoDbContext.SigningBatchFiles
                .Where(sbf => ids.Contains(sbf.Id) && sbf.Status == SigningBatchFileConst.PENDING)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.SIGNING)
                    .SetProperty(sbf => sbf.ModifiedBy, running.CreatedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, now));
            return files;
        }

        // Phía máy người ký ngừng trả lời (phiên đóng hoặc quá hạn chờ chữ ký) thì cả lô tạm dừng, không đánh lỗi từng file;
        // lỗi riêng của một chữ ký (sai khoá, rác) chỉ làm hỏng đúng file đó
        private static string? ResolveSignPauseReason(int errorCode)
        {
            return errorCode switch
            {
                ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen => SigningBatchConst.PAUSED_BY_SESSION_REASON,
                ErrorCodes.DigitalSignatureErrorSigningRequestTimeout => SigningBatchConst.PAUSED_BY_SIGNATURE_TIMEOUT_REASON,
                _ => null,
            };
        }

        private static List<Task> StartWorkers(int count, Func<Task> work, RunningBatch running)
        {
            return Enumerable.Range(0, count).Select(_ => Guard(work, running)).ToList();
        }

        private static async Task Guard(Func<Task> work, RunningBatch running)
        {
            try
            {
                await work();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                running.Cancellation.Cancel();
                throw;
            }
        }

        private static async Task CompleteWhenDone<T>(IEnumerable<Task> tasks, ChannelWriter<T> writer)
        {
            try
            {
                await Task.WhenAll(tasks);
            }
            finally
            {
                writer.TryComplete();
            }
        }

        private DateTime GetVietnamTime()
        {
            return TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), BaseService.VietnamTimeZone).DateTime;
        }

        private sealed record PreparedFile(SigningBatchFile File, PdfPreparedSignatureDto Prepared, long HeldBytes);

        private sealed record SignedFile(SigningBatchFile File, PdfPreparedSignatureDto Prepared, byte[] Signature, long HeldBytes);

        private sealed class RunningBatch(SigningBatch signingBatch, long budgetBytes)
        {
            private int _signedFiles = signingBatch.SignedFiles;
            private int _failedFiles = signingBatch.FailedFiles;
            private int _timestampFailures;

            public int Id { get; } = signingBatch.Id;
            public int TemplateId { get; } = signingBatch.TemplateId;
            public string? CreatedBy { get; } = signingBatch.CreatedBy;
            public int TotalFiles { get; } = signingBatch.TotalFiles;
            public int SignedFiles => Volatile.Read(ref _signedFiles);
            public int FailedFiles => Volatile.Read(ref _failedFiles);
            public bool AllowSigningSignedPdf { get; set; }
            public string? PauseReason { get; private set; }
            public CancellationTokenSource Cancellation { get; } = new();
            public ByteBudget Budget { get; } = new(budgetBytes);

            public void CountSigned()
            {
                Interlocked.Increment(ref _signedFiles);
            }

            public void CountFailed()
            {
                Interlocked.Increment(ref _failedFiles);
            }

            public int CountTimestampFailure()
            {
                return Interlocked.Increment(ref _timestampFailures);
            }

            public void ResetTimestampFailures()
            {
                Interlocked.Exchange(ref _timestampFailures, 0);
            }

            // Runner đã bị dừng từ ngoài (người dùng tạm dừng / huỷ, phiên đã đóng) thì lỗi phiên của worker chỉ là hệ quả, không ghi lý do:
            // ghi vào thì lúc thoát runner đóng phiên thêm lần nữa, trúng phiên mới người dùng vừa mở để ký tiếp
            public void Pause(string reason)
            {
                if (Cancellation.IsCancellationRequested)
                {
                    return;
                }
                PauseReason ??= reason;
                Cancellation.Cancel();
            }
        }
    }
}
