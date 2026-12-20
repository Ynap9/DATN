using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using kho.be.shared.Constants.Category;
using PdfSharp.Drawing;

namespace kho.be.infrastructure.external.FormTemplate.Base
{
    // Khung dựng DOCX A4 cùng thể thức với FormPdfWriter để người dùng sửa tiếp trong Word: khối cột là bảng không kẻ, bảng số liệu
    // có kẻ và lặp tiêu đề khi sang trang, số trang từ trang 2. Đo bề ngang chữ bằng PDFsharp để đường kẻ dài như bản PDF
    public sealed class FormDocxWriter : FormWriter
    {
        private const double PointsPerMm = FormPdfConst.POINTS_PER_INCH / FormPdfConst.MM_PER_INCH;

        private readonly Body _body = new();
        private readonly XGraphics _measure = XGraphics.CreateMeasureContext(new XSize(FormPdfConst.A4_WIDTH_MM * PointsPerMm, FormPdfConst.A4_HEIGHT_MM * PointsPerMm),
            XGraphicsUnit.Point, XPageDirection.Downwards);
        private readonly Dictionary<(double, bool), XFont> _fonts = new();
        // Khoảng cách dọc chờ cộng vào khối kế tiếp (Space của bố cục)
        private double _pendingSpace;

        private static double Mm(double mm) => mm * PointsPerMm;

        private static int Twips(double points) => (int)Math.Round(points * FormPdfConst.TWIPS_PER_POINT);

        private static double Width => Mm(FormPdfConst.A4_WIDTH_MM - FormPdfConst.MARGIN_LEFT_MM - FormPdfConst.MARGIN_RIGHT_MM);

        private double TextWidth(string text, double size, bool bold)
        {
            if (!_fonts.TryGetValue((size, bold), out var font))
            {
                font = new XFont(FormPdfConst.FONT_FAMILY, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);
                _fonts[(size, bold)] = font;
            }
            return _measure.MeasureString(text, font).Width;
        }

        public override void Space(double points)
        {
            _pendingSpace += points;
        }

        public override void Paragraph(string text, double size, bool bold = false, bool italic = false, FormAlign align = FormAlign.Justify,
            double firstIndentMm = 0, double spaceAfter = FormPdfConst.PARAGRAPH_SPACING)
        {
            var paragraph = NewParagraph(align, TakeSpace(), spaceAfter, Twips(Mm(firstIndentMm)));
            AppendText(paragraph, text, size, bold, italic);
            _body.Append(paragraph);
        }

        // Mục đánh số căn trái, thụt đầu dòng; dòng xuống tiếp thẳng với chữ sau số thứ tự (thụt treo của Word)
        public override void Item(string text, double size, double indentMm)
        {
            var paragraph = NewParagraph(FormAlign.Left, TakeSpace(), FormPdfConst.PARAGRAPH_SPACING, 0);
            var prefix = TextWidth(ItemPrefix(text), size, false);
            paragraph.ParagraphProperties!.InsertBefore(new Indentation { Left = Twips(Mm(indentMm) + prefix).ToString(), Hanging = Twips(prefix).ToString() },
                paragraph.ParagraphProperties.GetFirstChild<Justification>());
            AppendText(paragraph, text, size, false, false);
            _body.Append(paragraph);
        }

        // Đường kẻ giữa trang dưới đoạn vừa in, dài theo tỉ lệ bề ngang dòng chữ (trích yếu, NĐ 30/2020)
        public override void Rule(string text, double size, bool bold, double ratio)
        {
            var length = Math.Min(TextWidth(text, size, bold), Width) * ratio;
            _body.Append(RuleParagraph(length, Width));
            _pendingSpace += FormPdfConst.UNDERLINE_GAP;
        }

