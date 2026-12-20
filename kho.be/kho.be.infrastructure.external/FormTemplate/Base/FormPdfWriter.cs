using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using kho.be.shared.Constants.Category;

namespace kho.be.infrastructure.external.FormTemplate.Base
{
    public enum FormAlign
    {
        Left,
        Center,
        Justify,
    }

    // Một dòng trong khối cột (quốc hiệu, khối trái, khối ký); chữ dài tự xuống dòng trong bề ngang cột
    public record FormLine(string Text, double Size, bool Bold = false, bool Italic = false, FormAlign Align = FormAlign.Center,
        bool Underline = false, double SpaceBefore = 0);

    // Khung dựng PDF A4 dùng chung cho mọi biểu mẫu: tự xuống dòng, tự sang trang, bảng có kẻ, khối cột song song
    public sealed class FormPdfWriter : FormWriter
    {
        private const double PointsPerMm = FormPdfConst.POINTS_PER_INCH / FormPdfConst.MM_PER_INCH;

        private readonly PdfDocument _document = new();
        private readonly Dictionary<(double, bool, bool), XFont> _fonts = new();
        private readonly XPen _pen = new(XColors.Black, FormPdfConst.LINE_WIDTH);
        private PdfPage _page = null!;
        private XGraphics _gfx = null!;
        private double _y;

        public FormPdfWriter()
        {
            NewPage();
        }

        private static double Mm(double mm) => mm * PointsPerMm;

        private double Left => Mm(FormPdfConst.MARGIN_LEFT_MM);
        private double Right => _page.Width.Point - Mm(FormPdfConst.MARGIN_RIGHT_MM);
        private double Bottom => _page.Height.Point - Mm(FormPdfConst.MARGIN_BOTTOM_MM);
        public double Width => Right - Left;

        private XFont Font(double size, bool bold = false, bool italic = false)
        {
            if (!_fonts.TryGetValue((size, bold, italic), out var font))
            {
                var style = bold && italic ? XFontStyleEx.BoldItalic : bold ? XFontStyleEx.Bold : italic ? XFontStyleEx.Italic : XFontStyleEx.Regular;
                font = new XFont(FormPdfConst.FONT_FAMILY, size, style);
                _fonts[(size, bold, italic)] = font;
            }
            return font;
        }

        private static double LineHeight(XFont font) => font.GetHeight() * FormPdfConst.LINE_SPACING;

        private void NewPage()
        {
            _gfx?.Dispose();
            _page = _document.AddPage();
            _page.Size = PageSize.A4;
            _gfx = XGraphics.FromPdfPage(_page);
            _y = Mm(FormPdfConst.MARGIN_TOP_MM);
        }

        private void EnsureSpace(double height)
        {
            if (_y + height > Bottom)
            {
                NewPage();
            }
        }

        public override void Space(double points)
        {
            _y += points;
        }

        private List<string> Wrap(string? text, XFont font, double width, double firstIndent = 0)
        {
            return WrapLines(text, font, width, firstIndent).Select(l => l.Text).ToList();
        }

        // Tách chữ thành các dòng vừa bề ngang; dòng đầu chừa thụt đầu dòng; từ dài hơn bề ngang thì cắt theo ký tự.
        // End đánh dấu dòng cuối của mỗi đoạn xuống dòng cứng để không căn đều dòng đó
        private List<(string Text, bool End)> WrapLines(string? text, XFont font, double width, double firstIndent = 0)
        {
            var lines = new List<(string Text, bool End)>();
            foreach (var rawLine in (text ?? string.Empty).Replace("\r", string.Empty).Split('\n'))
            {
                var current = string.Empty;
                foreach (var word in rawLine.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var available = lines.Count == 0 ? width - firstIndent : width;
                    var candidate = current.Length == 0 ? word : $"{current} {word}";
                    if (_gfx.MeasureString(candidate, font).Width <= available)
                    {
                        current = candidate;
                        continue;
                    }
                    if (current.Length > 0)
                    {
                        lines.Add((current, false));
                        current = string.Empty;
                        available = width;
                    }
                    var rest = word;
                    while (_gfx.MeasureString(rest, font).Width > available && rest.Length > 1)
                    {
                        var take = rest.Length - 1;
                        while (take > 1 && _gfx.MeasureString(rest[..take], font).Width > available)
                        {
                            take--;
                        }
                        lines.Add((rest[..take], false));
                        rest = rest[take..];
                        available = width;
                    }
                    current = rest;
                }
                lines.Add((current, true));
            }
            return lines;
        }

