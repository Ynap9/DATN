using kho.be.shared.Constants.Category;

namespace kho.be.infrastructure.external.FormTemplate.Base
{
    // Dữ liệu một lần dựng: ô chữ và trường số liệu; thiếu thì in "{{TenTruong}}" để màn sửa thấy chỗ tự điền
    public class FormRenderContext
    {
        public FormRenderContext(FormPdfWriter writer, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data, bool preview)
        {
            Writer = writer;
            TextValues = textValues;
            Data = data;
            Preview = preview;
        }

        public FormPdfWriter Writer { get; }
        public IReadOnlyDictionary<string, string> TextValues { get; }
        public IReadOnlyDictionary<string, object?> Data { get; }
        // Xem trước in "{{Khoa}}" cho ô chữ trống để thấy tên ô; văn bản thật để trống (ký, điền tay sau khi in)
        public bool Preview { get; }

        public static string Placeholder(string name) => $"{{{{{name}}}}}";

        public string V(string name)
        {
            // Ngày lập theo NĐ 30: "ngày 08 tháng 02 năm 2026"; trường ngày khác in dd/MM/yyyy
            var text = !Data.TryGetValue(name, out var value) ? string.Empty
                : name == FormTemplateConst.FIELD_NGAY_LAP && value is DateTime or DateOnly
                    ? ((IFormattable)value).ToString(FormPdfConst.ISSUE_DATE_FORMAT, FormPdfConst.CULTURE)
                    : Format(value);
            return string.IsNullOrWhiteSpace(text) ? Placeholder(name) : text;
        }

        public string T(string key) => TextValues.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : Preview ? Placeholder(key) : string.Empty;

        // Bảng nhận mọi danh sách dòng (mảng hay List), ô null in trống; không phải danh sách thì coi như chưa có dữ liệu
        public IReadOnlyList<string[]>? Rows(string name)
        {
            if (!Data.TryGetValue(name, out var value) || value is string || value is not System.Collections.IEnumerable rows)
            {
                return null;
            }
            var result = new List<string[]>();
            foreach (var row in rows)
            {
                if (row is string || row is not System.Collections.IEnumerable cells)
                {
                    return null;
                }
                result.Add(cells.Cast<object?>().Select(Format).ToArray());
            }
            return result;
        }

        // Số theo cách viết Việt Nam (2.360), ngày dd/MM/yyyy; luồng nghiệp vụ muốn cách viết khác thì tự đưa chuỗi
        private static string Format(object? value) => value switch
        {
            null => string.Empty,
            string text => text,
            DateTime date => date.ToString(FormPdfConst.DATE_FORMAT),
            DateOnly date => date.ToString(FormPdfConst.DATE_FORMAT),
            byte or short or int or long or decimal or double or float => ((IFormattable)value).ToString(FormPdfConst.NUMBER_FORMAT, FormPdfConst.CULTURE),
            _ => value.ToString() ?? string.Empty,
        };
    }

    // Bố cục từng mẫu. Mẫu TT05 chép đúng chữ Phụ lục VII (bỏ dòng "Kèm theo Thông tư"), dòng chấm thay bằng trường số liệu;
    // mẫu kho soạn theo thể thức NĐ 30/2020, nội dung đúng các ý TT05 liệt kê
    public static class FormTemplateLayouts
    {
        private static readonly double[] CheckWeights = [0.8, 5, 1.2, 1.2, 2];

        public static readonly IReadOnlyDictionary<string, Action<FormRenderContext>> LAYOUTS = new Dictionary<string, Action<FormRenderContext>>
        {
            [FormTemplateConst.CODE_PL7_01] = Pl701,
            [FormTemplateConst.CODE_PL7_02] = Pl702,
            [FormTemplateConst.CODE_PL7_03] = Pl703,
            [FormTemplateConst.CODE_PL7_04] = Pl704,
            [FormTemplateConst.CODE_BB_NHANGOI] = BbNhanGoi,
            [FormTemplateConst.CODE_BB_THUNOP] = BbThuNop,
            [FormTemplateConst.CODE_BB_GIAONHAN] = BbGiaoNhan,
            [FormTemplateConst.CODE_BB_TRALAI] = BbTraLai,
            [FormTemplateConst.CODE_QD_PHEDUYET] = QdPheDuyet,
            [FormTemplateConst.CODE_BC_XULY] = BcXuLy,
            [FormTemplateConst.CODE_DM_HETGT] = DmHetGiaTri,
        };