        // Các khối đặt cạnh nhau: một bảng một dòng không kẻ, mỗi khối một ô
        public override void Columns(params (double WidthRatio, IReadOnlyList<FormLine> Lines)[] columns)
        {
            FlushSpaceBeforeTable();
            var widths = columns.Select(c => Width * c.WidthRatio).ToList();
            var table = NewTable(widths, bordered: false);
            var row = new TableRow();
            for (var i = 0; i < columns.Length; i++)
            {
                var cell = NewCell(widths[i]);
                var before = 0d;
                foreach (var line in columns[i].Lines)
                {
                    before += line.SpaceBefore;
                    if (line.Text.Length == 0)
                    {
                        continue;
                    }
                    var paragraph = NewParagraph(line.Align, before, 0, 0);
                    AppendText(paragraph, line.Text, line.Size, line.Bold, line.Italic);
                    cell.Append(paragraph);
                    before = 0;
                    if (line.Underline)
                    {
                        // Đường kẻ dưới tiêu ngữ dài bằng dòng chữ, dưới tên cơ quan bằng một phần ba (NĐ 30/2020)
                        var widest = Math.Min(TextWidth(line.Text, line.Size, line.Bold), widths[i]);
                        var length = line.Bold && line.Size >= FormPdfConst.MOTTO_SIZE ? widest : widest / 3;
                        cell.Append(RuleParagraph(length, widths[i]));
                        before = FormPdfConst.UNDERLINE_GAP;
                    }
                }
                if (!cell.Elements<Paragraph>().Any())
                {
                    cell.Append(NewParagraph(FormAlign.Left, before, 0, 0));
                }
                row.Append(cell);
            }
            table.Append(row);
            _body.Append(table);
        }

        // Bảng có kẻ: cột "Nhóm: Cột con" liền nhau gộp thành tiêu đề 2 tầng; chưa có dòng thì một dòng gộp in placeholder
        public override void Table(IReadOnlyList<string> columns, IReadOnlyList<double> weights, IReadOnlyList<string[]>? rows, string placeholder, double size)
        {
            FlushSpaceBeforeTable();
            var total = weights.Sum();
            var widths = weights.Select(w => Width * w / total).ToList();
            var groups = columns.Select(c => c.Contains(": ") ? c[..c.IndexOf(": ")] : null).ToList();
            var leaves = columns.Select(c => c.Contains(": ") ? c[(c.IndexOf(": ") + 2)..] : c).ToList();
            var hasGroups = groups.Any(g => g != null);
            var table = NewTable(widths, bordered: true);

            var groupRow = NewHeaderRow();
            var leafRow = NewHeaderRow();
            for (var i = 0; i < columns.Count; i++)
            {
                if (!hasGroups)
                {
                    leafRow.Append(TextCell(widths[i], leaves[i], size, true, FormAlign.Center));
                    continue;
                }
                if (groups[i] == null)
                {
                    groupRow.Append(TextCell(widths[i], leaves[i], size, true, FormAlign.Center, verticalMerge: new VerticalMerge { Val = MergedCellValues.Restart }));
                    leafRow.Append(TextCell(widths[i], String.Empty, size, true, FormAlign.Center, verticalMerge: new VerticalMerge()));
                    continue;
                }
                if (i == 0 || groups[i - 1] != groups[i])
                {
                    var span = Enumerable.Range(i, columns.Count - i).TakeWhile(j => groups[j] == groups[i]).ToList();
                    groupRow.Append(TextCell(span.Sum(j => widths[j]), groups[i]!, size, true, FormAlign.Center, gridSpan: span.Count));
                }
                leafRow.Append(TextCell(widths[i], leaves[i], size, true, FormAlign.Center));
            }
            if (hasGroups)
            {
                table.Append(groupRow);
            }
            table.Append(leafRow);

            // Chưa có dữ liệu in "{{TenBang}}", có dữ liệu mà danh sách rỗng in "Không có"; cả hai là một dòng gộp
            if (rows == null || rows.Count == 0)
            {
                table.Append(new TableRow(TextCell(Width, rows == null ? placeholder : FormPdfConst.EMPTY_TABLE_TEXT, size, false, FormAlign.Center,
                    gridSpan: columns.Count)));
            }
            else
            {
                foreach (var row in rows)
                {
                    var tableRow = new TableRow();
                    for (var i = 0; i < columns.Count; i++)
                    {
                        // Cột hẹp (số thứ tự, đánh dấu x) căn giữa; ô thiếu in trống, ô thừa bỏ qua
                        var align = weights[i] <= FormPdfConst.NARROW_COLUMN_WEIGHT ? FormAlign.Center : FormAlign.Left;
                        tableRow.Append(TextCell(widths[i], i < row.Length ? row[i] : null, size, false, align));
                    }
                    table.Append(tableRow);
                }
            }
            _body.Append(table);
        }

