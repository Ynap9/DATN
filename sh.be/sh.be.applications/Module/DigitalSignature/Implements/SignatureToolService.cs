using AutoMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.DigitalSignature.Dtos.Tool;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Diagnostics;
using System.Security.Cryptography;

namespace sh.be.applications.Module.DigitalSignature.Implements
{
    public class SignatureToolService : BaseService, ISignatureToolService
    {
        private readonly IPdfSignerExternal _pdfSignerExternal;
        private readonly ISignatureValidatorExternal _signatureValidatorExternal;
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly ITimestampExternal _timestampExternal;
        private readonly IPluginSetupExternal _pluginSetupExternal;
        private readonly IOptions<DigitalSignatureSettings> _digitalSignatureSettings;

        public SignatureToolService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SignatureToolService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPdfSignerExternal pdfSignerExternal, ISignatureValidatorExternal signatureValidatorExternal, ICertificateValidatorExternal certificateValidatorExternal,
            ITimestampExternal timestampExternal, IPluginSetupExternal pluginSetupExternal, IOptions<DigitalSignatureSettings> digitalSignatureSettings
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _pdfSignerExternal = pdfSignerExternal;
            _signatureValidatorExternal = signatureValidatorExternal;
            _certificateValidatorExternal = certificateValidatorExternal;
            _timestampExternal = timestampExternal;
            _pluginSetupExternal = pluginSetupExternal;
            _digitalSignatureSettings = digitalSignatureSettings;
        }

        // Kiểm chữ ký của một file PDF đọc thẳng từ luồng tải lên, không lưu file và không ghi DB
        public async Task<VerifySignatureResultDto> Verify(VerifySignatureDto dto, CancellationToken cancellationToken)
        {
            var file = dto.File;
            _logger.LogInformation($"{nameof(Verify)}, fileName={file.FileName}, length={file.Length}");
            var maxBytes = _digitalSignatureSettings.Value.Files.MaxMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE;
            if (file.Length <= 0 || file.Length > maxBytes || !file.FileName.EndsWith(SignatureToolConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorVerifyFileInvalid);
            }

            byte[] pdf;
            await using (var content = file.OpenReadStream())
            {
                using var buffer = new MemoryStream((int)file.Length);
                await content.CopyToAsync(buffer, cancellationToken);
                pdf = buffer.ToArray();
            }

            var result = new VerifySignatureResultDto
            {
                FileName = file.FileName,
                SizeBytes = pdf.Length,
                Sha256 = Convert.ToHexString(SHA256.HashData(pdf)),
            };

            try
            {
                if (!_pdfSignerExternal.HasSignature(pdf))
                {
                    result.Message = SignatureToolConst.MESSAGE_NO_SIGNATURE;
                    return result;
                }
                result.Reports = await _signatureValidatorExternal.ValidateAsync(pdf, true, false, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, $"{nameof(Verify)}, unreadable, fileName={file.FileName}");
                result.Message = SignatureToolConst.MESSAGE_UNREADABLE;
            }
            return result;
        }

