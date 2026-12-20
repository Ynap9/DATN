using System.Text.RegularExpressions;
using kho.be.shared.Constants.Category;

namespace kho.be.infrastructure.external.FormTemplate.Base
{
    // Khung dựng chung của bố cục biểu mẫu: cùng một bố cục ra PDF (FormPdfWriter) hoặc DOCX (FormDocxWriter)
    public abstract class FormWriter : IDisposable
    {
        public abstract void Space(double points);

        public abstract void Paragraph(string text, double size, bool bold = false, bool italic = false, FormAlign align = FormAlign.Justify,
            double firstIndentMm = 0, double spaceAfter = FormPdfConst.PARAGRAPH_SPACING);

        // Mục đánh số căn trái, thụt đầu dòng; dòng xuống tiếp thẳng với chữ sau số thứ tự
        public abstract void Item(string text, double size, double indentMm);

        // Số thứ tự đầu mục kèm khoảng trắng sau nó ("1. ", "2.1. ", "a) ", "- "); không có thì rỗng
        protected static string ItemPrefix(string text) => Regex.Match(text, @"^(\d+(\.\d+)*\.|[a-zđ]\)|[IVX]+\.|-)\s+").Value;

        public abstract void Rule(string text, double size, bool bold, double ratio);

        public abstract void Columns(params (double WidthRatio, IReadOnlyList<FormLine> Lines)[] columns);

        public abstract void Table(IReadOnlyList<string> columns, IReadOnlyList<double> weights, IReadOnlyList<string[]>? rows, string placeholder, double size);

        public abstract byte[] Save();

        public abstract void Dispose();
    }
}