        public override byte[] Save()
        {
            using var stream = new MemoryStream();
            using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
            {
                var main = document.AddMainDocumentPart();
                // Số trang từ trang 2, giữa lề trên (NĐ 30/2020): trang đầu dùng đầu trang trống
                var pageHeader = main.AddNewPart<HeaderPart>();
                var pageNumber = NewParagraph(FormAlign.Center, 0, 0, 0);
                pageNumber.Append(new SimpleField(new Run(NewRunProperties(FormPdfConst.BODY_SIZE, false, false), new Text(String.Empty))) { Instruction = FormPdfConst.DOCX_PAGE_FIELD });
                pageHeader.Header = new Header(pageNumber);
                var firstHeader = main.AddNewPart<HeaderPart>();
                firstHeader.Header = new Header(new Paragraph());
                // Body không được kết thúc bằng bảng
                if (_body.LastChild is Table)
                {
                    _body.Append(SpacerParagraph(0));
                }
                _body.Append(new SectionProperties(
                    new HeaderReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(pageHeader) },
                    new HeaderReference { Type = HeaderFooterValues.First, Id = main.GetIdOfPart(firstHeader) },
                    new PageSize { Width = (UInt32Value)(uint)Twips(Mm(FormPdfConst.A4_WIDTH_MM)), Height = (UInt32Value)(uint)Twips(Mm(FormPdfConst.A4_HEIGHT_MM)) },
                    new PageMargin
                    {
                        Top = Twips(Mm(FormPdfConst.MARGIN_TOP_MM)),
                        Bottom = Twips(Mm(FormPdfConst.MARGIN_BOTTOM_MM)),
                        Left = (UInt32Value)(uint)Twips(Mm(FormPdfConst.MARGIN_LEFT_MM)),
                        Right = (UInt32Value)(uint)Twips(Mm(FormPdfConst.MARGIN_RIGHT_MM)),
                        Header = (UInt32Value)(uint)Twips(Mm(FormPdfConst.PAGE_NUMBER_TOP_MM)),
                        Footer = 0U,
                        Gutter = 0U,
                    },
                    new TitlePage()));
                main.Document = new Document(_body);
            }
            return stream.ToArray();
        }

        public override void Dispose()
        {
            _measure.Dispose();
        }

        private double TakeSpace()
        {
            var space = _pendingSpace;
            _pendingSpace = 0;
            return space;
        }

        // Bảng đứng liền bảng thì Word gộp làm một: luôn chèn một đoạn đệm (cao bằng khoảng cách đang chờ) giữa hai bảng
        private void FlushSpaceBeforeTable()
        {
            var space = TakeSpace();
            if (space > 0 || _body.LastChild is Table)
            {
                _body.Append(SpacerParagraph(space));
            }
        }

        private static Paragraph SpacerParagraph(double height)
        {
            return new Paragraph(new ParagraphProperties(new SpacingBetweenLines
            {
                Before = "0",
                After = "0",
                Line = Math.Max(Twips(height), FormPdfConst.TWIPS_PER_POINT).ToString(),
                LineRule = LineSpacingRuleValues.Exact,
            }));
        }

        // Đoạn rỗng có viền dưới, thụt hai bên để đường kẻ dài đúng length và nằm giữa bề ngang available
        private static Paragraph RuleParagraph(double length, double available)
        {
            var indent = Twips(Math.Max(0, (available - length) / 2)).ToString();
            return new Paragraph(new ParagraphProperties(
                new ParagraphBorders(new BottomBorder { Val = BorderValues.Single, Size = (UInt32Value)(uint)(FormPdfConst.LINE_WIDTH * 8), Space = 0U }),
                new SpacingBetweenLines { Before = "0", After = "0", Line = FormPdfConst.TWIPS_PER_POINT.ToString(), LineRule = LineSpacingRuleValues.Exact },
                new Indentation { Left = indent, Right = indent }));
        }

        private static Paragraph NewParagraph(FormAlign align, double spaceBefore, double spaceAfter, int firstIndent)
        {
            var properties = new ParagraphProperties(
                new SpacingBetweenLines
                {
                    Before = Twips(spaceBefore).ToString(),
                    After = Twips(spaceAfter).ToString(),
                    Line = ((int)Math.Round(FormPdfConst.DOCX_SINGLE_LINE * FormPdfConst.LINE_SPACING)).ToString(),
                    LineRule = LineSpacingRuleValues.Auto,
                });
            if (firstIndent > 0)
            {
                properties.Append(new Indentation { FirstLine = firstIndent.ToString() });
            }
            properties.Append(new Justification
            {
                Val = align switch
                {
                    FormAlign.Center => JustificationValues.Center,
                    FormAlign.Justify => JustificationValues.Both,
                    _ => JustificationValues.Left,
                },
            });
            return new Paragraph(properties);
        }

