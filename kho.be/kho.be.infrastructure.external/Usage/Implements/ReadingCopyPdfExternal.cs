using kho.be.applications.Base.Interfaces.External.Usage;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf.Structure;
using PdfSharp.UniversalAccessibility;

namespace kho.be.infrastructure.external.Usage.Implements
{
    public class ReadingCopyPdfExternal : IReadingCopyPdfExternal
    {
        private const double MillimetreToPoint = 72 / 25.4;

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
                    PdfSignatureFlattener.Flatten(document);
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
                    return Save(document);
                }
                catch (Exception ex)
                {
                    // PDF hỏng, có mật khẩu hay thiếu font đều trả một mã, chi tiết ghi log
                    _logger.LogError(ex, $"{nameof(AddArchiveName)} size={pdf.Length}");
                    throw new UserFriendlyException(ErrorCodes.UsageErrorSearchReadingCopyFailed);
                }
            }
        }

        public byte[] ExtractPages(byte[] pdf, int fromPage, int toPage)
        {
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var input = new MemoryStream(pdf);
                    using var source = PdfReader.Open(input, PdfDocumentOpenMode.Import);
                    if (fromPage < 1 || toPage < fromPage || toPage > source.PageCount)
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPageRangeInvalid);
                    }
                    using var document = new PdfDocument();
                    for (var index = fromPage - 1; index < toPage; index++)
                    {
                        document.AddPage(source.Pages[index]);
                    }
                    return Save(document);
                }
                catch (UserFriendlyException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(ExtractPages)} size={pdf.Length}, from={fromPage}, to={toPage}");
                    throw new UserFriendlyException(ErrorCodes.UsageErrorCopyFailed);
                }
            }
        }

        public byte[] AddCopyMark(byte[] pdf)
        {
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var input = new MemoryStream(pdf);
                    using var document = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
                    using var graphics = XGraphics.FromPdfPage(document.Pages[0], XGraphicsPdfPageOptions.Append);
                    var font = new XFont(FormPdfConst.FONT_FAMILY, UsageCopyConst.COPY_MARK_FONT_SIZE);
                    var size = graphics.PageSize;
                    var lineHeight = UsageCopyConst.COPY_MARK_FONT_SIZE * ArchiveSearchConst.READING_COPY_LINE_HEIGHT_RATIO;
                    var box = new XRect(0, UsageCopyConst.COPY_MARK_TOP, size.Width - UsageCopyConst.COPY_MARK_MARGIN, lineHeight);
                    graphics.DrawString(UsageCopyConst.COPY_MARK_TEXT, font, XBrushes.Black, box, XStringFormats.CenterRight);
                    return Save(document);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(AddCopyMark)} size={pdf.Length}");
                    throw new UserFriendlyException(ErrorCodes.UsageErrorCopyFailed);
                }
            }
        }

        public byte[] BuildAuthenticationPdf(string title, IReadOnlyList<(string Label, string Value)> rows)
        {
            lock (PdfSharpSetup.Lock)
            {
                try
                {
                    using var document = new PdfDocument();
                    // Đ42.2 bắt tệp xác thực định dạng PDF/A: PDFsharp nhúng font và ghi XMP pdfaid. SetPdfA bật luôn PDF/UA nên mọi chữ phải vẽ trong một phần tử cấu trúc
                    document.SetPdfA();
                    var structure = UAManager.ForDocument(document).StructureBuilder;
                    document.Info.Title = title;
                    var page = document.AddPage();
                    page.Size = PdfSharp.PageSize.A4;
                    // Đóng XGraphics trước khi lưu thì nội dung trang mới ghi xong
                    using (var graphics = XGraphics.FromPdfPage(page))
                    {
                        structure.BeginElement(PdfGroupingElementTag.Document);
                        var left = FormPdfConst.MARGIN_LEFT_MM * MillimetreToPoint;
                        var right = FormPdfConst.MARGIN_RIGHT_MM * MillimetreToPoint;
                        var width = graphics.PageSize.Width - left - right;
                        var top = FormPdfConst.MARGIN_TOP_MM * MillimetreToPoint;
                        var titleFont = new XFont(FormPdfConst.FONT_FAMILY, FormPdfConst.TITLE_SIZE, XFontStyleEx.Bold);
                        var bodyFont = new XFont(FormPdfConst.FONT_FAMILY, FormPdfConst.BODY_SIZE);
                        var labelFont = new XFont(FormPdfConst.FONT_FAMILY, FormPdfConst.BODY_SIZE, XFontStyleEx.Bold);
                        var titleHeight = FormPdfConst.TITLE_SIZE * ArchiveSearchConst.READING_COPY_LINE_HEIGHT_RATIO;
                        structure.BeginElement(PdfBlockLevelElementTag.Heading1);
                        graphics.DrawString(title, titleFont, XBrushes.Black, new XRect(left, top, width, titleHeight), XStringFormats.Center);
                        structure.End();
                        var y = top + titleHeight * 2;
                        var lineHeight = FormPdfConst.BODY_SIZE * ArchiveSearchConst.READING_COPY_LINE_HEIGHT_RATIO;
                        var formatter = new XTextFormatter(graphics);
                        foreach (var (label, value) in rows)
                        {
                            structure.BeginElement(PdfBlockLevelElementTag.Paragraph);
                            graphics.DrawString(label + ":", labelFont, XBrushes.Black, new XRect(left, y, width, lineHeight), XStringFormats.TopLeft);
                            y += lineHeight;
                            // Ước số dòng theo bề rộng chữ để dòng sau không đè lên giá trị dài (trích yếu)
                            var lines = Math.Max(1, (int)Math.Ceiling(graphics.MeasureString(value, bodyFont).Width / width) + 1);
                            var box = new XRect(left + FormPdfConst.FIRST_INDENT_MM * MillimetreToPoint, y, width - FormPdfConst.FIRST_INDENT_MM * MillimetreToPoint, lines * lineHeight);
                            formatter.DrawString(value, bodyFont, XBrushes.Black, box, XStringFormats.TopLeft);
                            y += box.Height + FormPdfConst.PARAGRAPH_SPACING;
                            structure.End();
                        }
                        structure.End();
                    }
                    return Save(document);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(BuildAuthenticationPdf)} rows={rows.Count}");
                    throw new UserFriendlyException(ErrorCodes.UsageErrorCopyFailed);
                }
            }
        }

        private static byte[] Save(PdfDocument document)
        {
            using var output = new MemoryStream();
            document.Save(output, false);
            return output.ToArray();
        }
    }
}