        // Thử từng điều kiện cần để ký chạy được; mỗi mục độc lập, một mục lỗi không chặn mục khác
        public async Task<DiagnosticDto> Diagnose(CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(Diagnose)}");
            var items = new List<DiagnosticItemDto>
            {
                CheckFont(),
                CheckTrustedCas(),
                await CheckOcspAsync(cancellationToken),
                await CheckTsaAsync(cancellationToken),
                CheckPlugin(),
            };
            return new DiagnosticDto { Items = items };
        }

        private DiagnosticItemDto CheckFont()
        {
            var hasFont = _pdfSignerExternal.HasFont(TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT);
            return Item(SignatureToolConst.DIAGNOSTIC_FONT, SignatureToolConst.NAME_FONT,
                hasFont ? SignatureToolConst.DIAGNOSTIC_OK : SignatureToolConst.DIAGNOSTIC_FAILED,
                hasFont ? SignatureToolConst.MESSAGE_FONT_OK : SignatureToolConst.MESSAGE_FONT_MISSING);
        }

        private DiagnosticItemDto CheckTrustedCas()
        {
            var summary = _certificateValidatorExternal.GetPinnedSummary();
            var loaded = summary.RootCount + summary.IntermediateCount;
            if (loaded == 0)
            {
                return Item(SignatureToolConst.DIAGNOSTIC_TRUSTED_CAS, SignatureToolConst.NAME_TRUSTED_CAS, SignatureToolConst.DIAGNOSTIC_FAILED, SignatureToolConst.MESSAGE_TRUSTED_CAS_EMPTY);
            }
            if (loaded < summary.ConfiguredCount)
            {
                return Item(SignatureToolConst.DIAGNOSTIC_TRUSTED_CAS, SignatureToolConst.NAME_TRUSTED_CAS, SignatureToolConst.DIAGNOSTIC_WARNING,
                    string.Format(SignatureToolConst.MESSAGE_TRUSTED_CAS_MISSING, loaded, summary.ConfiguredCount, summary.RootCount, summary.IntermediateCount));
            }
            return Item(SignatureToolConst.DIAGNOSTIC_TRUSTED_CAS, SignatureToolConst.NAME_TRUSTED_CAS, SignatureToolConst.DIAGNOSTIC_OK,
                string.Format(SignatureToolConst.MESSAGE_TRUSTED_CAS_OK, summary.RootCount, summary.IntermediateCount));
        }

        private async Task<DiagnosticItemDto> CheckOcspAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(SignatureToolConst.DIAGNOSTIC_OCSP_TIMEOUT_SECONDS));
                var result = await _certificateValidatorExternal.CheckPinnedOcspAsync(timeout.Token);
                if (result == null)
                {
                    return Item(SignatureToolConst.DIAGNOSTIC_OCSP, SignatureToolConst.NAME_OCSP, SignatureToolConst.DIAGNOSTIC_WARNING, SignatureToolConst.MESSAGE_OCSP_SKIPPED);
                }
                return Item(SignatureToolConst.DIAGNOSTIC_OCSP, SignatureToolConst.NAME_OCSP, SignatureToolConst.DIAGNOSTIC_OK, SignatureToolConst.MESSAGE_OCSP_OK);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, $"{nameof(CheckOcspAsync)}");
                return Item(SignatureToolConst.DIAGNOSTIC_OCSP, SignatureToolConst.NAME_OCSP, SignatureToolConst.DIAGNOSTIC_FAILED, SignatureToolConst.MESSAGE_OCSP_FAILED);
            }
        }

        private async Task<DiagnosticItemDto> CheckTsaAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(SignatureToolConst.DIAGNOSTIC_TSA_TIMEOUT_SECONDS));
                var stopwatch = Stopwatch.StartNew();
                await _timestampExternal.RequestTokenAsync(RandomNumberGenerator.GetBytes(SignatureToolConst.DIAGNOSTIC_TSA_PROBE_BYTES), timeout.Token);
                return Item(SignatureToolConst.DIAGNOSTIC_TSA, SignatureToolConst.NAME_TSA, SignatureToolConst.DIAGNOSTIC_OK,
                    string.Format(SignatureToolConst.MESSAGE_TSA_OK, stopwatch.ElapsedMilliseconds));
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, $"{nameof(CheckTsaAsync)}");
                return Item(SignatureToolConst.DIAGNOSTIC_TSA, SignatureToolConst.NAME_TSA, SignatureToolConst.DIAGNOSTIC_FAILED, SignatureToolConst.MESSAGE_TSA_FAILED);
            }
        }

        private DiagnosticItemDto CheckPlugin()
        {
            var versions = SigningBatchDomainService.ResolveSupportedPluginVersions(_pluginSetupExternal.GetSupportedVersions());
            return Item(SignatureToolConst.DIAGNOSTIC_PLUGIN, SignatureToolConst.NAME_PLUGIN, SignatureToolConst.DIAGNOSTIC_OK,
                string.Format(SignatureToolConst.MESSAGE_PLUGIN, string.Join(", ", versions)));
        }

        private static DiagnosticItemDto Item(string key, string name, int status, string message)
        {
            return new DiagnosticItemDto { Key = key, Name = name, Status = status, Message = message };
        }
    }
}
