using kho.be.applications.Base.Interfaces.External.Search;
using Microsoft.Extensions.Logging;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace kho.be.infrastructure.external.Search.Implements
{
    public class PdfTextExternal : IPdfTextExternal
    {
        private readonly ILogger<PdfTextExternal> _logger;

        public PdfTextExternal(ILogger<PdfTextExternal> logger)
        {
            _logger = logger;
        }

        public List<string> ReadPages(byte[] pdf)
        {
            try
            {
                using var document = PdfDocument.Open(pdf);
                var pages = new List<string>();
                foreach (var page in document.GetPages())
                {
                    // Lớp chữ hỏng có thể chứa ký tự không hợp lệ, OpenSearch từ chối cả lô; đổi qua UTF-8 để thay các ký tự đó
                    var text = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(ContentOrderTextExtractor.GetText(page)));
                    pages.Add(text.Replace("\0", String.Empty).Normalize().Trim());
                }
                return pages;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(ReadPages)} size={pdf.Length}");
                return [];
            }
        }
    }
}
