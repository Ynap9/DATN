using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using sh.be.applications.Module.DigitalSignature.Interfaces.Queries;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Threading.Channels;

namespace sh.be.applications.Module.DigitalSignature.Implements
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

        public SigningBatchProgressDto? GetProgress(int signingBatchId, string? userId)
        {
            if (!_runningBatches.TryGetValue(signingBatchId, out var running) || running.CreatedBy != userId)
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
            await scope.ServiceProvider.GetRequiredService<ISigningBatchRepository>()
                .PauseInterruptedAsync(SigningBatchConst.PAUSED_BY_RESTART_REASON, GetVietnamTime());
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
                await StopBatchAsync(running, signingBatch => signingBatch.Fail(SigningBatchConst.FAILED_BY_SYSTEM_REASON, running.CreatedBy, GetVietnamTime()));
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
                    await StopBatchAsync(running, signingBatch => signingBatch.Pause(running.PauseReason, running.CreatedBy, GetVietnamTime()));
                }
                return;
            }

            await StopBatchAsync(running, signingBatch => signingBatch.Complete(running.CreatedBy, GetVietnamTime()));
            _signingQueueExternal.CloseSession(running.Id);
        }

        private async Task<PdfSigningContextDto> CreateContextAsync(RunningBatch running, IFileStorageExternal fileStorageExternal)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var templateRepository = scope.ServiceProvider.GetRequiredService<ITemplateRepository>();
            var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
            var template = await templateRepository.FindByIdAsync(running.TemplateId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotFound);

            var options = mapper.Map<PdfSigningOptionsDto>(template);
            options.Positions = mapper.Map<List<PdfSigningPositionDto>>(await templateRepository.GetPositionsAsync(template.Id));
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
                        running.Pause(SigningBatchDomainService.ToErrorMessage(ex));
                        return;
                    }

                    using var scope = _serviceScopeFactory.CreateScope();
                    var files = await scope.ServiceProvider.GetRequiredService<ISigningBatchRepository>()
                        .ClaimFilesAsync(running.Id, SigningBatchConst.REQUEST_BATCH_SIZE, running.CreatedBy, GetVietnamTime());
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
                    byte[] pdf;
                    if (file.HasProjectSource())
                    {
                        // Lô theo dự án: đọc PDF của văn bản đại diện, ưu tiên object key trên kho của hệ thống, không khớp thì tải qua HTTP
                        using var sourceScope = _serviceScopeFactory.CreateScope();
                        var fileUrl = await sourceScope.ServiceProvider.GetRequiredService<ISigningSourceQuery>().FindFileUrl(int.Parse(file.DocumentId!))
                            ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
                        var maxBytes = _digitalSignatureSettings.Value.Files.MaxMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE;
                        var objectKey = fileStorageExternal.TryGetObjectKey(fileUrl);
                        if (objectKey != null)
                        {
                            pdf = await fileStorageExternal.DownloadAsync(objectKey, token);
                        }
                        else
                        {
                            await using var source = (await sourceScope.ServiceProvider.GetRequiredService<IFileDownloadExternal>().OpenPdfAsync(fileUrl, token)).Content;
                            using var buffer = new MemoryStream();
                            var chunk = new byte[SigningBatchConst.SOURCE_READ_CHUNK_BYTES];
                            int read;
                            while ((read = await source.ReadAsync(chunk, token)) > 0)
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
                        await sourceScope.ServiceProvider.GetRequiredService<ISigningBatchRepository>()
                            .SetFileSourceSha256Async(file, Convert.ToHexString(SHA256.HashData(pdf)), running.CreatedBy, GetVietnamTime());
                    }
                    else
                    {
                        pdf = await fileStorageExternal.DownloadAsync(file.SourceObjectKey, token);
                    }
                    grantedBytes = await running.Budget.AcquireAsync(pdf.Length * SigningBatchConst.PREPARE_BYTES_FACTOR, token);
                    heldBytes = Math.Min(grantedBytes, pdf.Length);
                    await _prepareSlots.WaitAsync(token);
                    try
                    {
                        SigningBatchDomainService.EnsureSignable(_pdfSignerExternal.HasSignature(pdf), running.AllowSigningSignedPdf);
                        var now = _timeProvider.GetUtcNow();
                        preparedSignature = _pdfSignerExternal.Prepare(pdf, context, TimeZoneInfo.ConvertTime(now, BaseService.VietnamTimeZone).DateTime);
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
                catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen)
                {
                    running.Pause(SigningBatchConst.PAUSED_BY_SESSION_REASON);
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
            // Bằng chứng thu hồi lấy sau token TSA; lỗi thì file đã ký giữ mức B-T, không làm hỏng chữ ký đã có dấu thời gian
            DateTime? ocspProducedAtUtc = null;
            try
            {
                var evidence = await _signingEvidenceExternal.CollectAsync(context.Certificate, timestampToken, timestampReceivedUtc, CancellationToken.None);
                signedPdf = _pdfSignerExternal.AppendDss(signedPdf, evidence);
                ocspProducedAtUtc = evidence.SignerOcspProducedAtUtc;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(SaveSignedFileAsync)}, id={running.Id}, fileId={item.File.Id}, không nhúng được DSS, file giữ mức B-T");
            }

            var report = (await _signatureValidatorExternal.ValidateAsync(signedPdf, false, true, CancellationToken.None)).LastOrDefault();
            if (report == null || report.Conclusion == SignatureValidationConst.CONCLUSION_INVALID)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSignatureInvalid);
            }
            var signedObjectKey = SigningBatchDomainService.BuildSignedObjectKey(running.Id, item.File.Order);
            using (var content = new MemoryStream(signedPdf))
            {
                await fileStorageExternal.UploadPrivateAsync(content, signedObjectKey, SigningBatchConst.PDF_CONTENT_TYPE);
            }

            var timestampedAtUtc = _timestampExternal.ReadTimeUtc(timestampToken);
            DateTime? timestampedAt = timestampedAtUtc.HasValue ? TimeZoneInfo.ConvertTimeFromUtc(timestampedAtUtc.Value, BaseService.VietnamTimeZone) : null;
            using (var scope = _serviceScopeFactory.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<ISigningBatchRepository>()
                    .MarkFileSignedAsync(item.File, signedObjectKey, Convert.ToHexString(SHA256.HashData(signedPdf)), report.PadesLevel,
                        ocspProducedAtUtc.HasValue ? TimeZoneInfo.ConvertTimeFromUtc(ocspProducedAtUtc.Value, BaseService.VietnamTimeZone) : null,
                        item.Prepared.SignedAt, timestampedAt, running.CreatedBy, GetVietnamTime());
            }
            running.CountSigned();
            if (item.File.HasProjectSource())
            {
                using var markScope = _serviceScopeFactory.CreateScope();
                await markScope.ServiceProvider.GetRequiredService<ISigningSourceService>()
                    .MarkSigned(int.Parse(item.File.DocumentId!), running.Id, signedObjectKey, GetVietnamTime());
            }
            else
            {
                await fileStorageExternal.DeleteAsync(item.File.SourceObjectKey);
            }
        }

        private async Task MarkFailedAsync(RunningBatch running, SigningBatchFile file, Exception exception)
        {
            _logger.LogWarning(exception, $"{nameof(MarkFailedAsync)}, id={running.Id}, fileId={file.Id}");
            using var scope = _serviceScopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ISigningBatchRepository>()
                .MarkFileFailedAsync(file, SigningBatchDomainService.ToErrorMessage(exception), running.CreatedBy, GetVietnamTime());
            running.CountFailed();
        }

        private async Task ReturnSigningFilesAsync(RunningBatch running)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ISigningBatchRepository>().ReturnSigningFilesAsync(running.Id, running.CreatedBy, GetVietnamTime());
        }

        private async Task StopBatchAsync(RunningBatch running, Action<SigningBatch> stop)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var signingBatchRepository = scope.ServiceProvider.GetRequiredService<ISigningBatchRepository>();
            var signingBatch = await signingBatchRepository.FindByIdAsync(running.Id);
            if (signingBatch == null)
            {
                return;
            }

            try
            {
                stop(signingBatch);
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogInformation($"{nameof(StopBatchAsync)}, id={running.Id}, status={signingBatch.Status}, code={ex.ErrorCode}");
                return;
            }
            signingBatchRepository.Update(signingBatch);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        private void StopByError(SigningBatch signingBatch, RunningBatch running, UserFriendlyException exception)
        {
            if (exception.ErrorCode == ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen)
            {
                signingBatch.Pause(SigningBatchConst.PAUSED_BY_SESSION_REASON, running.CreatedBy, GetVietnamTime());
                return;
            }
            signingBatch.Fail(SigningBatchDomainService.ToErrorMessage(exception), running.CreatedBy, GetVietnamTime());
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

            public void Pause(string reason)
            {
                PauseReason ??= reason;
                Cancellation.Cancel();
            }
        }
    }
}