        // Xuống dòng cứng trong chữ thành ngắt dòng của Word
        private static void AppendText(Paragraph paragraph, string? text, double size, bool bold, bool italic)
        {
            var lines = (text ?? String.Empty).Replace("\r", String.Empty).Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var run = new Run(NewRunProperties(size, bold, italic));
                if (i > 0)
                {
                    run.Append(new Break());
                }
                run.Append(new Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve });
                paragraph.Append(run);
            }
        }

        private static RunProperties NewRunProperties(double size, bool bold, bool italic)
        {
            var properties = new RunProperties(new RunFonts
            {
                Ascii = FormPdfConst.FONT_FAMILY,
                HighAnsi = FormPdfConst.FONT_FAMILY,
                ComplexScript = FormPdfConst.FONT_FAMILY,
                EastAsia = FormPdfConst.FONT_FAMILY,
            });
            if (bold)
            {
                properties.Append(new Bold());
            }
            if (italic)
            {
                properties.Append(new Italic());
            }
            var halfPoints = ((int)Math.Round(size * 2)).ToString();
            properties.Append(new FontSize { Val = halfPoints }, new FontSizeComplexScript { Val = halfPoints });
            return properties;
        }

        private static Table NewTable(IReadOnlyList<double> widths, bool bordered)
        {
            T Border<T>() where T : BorderType, new() => new()
            {
                Val = bordered ? BorderValues.Single : BorderValues.None,
                Size = bordered ? (UInt32Value)(uint)(FormPdfConst.LINE_WIDTH * 8) : 0U,
                Space = 0U,
            };
            var padding = bordered ? Twips(FormPdfConst.CELL_PADDING) : 0;
            var properties = new TableProperties(
                new TableWidth { Width = Twips(widths.Sum()).ToString(), Type = TableWidthUnitValues.Dxa },
                new TableBorders(Border<TopBorder>(), Border<LeftBorder>(), Border<BottomBorder>(), Border<RightBorder>(),
                    Border<InsideHorizontalBorder>(), Border<InsideVerticalBorder>()),
                new TableLayout { Type = TableLayoutValues.Fixed },
                new TableCellMarginDefault(
                    new TopMargin { Width = padding.ToString(), Type = TableWidthUnitValues.Dxa },
                    new TableCellLeftMargin { Width = (short)padding, Type = TableWidthValues.Dxa },
                    new BottomMargin { Width = padding.ToString(), Type = TableWidthUnitValues.Dxa },
                    new TableCellRightMargin { Width = (short)padding, Type = TableWidthValues.Dxa }));
            return new Table(properties, new TableGrid(widths.Select(w => new GridColumn { Width = Twips(w).ToString() })));
        }

        // Dòng tiêu đề lặp lại ở đầu mỗi trang, không tách giữa hai trang
        private static TableRow NewHeaderRow()
        {
            return new TableRow(new TableRowProperties(new CantSplit(), new TableHeader()));
        }

        // Thuộc tính ô theo đúng thứ tự lược đồ Word: bề ngang, gộp cột, gộp dòng, căn dọc
        private static TableCell NewCell(double width, int gridSpan = 1, VerticalMerge? verticalMerge = null, bool middle = false)
        {
            var properties = new TableCellProperties(new TableCellWidth { Width = Twips(width).ToString(), Type = TableWidthUnitValues.Dxa });
            if (gridSpan > 1)
            {
                properties.Append(new GridSpan { Val = gridSpan });
            }
            if (verticalMerge != null)
            {
                properties.Append(verticalMerge);
            }
            if (middle)
            {
                properties.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });
            }
            return new TableCell(properties);
        }

        private static TableCell TextCell(double width, string? text, double size, bool header, FormAlign align, int gridSpan = 1, VerticalMerge? verticalMerge = null)
        {
            var cell = NewCell(width, gridSpan, verticalMerge, middle: true);
            var paragraph = NewParagraph(align, 0, 0, 0);
            AppendText(paragraph, text, size, header, false);
            cell.Append(paragraph);
            return cell;
        }
    }
}