        #region Phần dùng chung

        private static void Tt05Header(FormRenderContext c)
        {
            c.Writer.Columns(
                (FormPdfConst.HEADER_LEFT_RATIO,
                [
                    new(c.T(FormTemplateConst.TEXT_GOVERNING_BODY), FormPdfConst.AGENCY_SIZE),
                    new(c.T(FormTemplateConst.TEXT_ARCHIVE_NAME), FormPdfConst.AGENCY_SIZE, Bold: true),
                ]),
                (1 - FormPdfConst.HEADER_LEFT_RATIO,
                [
                    new(FormPdfConst.NATIONAL_NAME, FormPdfConst.NATIONAL_SIZE, Bold: true),
                    new(FormPdfConst.MOTTO, FormPdfConst.MOTTO_SIZE, Bold: true, Underline: true),
                ]));
        }

        // Viết hoa giá trị thật, giữ nguyên "{{Khoa}}" để màn sửa thấy đúng tên ô
        private static string Upper(string text) => text.StartsWith("{{") ? text : text.ToUpper(FormPdfConst.CULTURE);

        private static void KhoHeader(FormRenderContext c)
        {
            c.Writer.Columns(
                (FormPdfConst.HEADER_LEFT_RATIO,
                [
                    new(c.T(FormTemplateConst.TEXT_GOVERNING_BODY), FormPdfConst.AGENCY_SIZE),
                    new(c.T(FormTemplateConst.TEXT_ARCHIVE_NAME), FormPdfConst.AGENCY_SIZE, Bold: true, Underline: true),
                ]),
                (1 - FormPdfConst.HEADER_LEFT_RATIO,
                [
                    new(FormPdfConst.NATIONAL_NAME, FormPdfConst.NATIONAL_SIZE, Bold: true),
                    new(FormPdfConst.MOTTO, FormPdfConst.MOTTO_SIZE, Bold: true, Underline: true),
                ]));
            c.Writer.Columns(
                (FormPdfConst.HEADER_LEFT_RATIO, [new($"Số: {c.V(FormTemplateConst.FIELD_SO_KY_HIEU)}", FormPdfConst.BODY_SIZE)]),
                (1 - FormPdfConst.HEADER_LEFT_RATIO, [new($"{c.V(FormTemplateConst.FIELD_DIA_DANH)}, {c.V(FormTemplateConst.FIELD_NGAY_LAP)}", FormPdfConst.BODY_SIZE, Italic: true)]));
        }

        private static void Title(FormRenderContext c, params string[] lines)
        {
            c.Writer.Space(FormPdfConst.TITLE_SPACING);
            foreach (var line in lines)
            {
                c.Writer.Paragraph(line, FormPdfConst.TITLE_SIZE, bold: true, align: FormAlign.Center, spaceAfter: 0);
            }
            c.Writer.Space(FormPdfConst.TITLE_SPACING);
        }

        // Tên loại và trích yếu của văn bản kho soạn: dưới trích yếu có đường kẻ (NĐ 30/2020); mẫu TT05 giữ đúng Phụ lục VII, không kẻ
        private static void KhoTitle(FormRenderContext c, string kind, string summary)
        {
            c.Writer.Space(FormPdfConst.TITLE_SPACING);
            c.Writer.Paragraph(kind, FormPdfConst.TITLE_SIZE, bold: true, align: FormAlign.Center, spaceAfter: 0);
            c.Writer.Paragraph(summary, FormPdfConst.TITLE_SIZE, bold: true, align: FormAlign.Center, spaceAfter: 0);
            c.Writer.Rule(summary, FormPdfConst.TITLE_SIZE, bold: true, FormPdfConst.SUMMARY_RULE_RATIO);
            c.Writer.Space(FormPdfConst.TITLE_SPACING);
        }

        private static void Tt05Line(FormRenderContext c, string text)
        {
            c.Writer.Paragraph(text, FormPdfConst.BODY_SIZE, align: FormAlign.Left);
        }

        private static void KhoLine(FormRenderContext c, string text)
        {
            c.Writer.Paragraph(text, FormPdfConst.BODY_SIZE, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
        }

        private static void Table(FormRenderContext c, string field, IReadOnlyList<double> weights, double size = FormPdfConst.TABLE_SIZE)
        {
            var columns = FormTemplateConst.DEFINITIONS.SelectMany(d => d.DataFields).First(f => f.Name == field).Columns!;
            c.Writer.Table(columns, weights, c.Rows(field), FormRenderContext.Placeholder(field), size);
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING * 2);
        }