        private void DrawLine(string text, XFont font, double x, double width, FormAlign align, bool justifyThis)
        {
            if (align == FormAlign.Center)
            {
                _gfx.DrawString(text, font, XBrushes.Black, x + (width - _gfx.MeasureString(text, font).Width) / 2, _y, XStringFormats.TopLeft);
                return;
            }
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (align != FormAlign.Justify || !justifyThis || words.Length < 2)
            {
                _gfx.DrawString(text, font, XBrushes.Black, x, _y, XStringFormats.TopLeft);
                return;
            }
            var wordWidths = words.Select(w => _gfx.MeasureString(w, font).Width).ToList();
            var gap = (width - wordWidths.Sum()) / (words.Length - 1);
            var cursor = x;
            for (var i = 0; i < words.Length; i++)
            {
                _gfx.DrawString(words[i], font, XBrushes.Black, cursor, _y, XStringFormats.TopLeft);
                cursor += wordWidths[i] + gap;
            }
        }

        // Đoạn văn: căn đều hai lề (dòng cuối căn trái), thụt đầu dòng, cách đoạn sau
        public override void Paragraph(string text, double size, bool bold = false, bool italic = false, FormAlign align = FormAlign.Justify,
            double firstIndentMm = 0, double spaceAfter = FormPdfConst.PARAGRAPH_SPACING)
        {
            var font = Font(size, bold, italic);
            var lineHeight = LineHeight(font);
            var indent = Mm(firstIndentMm);
            var lines = WrapLines(text, font, Width, indent);
            for (var i = 0; i < lines.Count; i++)
            {
                EnsureSpace(lineHeight);
                var x = i == 0 ? Left + indent : Left;
                var width = i == 0 ? Width - indent : Width;
                DrawLine(lines[i].Text, font, x, width, align, !lines[i].End);
                _y += lineHeight;
            }
            _y += spaceAfter;
        }

        // Mục đánh số căn trái, thụt đầu dòng; dòng xuống tiếp thẳng với chữ sau số thứ tự
        public override void Item(string text, double size, double indentMm)
        {
            var font = Font(size);
            var lineHeight = LineHeight(font);
            var indent = Mm(indentMm);
            var hanging = indent + _gfx.MeasureString(ItemPrefix(text), font).Width;
            // Dòng đầu rộng Width - indent, các dòng sau rộng Width - hanging
            var lines = WrapLines(text, font, Width - hanging, indent - hanging);
            for (var i = 0; i < lines.Count; i++)
            {
                EnsureSpace(lineHeight);
                DrawLine(lines[i].Text, font, Left + (i == 0 ? indent : hanging), Width, FormAlign.Left, false);
                _y += lineHeight;
            }
            _y += FormPdfConst.PARAGRAPH_SPACING;
        }

        // Đường kẻ giữa trang dưới một đoạn vừa in, dài theo tỉ lệ dòng chữ dài nhất của đoạn đó (trích yếu, NĐ 30/2020)
        public override void Rule(string text, double size, bool bold, double ratio)
        {
            var font = Font(size, bold);
            var length = Wrap(text, font, Width).Max(line => _gfx.MeasureString(line, font).Width) * ratio;
            var start = Left + (Width - length) / 2;
            _gfx.DrawLine(_pen, start, _y + FormPdfConst.UNDERLINE_OFFSET, start + length, _y + FormPdfConst.UNDERLINE_OFFSET);
            _y += FormPdfConst.UNDERLINE_GAP;
        }

        // Các khối đặt cạnh nhau cùng mép trên (quốc hiệu và khối trái, các khối ký); không tách sang trang giữa chừng
        public override void Columns(params (double WidthRatio, IReadOnlyList<FormLine> Lines)[] columns)
        {
            var heights = columns.Select(c => MeasureColumn(c.Lines, Width * c.WidthRatio)).ToList();
            EnsureSpace(heights.Max());
            var top = _y;
            var x = Left;
            foreach (var column in columns)
            {
                var width = Width * column.WidthRatio;
                _y = top;
                foreach (var line in column.Lines)
                {
                    DrawColumnLine(line, x, width);
                }
                x += width;
            }
            _y = top + heights.Max();
        }

