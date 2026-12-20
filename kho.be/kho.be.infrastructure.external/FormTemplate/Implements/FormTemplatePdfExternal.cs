using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.infrastructure.external.FormTemplate.Base;
using kho.be.shared.Constants.Category;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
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
            return RenderWith(() => new FormPdfWriter(), code, textValues, data, preview);
        }

        public byte[] RenderDocx(string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data)
        {
            return RenderWith(() => new FormDocxWriter(), code, textValues, data, preview: false);
        }

        public byte[] RenderList(string title, string subtitle, IReadOnlyList<string> columns, IReadOnlyList<double> weights, IReadOnlyList<string[]> rows)
        {
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var writer = new FormPdfWriter();
                    writer.Paragraph(title, FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Center);
                    writer.Paragraph(subtitle, FormPdfConst.BODY_SIZE, italic: true, align: FormAlign.Center);
                    writer.Space(FormPdfConst.PARAGRAPH_SPACING);
                    writer.Table(columns, weights, rows, String.Empty, FormPdfConst.TABLE_SIZE);
                    return writer.Save();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(RenderList)} title={title}");
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFormPdfRenderFailed);
                }
            }
        }

        public byte[] Merge(IReadOnlyList<byte[]> pdfs)
        {
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var output = new PdfDocument();
                    foreach (var pdf in pdfs)
                    {
                        using var input = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import);
                        foreach (var page in input.Pages)
                        {
                            output.AddPage(page);
                        }
                    }
                    using var stream = new MemoryStream();
                    output.Save(stream);
                    return stream.ToArray();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(Merge)} count={pdfs.Count}");
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFormPdfRenderFailed);
                }
            }
        }

        // Bản DOCX cũng đo chữ bằng PDFsharp nên dựng trong cùng khoá
        private byte[] RenderWith(Func<FormWriter> createWriter, string code, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data, bool preview)
        {
            if (!FormTemplateLayouts.LAYOUTS.TryGetValue(code, out var layout))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorFormTemplateNotFound);
            }
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var writer = createWriter();
                    layout(new FormRenderContext(writer, textValues, data, preview));
                    return writer.Save();
                }
                catch (Exception ex)
                {
                    // Thiếu font hay lỗi PDFsharp đều trả một mã, chi tiết ghi log
                    _logger.LogError(ex, $"{nameof(RenderWith)} code={code}");
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorFormPdfRenderFailed);
                }
            }
        }
    }
}