        private static List<FormLine> Tt05Signer(string title) =>
        [
            new(title, FormPdfConst.BODY_SIZE, Bold: true),
            new(FormPdfConst.TT05_SIGN_NOTE, FormPdfConst.BODY_SIZE, Italic: true),
        ];

        private static void Tt05Signers(FormRenderContext c, string left, string right)
        {
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns((FormPdfConst.SIGNER_COLUMN_RATIO, Tt05Signer(left)), (FormPdfConst.SIGNER_COLUMN_RATIO, Tt05Signer(right)));
        }

        // Khối ký của lưu trữ lịch sử: chức danh và họ tên lấy từ ô chữ
        private static List<FormLine> ArchiveSigner(FormRenderContext c, string? heading)
        {
            var lines = new List<FormLine>();
            if (heading != null)
            {
                lines.Add(new(heading, FormPdfConst.BODY_SIZE, Bold: true));
            }
            lines.Add(new(c.T(FormTemplateConst.TEXT_SIGNER_TITLE), FormPdfConst.BODY_SIZE, Bold: true));
            lines.Add(new(c.T(FormTemplateConst.TEXT_SIGNER_NAME), FormPdfConst.BODY_SIZE, Bold: true, SpaceBefore: FormPdfConst.SIGNATURE_SPACE));
            return lines;
        }

        // Biên bản hai bên: bên kia ký tay, họ tên lấy từ trường số liệu
        private static void TwoPartySigners(FormRenderContext c, string otherHeading, string otherNameField, string archiveHeading)
        {
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns(
                (FormPdfConst.SIGNER_COLUMN_RATIO,
                [
                    new(otherHeading, FormPdfConst.BODY_SIZE, Bold: true),
                    new(FormPdfConst.KHO_SIGN_NOTE, FormPdfConst.BODY_SIZE, Italic: true),
                    new(c.V(otherNameField), FormPdfConst.BODY_SIZE, Bold: true, SpaceBefore: FormPdfConst.SIGNATURE_SPACE),
                ]),
                (FormPdfConst.SIGNER_COLUMN_RATIO, ArchiveSigner(c, archiveHeading)));
        }

        private static void SingleSigner(FormRenderContext c, IReadOnlyList<FormLine>? recipients = null)
        {
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns((FormPdfConst.SIGNER_COLUMN_RATIO, recipients ?? []), (FormPdfConst.SIGNER_COLUMN_RATIO, ArchiveSigner(c, null)));
        }

        #endregion

        #region Mẫu TT05 Phụ lục VII

        private static void Pl701(FormRenderContext c)
        {
            Tt05Header(c);
            Title(c, "BIÊN BẢN", "KIỂM TRA TÀI LIỆU LƯU TRỮ SỐ");
            Tt05Line(c, $"1. Thời gian: {c.V("ThoiGian")}");
            Tt05Line(c, $"2. Người kiểm tra: {c.V("NguoiKiemTra")}");
            Tt05Line(c, $"3. Địa chỉ tra tìm thiết bị lưu trữ: {c.V("DiaChiThietBi")}");
            Tt05Line(c, $"4. Nội dung kiểm tra: {c.V("NoiDungKiemTra")}");
            Table(c, "KetQuaKiemTra", CheckWeights);
            Tt05Line(c, "5. Đề xuất phương án khắc phục:");
            Tt05Line(c, c.V("DeXuatKhacPhuc"));
            Tt05Signers(c, "NGƯỜI KIỂM TRA", "ĐẠI DIỆN ĐƠN VỊ");
        }

        private static void Pl702(FormRenderContext c)
        {
            Tt05Header(c);
            Title(c, "NHẬT KÝ SAO LƯU TÀI LIỆU LƯU TRỮ SỐ");
            Table(c, "NhatKySaoLuu", [0.8, 2.4, 2, 2.4, 2, 2]);
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns((FormPdfConst.SIGNER_COLUMN_RATIO, []), (FormPdfConst.SIGNER_COLUMN_RATIO, Tt05Signer("NGƯỜI GHI NHẬT KÝ")));
        }

