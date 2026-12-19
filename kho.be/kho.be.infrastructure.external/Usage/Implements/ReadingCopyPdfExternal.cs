using kho.be.applications.Base.Interfaces.External.Usage;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;
using PdfSharp.Pdf.IO;

namespace kho.be.infrastructure.external.Usage.Implements
{
    public class ReadingCopyPdfExternal : IReadingCopyPdfExternal
    {
        private readonly ILogger<ReadingCopyPdfExternal> _logger;

        public ReadingCopyPdfExternal(ILogger<ReadingCopyPdfExternal> logger)
        {
            _logger = logger;
            // Font resolver của PDFsharp là toàn cục, dùng chung với mặt chữ ký số và biểu mẫu
            PdfSharpSetup.EnsureFontResolver(new AppearanceFontResolver());
        }

        public byte[] AddArchiveName(byte[] pdf, string archiveName)
        {
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var input = new MemoryStream(pdf);
                    using var document = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
                    var font = new XFont(FormPdfConst.FONT_FAMILY, ArchiveSearchConst.READING_COPY_FONT_SIZE);
                    var gray = ArchiveSearchConst.READING_COPY_TEXT_GRAY;
                    var brush = new XSolidBrush(XColor.FromArgb(gray, gray, gray));
                    foreach (var page in document.Pages)
                    {
                        // Append vẽ đè lên nội dung trang, không thay luồng nội dung gốc
                        using var graphics = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
                        var size = graphics.PageSize;
                        var lineHeight = ArchiveSearchConst.READING_COPY_FONT_SIZE * ArchiveSearchConst.READING_COPY_LINE_HEIGHT_RATIO;
                        var line = new XRect(0, size.Height - ArchiveSearchConst.READING_COPY_BOTTOM_MARGIN - lineHeight, size.Width, lineHeight);
                        graphics.DrawString(archiveName, font, brush, line, XStringFormats.Center);
                    }
                    using var output = new MemoryStream();
                    document.Save(output, false);
                    return output.ToArray();
                }
                catch (Exception ex)
                {
                    // PDF hỏng, có mật khẩu hay thiếu font đều trả một mã, chi tiết ghi log
                    _logger.LogError(ex, $"{nameof(AddArchiveName)} size={pdf.Length}");
                    throw new UserFriendlyException(ErrorCodes.UsageErrorSearchReadingCopyFailed);
                }
            }
        }
    }
}