        private double MeasureColumn(IReadOnlyList<FormLine> lines, double width)
        {
            return lines.Sum(line =>
            {
                var font = Font(line.Size, line.Bold, line.Italic);
                return line.SpaceBefore + (line.Text.Length == 0 ? 0 : Wrap(line.Text, font, width).Count * LineHeight(font))
                    + (line.Underline ? FormPdfConst.UNDERLINE_GAP : 0);
            });
        }

        private void DrawColumnLine(FormLine line, double x, double width)
        {
            _y += line.SpaceBefore;
            if (line.Text.Length == 0)
            {
                return;
            }
            var font = Font(line.Size, line.Bold, line.Italic);
            var wrapped = Wrap(line.Text, font, width);
            var widest = 0d;
            foreach (var text in wrapped)
            {
                DrawLine(text, font, x, width, line.Align, false);
                widest = Math.Max(widest, _gfx.MeasureString(text, font).Width);
                _y += LineHeight(font);
            }
            if (line.Underline)
            {
                // Đường kẻ dưới tiêu ngữ dài bằng dòng chữ, dưới tên cơ quan bằng một phần ba (NĐ 30/2020)
                var length = line.Bold && line.Size >= FormPdfConst.MOTTO_SIZE ? widest : widest / 3;
                var start = x + (width - length) / 2;
                _gfx.DrawLine(_pen, start, _y + FormPdfConst.UNDERLINE_OFFSET, start + length, _y + FormPdfConst.UNDERLINE_OFFSET);
                _y += FormPdfConst.UNDERLINE_GAP;
            }
        }

        // Bảng có kẻ: cột "Nhóm: Cột con" liền nhau gộp thành tiêu đề 2 tầng; chưa có dòng thì một dòng gộp in placeholder.
        // Sang trang thì lặp lại tiêu đề
        public override void Table(IReadOnlyList<string> columns, IReadOnlyList<double> weights, IReadOnlyList<string[]>? rows, string placeholder, double size)
        {
            var total = weights.Sum();
            var widths = weights.Select(w => Width * w / total).ToList();
            var font = Font(size);
            var headerFont = Font(size, bold: true);
            var lineHeight = LineHeight(font);
            var padding = FormPdfConst.CELL_PADDING;

            var groups = columns.Select(c => c.Contains(": ") ? c[..c.IndexOf(": ")] : null).ToList();
            var leaves = columns.Select(c => c.Contains(": ") ? c[(c.IndexOf(": ") + 2)..] : c).ToList();
            var hasGroups = groups.Any(g => g != null);
            var leafHeight = Enumerable.Range(0, columns.Count)
                .Max(i => Wrap(leaves[i], headerFont, widths[i] - padding * 2).Count) * LineHeight(headerFont) + padding * 2;
            var groupHeight = hasGroups ? LineHeight(headerFont) + padding * 2 : 0;

            // Giữ chỗ cho tiêu đề kèm dòng đầu (nếu dòng đó vừa một trang) để tiêu đề không nằm trơ cuối trang
            void DrawHeader(int reserveLines = 1)
            {
                EnsureSpace(groupHeight + leafHeight + reserveLines * lineHeight + padding * 2);
                var x = Left;
                for (var i = 0; i < columns.Count; i++)
                {
                    if (groups[i] == null)
                    {
                        DrawCell(leaves[i], headerFont, x, _y, widths[i], groupHeight + leafHeight, FormAlign.Center, true);
                    }
                    else
                    {
                        if (i == 0 || groups[i - 1] != groups[i])
                        {
                            var span = Enumerable.Range(i, columns.Count - i).TakeWhile(j => groups[j] == groups[i]).Sum(j => widths[j]);
                            DrawCell(groups[i]!, headerFont, x, _y, span, groupHeight, FormAlign.Center, true);
                        }
                        DrawCell(leaves[i], headerFont, x, _y + groupHeight, widths[i], leafHeight, FormAlign.Center, true);
                    }
                    x += widths[i];
                }
                _y += groupHeight + leafHeight;
            }

            // Số dòng chữ tối đa của một dòng bảng trên trang mới (sau tiêu đề), để biết dòng nào buộc phải tách
            var pageLines = (int)Math.Floor((Bottom - Mm(FormPdfConst.MARGIN_TOP_MM) - groupHeight - leafHeight - padding * 2) / lineHeight);
            var firstLines = rows is { Count: > 0 }
                ? Enumerable.Range(0, columns.Count).Max(i => Wrap(i < rows[0].Length ? rows[0][i] : null, font, widths[i] - padding * 2).Count)
                : 1;
            DrawHeader(firstLines <= pageLines ? firstLines : 1);
            // Chưa có dữ liệu in "{{TenBang}}", có dữ liệu mà danh sách rỗng in "Không có"; cả hai là một dòng gộp
            if (rows == null || rows.Count == 0)
            {
                var height = lineHeight + padding * 2;
                EnsureSpace(height);
                DrawCell(rows == null ? placeholder : FormPdfConst.EMPTY_TABLE_TEXT, font, Left, _y, Width, height, FormAlign.Center, false);
                _y += height;
                return;
            }
            foreach (var row in rows)
            {
                // Ô thiếu in trống, ô thừa so với số cột bỏ qua
                var cells = Enumerable.Range(0, columns.Count)
                    .Select(i => Wrap(i < row.Length ? row[i] : null, font, widths[i] - padding * 2))
                    .ToList();
                var lineCount = cells.Max(c => c.Count);
                var offset = 0;
                var freshPage = false;
                while (offset < lineCount)
                {
                    // Trang mới mà vẫn không vừa một dòng (tiêu đề quá cao) thì vẫn in một dòng để không lặp mãi
                    var fit = Math.Max((int)Math.Floor((Bottom - _y - padding * 2) / lineHeight), freshPage ? 1 : 0);
                    var remaining = lineCount - offset;
                    // Dòng vừa một trang thì không tách mà sang trang mới; dòng cao hơn cả trang thì vẽ phần vừa rồi in tiếp ở trang sau
                    if (!freshPage && fit < remaining && (fit < 1 || (offset == 0 && remaining <= pageLines)))
                    {
                        NewPage();
                        DrawHeader();
                        freshPage = true;
                        continue;
                    }
                    freshPage = false;
                    var take = Math.Min(fit, remaining);
                    var height = take * lineHeight + padding * 2;
                    var x = Left;
                    for (var i = 0; i < columns.Count; i++)
                    {
                        // Cột hẹp (số thứ tự, đánh dấu x) căn giữa; ô ít dòng hơn ô cao nhất thì căn giữa theo chiều dọc
                        var align = weights[i] <= FormPdfConst.NARROW_COLUMN_WEIGHT ? FormAlign.Center : FormAlign.Left;
                        DrawCellLines(cells[i].Skip(offset).Take(take).ToList(), font, x, _y, widths[i], height, align, true);
                        x += widths[i];
                    }
                    _y += height;
                    offset += take;
                }
            }
        }