        private static void Pl703(FormRenderContext c)
        {
            Tt05Header(c);
            Title(c, "BIÊN BẢN", "SAO LƯU TÀI LIỆU LƯU TRỮ SỐ");
            Tt05Line(c, $"1. Thời gian: {c.V("ThoiGian")}");
            Tt05Line(c, $"2. Địa điểm: {c.V("DiaDiem")}");
            Tt05Line(c, $"3. Người sao lưu: {c.V("NguoiSaoLuu")}");
            Tt05Line(c, $"4. Mã phương tiện lưu trữ cũ: {c.V("MaPhuongTienCu")}");
            Tt05Line(c, $"5. Mã phương tiện lưu trữ mới: {c.V("MaPhuongTienMoi")}");
            Tt05Line(c, $"6. Phương thức sao lưu: {c.V("PhuongThucSaoLuu")}");
            Tt05Line(c, "7. Dữ liệu tài liệu lưu trữ sao lưu:");
            Tt05Line(c, $"7.1. Tên cơ sở dữ liệu: {c.V("TenCoSoDuLieu")}");
            Tt05Line(c, $"7.2. Nội dung dữ liệu sao lưu: {c.V("NoiDungSaoLuu")}");
            Tt05Line(c, $"7.3. Dung lượng sao lưu: {c.V("DungLuongSaoLuu")}");
            Tt05Line(c, "8. Lỗi xảy ra trong quá trình sao lưu dữ liệu:");
            Tt05Line(c, c.V("LoiSaoLuu"));
            Tt05Line(c, "9. Giải pháp khắc phục:");
            Tt05Line(c, c.V("GiaiPhapKhacPhuc"));
            Tt05Line(c, "10. Kết quả:");
            Tt05Line(c, c.V("KetQua"));
            Tt05Signers(c, "NGƯỜI SAO LƯU", "ĐẠI DIỆN ĐƠN VỊ");
        }

        private static void Pl704(FormRenderContext c)
        {
            Tt05Header(c);
            Title(c, "BIÊN BẢN", "Xử lý sự cố và phục hồi tài liệu lưu trữ số");
            Tt05Line(c, $"1. Thời gian: {c.V("ThoiGian")}");
            Tt05Line(c, $"2. Người phục hồi: {c.V("NguoiPhucHoi")}");
            Tt05Line(c, $"3. Lý do phục hồi: {c.V("LyDoPhucHoi")}");
            Tt05Line(c, $"4. Địa chỉ tra tìm thiết bị lưu trữ: {c.V("DiaChiThietBi")}");
            Tt05Line(c, $"5. Tên, ngày tháng file phục hồi: {c.V("TenTepPhucHoi")}");
            Tt05Line(c, "6. Nội dung phục hồi:");
            Table(c, "NoiDungPhucHoi", CheckWeights);
            Tt05Line(c, $"7. Lỗi xảy ra trong quá trình phục hồi: {c.V("LoiPhucHoi")}");
            Tt05Line(c, $"8. Kết quả: {c.V("KetQua")}");
            Tt05Signers(c, "NGƯỜI PHỤC HỒI", "ĐẠI DIỆN ĐƠN VỊ");
        }

        #endregion

        #region Mẫu kho soạn

