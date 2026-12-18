using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.infrastructure.external.FormTemplate.Base;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;

namespace kho.be.infrastructure.external.FormTemplate.Implements
{
    public class FormTemplatePdfExternal : IFormTemplatePdfExternal
    {
        private readonly ILogger<FormTemplatePdfExternal> _logger;

        public FormTemplatePdfExternal(ILogger<FormTemplatePdfExternal> logger)
        {
            _logger = logger;
            // Font resolver của PDFsharp là toàn cục, dùng chung với mặt chữ ký số
            PdfSharpSetup.EnsureFontResolver(new AppearanceFontResolver());
        }

        public byte[] Render(string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data, bool preview)
        {
            if (!FormTemplateLayouts.LAYOUTS.TryGetValue(code, out var layout))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFormTemplateNotFound);
            }
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var writer = new FormPdfWriter();
                    layout(new FormRenderContext(writer, textValues, data, preview));
                    return writer.Save();
                }
                catch (Exception ex)
                {
                    // Thiếu font hay lỗi PDFsharp đều trả một mã, chi tiết ghi log
                    _logger.LogError(ex, $"{nameof(Render)} code={code}");
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFormPdfRenderFailed);
                }
            }
        }
    }
}