        private void DrawCell(string text, XFont font, double x, double y, double width, double height, FormAlign align, bool middle)
        {
            DrawCellLines(Wrap(text, font, width - FormPdfConst.CELL_PADDING * 2), font, x, y, width, height, align, middle);
        }

        private void DrawCellLines(IReadOnlyList<string> lines, XFont font, double x, double y, double width, double height, FormAlign align, bool middle)
        {
            _gfx.DrawRectangle(_pen, x, y, width, height);
            var padding = FormPdfConst.CELL_PADDING;
            var lineHeight = LineHeight(font);
            var savedY = _y;
            _y = middle ? y + (height - lines.Count * lineHeight) / 2 : y + padding;
            foreach (var line in lines)
            {
                DrawLine(line, font, x + padding, width - padding * 2, align, false);
                _y += lineHeight;
            }
            _y = savedY;
        }

        // Số trang từ trang 2, giữa lề trên (NĐ 30/2020)
        private void NumberPages()
        {
            _gfx.Dispose();
            _gfx = null!;
            for (var i = 1; i < _document.PageCount; i++)
            {
                using var gfx = XGraphics.FromPdfPage(_document.Pages[i], XGraphicsPdfPageOptions.Append);
                var font = Font(FormPdfConst.BODY_SIZE);
                var text = (i + 1).ToString();
                gfx.DrawString(text, font, XBrushes.Black, (_document.Pages[i].Width.Point - gfx.MeasureString(text, font).Width) / 2,
                    Mm(FormPdfConst.PAGE_NUMBER_TOP_MM), XStringFormats.TopLeft);
            }
        }

        public override byte[] Save()
        {
            NumberPages();
            using var stream = new MemoryStream();
            _document.Save(stream);
            return stream.ToArray();
        }

        public override void Dispose()
        {
            _gfx?.Dispose();
            _document.Dispose();
        }
    }
}