        // TT05 Đ22.2đ: biên bản khi thu nộp trực tiếp bằng thiết bị
        private static void BbNhanGoi(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Thu nộp hồ sơ, tài liệu");
            KhoLine(c, $"1. Mã đăng ký yêu cầu: {c.V("MaDangKy")}");
            KhoLine(c, $"2. Mã cơ quan, tổ chức nộp: {c.V("MaCoQuanNop")}");
            KhoLine(c, $"3. Tên cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            KhoLine(c, $"4. Số lần nộp: {c.V("SoLanNop")}");
            KhoLine(c, $"5. Tổng số hồ sơ, tài liệu nộp theo đăng ký: {c.V("TongSoTheoDangKy")}");
            KhoLine(c, $"6. Tổng số hồ sơ, tài liệu giao nhận: {c.V("TongSoGiaoNhan")}");
            KhoLine(c, $"7. Tổng số dung lượng: {c.V("TongDungLuong")}");
            KhoLine(c, $"8. Tổng số thiết bị: {c.V("TongSoThietBi")}; tình trạng, mô tả chi tiết thiết bị: {c.V("MoTaThietBi")}");
            KhoLine(c, $"9. Thời gian giao nhận: {c.V("ThoiGianGiaoNhan")}");
            KhoLine(c, $"10. Người giao: {c.V("NguoiGiao")}; người nhận: {c.V("NguoiNhan")}");
            KhoLine(c, $"11. Ghi chú khác: {c.V("GhiChu")}");
            TwoPartySigners(c, "ĐẠI DIỆN BÊN GIAO", "NguoiGiao", "ĐẠI DIỆN BÊN NHẬN");
        }

        // TT05 Đ25.2: biên bản lập sau phê duyệt, không có dung lượng / thiết bị
        private static void BbThuNop(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Thu nộp hồ sơ, tài liệu");
            KhoLine(c, $"1. Mã đăng ký yêu cầu: {c.V("MaDangKy")}");
            KhoLine(c, $"2. Mã cơ quan, tổ chức: {c.V("MaCoQuanNop")}");
            KhoLine(c, $"3. Tên cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            KhoLine(c, $"4. Số lần nộp: {c.V("SoLanNop")}");
            KhoLine(c, $"5. Tổng số hồ sơ, tài liệu theo đăng ký: {c.V("TongSoTheoDangKy")}");
            KhoLine(c, $"6. Tổng số hồ sơ, tài liệu thu nộp theo đăng ký: {c.V("TongSoThuNop")}");
            KhoLine(c, $"7. Tổng số hồ sơ, tài liệu được duyệt: {c.V("TongSoDuocDuyet")}");
            KhoLine(c, $"8. Tổng số hồ sơ, tài liệu trả lại: {c.V("TongSoTraLai")}");
            KhoLine(c, $"9. Thời gian thu nộp: {c.V("ThoiGianThuNop")}");
            KhoLine(c, $"10. Người thu nộp: {c.V("NguoiThuNop")}");
            KhoLine(c, $"11. Ghi chú khác: {c.V("GhiChu")}");
            TwoPartySigners(c, "ĐẠI DIỆN CƠ QUAN NỘP", "DaiDienCoQuanNop", "ĐẠI DIỆN LƯU TRỮ LỊCH SỬ");
        }

        // TT05 Đ25.5a chỉ nêu tên biên bản; nội dung kho tự soạn tối thiểu
        private static void BbGiaoNhan(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Giao nhận hồ sơ, tài liệu vào lưu trữ lịch sử");
            KhoLine(c, $"1. Cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            KhoLine(c, $"2. Số lần nộp: {c.V("SoLanNop")}");
            KhoLine(c, $"3. Căn cứ Quyết định phê duyệt hồ sơ, tài liệu nộp số: {c.V("SoQuyetDinh")}");
            KhoLine(c, $"4. Tổng số hồ sơ, tài liệu giao nhận vào lưu trữ lịch sử: {c.V("TongSoGiaoNhan")}");
            KhoLine(c, "5. Mục lục hồ sơ, tài liệu giao nhận:");
            Table(c, "MucLucHoSo", [0.9, 2.6, 5, 1.2, 1.2]);
            KhoLine(c, $"6. Thời gian giao nhận: {c.V("ThoiGianGiaoNhan")}");
            TwoPartySigners(c, "ĐẠI DIỆN BÊN GIAO", "NguoiGiao", "ĐẠI DIỆN BÊN NHẬN");
        }

        // TT05 Đ25.4, 25.5a chỉ nêu tên biên bản; nội dung kho tự soạn tối thiểu. Lưu trữ lịch sử là bên giao trả lại
        private static void BbTraLai(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Hồ sơ, tài liệu trả lại");
            KhoLine(c, $"1. Cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            KhoLine(c, $"2. Số lần nộp: {c.V("SoLanNop")}");
            KhoLine(c, "3. Danh sách hồ sơ, tài liệu trả lại:");
            Table(c, "DanhSachTraLai", [0.9, 2.6, 4.5, 3.5]);
            KhoLine(c, $"4. Hình thức trả lại: {c.V("HinhThucTraLai")}");
            KhoLine(c, $"5. Thời gian: {c.V("ThoiGianTraLai")}");
            KhoLine(c, $"6. Người giao: {c.V("NguoiGiao")}; người nhận: {c.V("NguoiNhan")}");
            TwoPartySigners(c, "ĐẠI DIỆN BÊN NHẬN", "NguoiNhan", "ĐẠI DIỆN BÊN GIAO");
        }

        // TT05 Đ25.1a: phê duyệt kèm Báo cáo kết quả xử lý nghiệp vụ, Mục lục được phê duyệt, Danh sách không đạt
        private static void QdPheDuyet(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "QUYẾT ĐỊNH", "Về việc phê duyệt hồ sơ, tài liệu nộp");
            c.Writer.Paragraph($"{Upper(c.T(FormTemplateConst.TEXT_SIGNER_TITLE))} {Upper(c.T(FormTemplateConst.TEXT_ARCHIVE_NAME))}",
                FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Center, spaceAfter: FormPdfConst.AUTHORITY_SPACING);
            c.Writer.Paragraph("Căn cứ Thông tư số 05/2025/TT-BNV của Bộ trưởng Bộ Nội vụ quy định nghiệp vụ lưu trữ tài liệu lưu trữ số;",
                FormPdfConst.BODY_SIZE, italic: true, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
            c.Writer.Paragraph($"Xét Báo cáo kết quả xử lý nghiệp vụ số {c.V("SoBaoCao")} đối với hồ sơ, tài liệu nộp lần {c.V("SoLanNop")} của {c.V("TenCoQuanNop")}.",
                FormPdfConst.BODY_SIZE, italic: true, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
            c.Writer.Paragraph("QUYẾT ĐỊNH:", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Center);
            KhoLine(c, $"Điều 1. Phê duyệt hồ sơ, tài liệu nộp lần {c.V("SoLanNop")} của {c.V("TenCoQuanNop")}, gồm {c.V("TongSoDuocDuyet")}, kèm theo Quyết định này:");
            KhoLine(c, "1. Báo cáo kết quả xử lý nghiệp vụ;");
            KhoLine(c, "2. Mục lục hồ sơ, tài liệu thu nộp được phê duyệt;");
            KhoLine(c, "3. Danh sách hồ sơ, tài liệu không đạt.");
            KhoLine(c, $"Điều 2. Quyết định này có hiệu lực kể từ ngày ký. {c.V("TenCoQuanNop")} và các đơn vị, cá nhân có liên quan chịu trách nhiệm thi hành Quyết định này.");
            SingleSigner(c,
            [
                new("Nơi nhận:", FormPdfConst.RECIPIENT_TITLE_SIZE, Bold: true, Italic: true, Align: FormAlign.Left),
                new("- Như Điều 2;", FormPdfConst.RECIPIENT_SIZE, Align: FormAlign.Left),
                new("- Lưu: VT, hồ sơ thu nộp.", FormPdfConst.RECIPIENT_SIZE, Align: FormAlign.Left),
            ]);
        }

        // TT05 Đ24.4: báo cáo xử lý nghiệp vụ trình người có thẩm quyền phê duyệt
        private static void BcXuLy(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BÁO CÁO", $"Kết quả xử lý nghiệp vụ hồ sơ, tài liệu nộp lần {c.V("SoLanNop")} của {c.V("TenCoQuanNop")}");
            KhoLine(c, $"1. Tổng số hồ sơ, tài liệu đề xuất thu nộp: {c.V("TongSoDeXuat")}");
            KhoLine(c, $"2. Tổng số hồ sơ, tài liệu có kết quả đạt: {c.V("TongSoDat")}");
            KhoLine(c, $"3. Tổng số hồ sơ, tài liệu không đạt: {c.V("TongSoKhongDat")}; lý do không đạt:");
            Table(c, "DanhSachKhongDat", [0.9, 2.6, 4.5, 3.5]);
            KhoLine(c, $"4. Đề xuất đối với cơ quan thu nộp: {c.V("DeXuatCoQuan")}");
            KhoLine(c, $"5. Đề xuất đối với người phê duyệt: {c.V("DeXuatNguoiPheDuyet")}");
            SingleSigner(c);
        }

        // TT05 Đ48.4b, c: bảng hồ sơ và bảng tài liệu hết giá trị
        private static void DmHetGiaTri(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "DANH MỤC", "Tài liệu lưu trữ số hết giá trị");
            c.Writer.Paragraph("I. HỒ SƠ", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Left);
            Table(c, "DanhSachHoSo", [0.8, 3.4, 3.4, 1.4, 1.1, 1.1, 1.6, 1.2], FormPdfConst.WIDE_TABLE_SIZE);
            c.Writer.Paragraph("II. TÀI LIỆU", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Left);
            Table(c, "DanhSachTaiLieu", [0.8, 3.8, 3.4, 1.4, 1.1, 1.6, 1.2], FormPdfConst.WIDE_TABLE_SIZE);
            SingleSigner(c);
        }

        #endregion
    }
}
