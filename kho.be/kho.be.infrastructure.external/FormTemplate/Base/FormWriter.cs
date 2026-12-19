using kho.be.shared.Constants.Category;

namespace kho.be.infrastructure.external.FormTemplate.Base
{
    // Khung dựng chung của bố cục biểu mẫu: cùng một bố cục ra PDF (FormPdfWriter) hoặc DOCX (FormDocxWriter)
    public abstract class FormWriter : IDisposable
    {
        public abstract void Space(double points);

        public abstract void Paragraph(string text, double size, bool bold = false, bool italic = false, FormAlign align = FormAlign.Justify,
            double firstIndentMm = 0, double spaceAfter = FormPdfConst.PARAGRAPH_SPACING);

        public abstract void Rule(string text, double size, bool bold, double ratio);

        public abstract void Columns(params (double WidthRatio, IReadOnlyList<FormLine> Lines)[] columns);

        public abstract void Table(IReadOnlyList<string> columns, IReadOnlyList<double> weights, IReadOnlyList<string[]>? rows, string placeholder, double size);

        public abstract byte[] Save();

        public abstract void Dispose();
    }
}
