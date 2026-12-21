using kho.be.shared.Constants.Category;

namespace kho.be.infrastructure.external.FormTemplate.Base
{
    // Dữ liệu một lần dựng: ô chữ và trường số liệu; thiếu thì in "{{TenTruong}}" để màn sửa thấy chỗ tự điền
    public class FormRenderContext
    {
        public FormRenderContext(FormWriter writer, IReadOnlyDictionary<string, string> textValues, IReadOnlyDictionary<string, object?> data, bool preview)
        {
            Writer = writer;
            TextValues = textValues;
            Data = data;
            Preview = preview;
        }

        public FormWriter Writer { get; }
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

        // Ô điền tay của biên bản: văn bản thật thiếu dữ liệu in dòng chấm, xem trước vẫn in {{TenTruong}}
        public string Fill(string name)
        {
            var text = V(name);
            return !Preview && text == Placeholder(name) ? FormPdfConst.FILL_DOTS : text;
        }

        public string TextOrDots(string key)
        {
            var text = T(key);
            return string.IsNullOrEmpty(text) ? FormPdfConst.FILL_DOTS : text;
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
        // Câu số bản của TT16/2014 PL III khi cơ quan, tổ chức là bên giao
        private const string GIVER_AGENCY_CLOSING = "Biên bản này được lập thành 03 bản; bên giao (cơ quan, tổ chức) giữ 01 bản; bên nhận (Lưu trữ lịch sử) giữ 02 bản./.";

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
            [FormTemplateConst.CODE_KQ_THAMDINH] = KqThamDinh,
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

        // Dòng mục nội dung của mọi mẫu: cùng thụt đầu dòng, dòng xuống tiếp thẳng với chữ sau số thứ tự
        private static void Item(FormRenderContext c, string text)
        {
            c.Writer.Item(text, FormPdfConst.BODY_SIZE, FormPdfConst.FIRST_INDENT_MM);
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

        private static void Basis(FormRenderContext c, params string[] lines)
        {
            foreach (var line in lines)
            {
                c.Writer.Paragraph(line, FormPdfConst.BODY_SIZE, italic: true, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
            }
        }

        // Thành phần một bên của biên bản (TT16/2014 PL III): đại diện thứ nhất lấy từ dữ liệu, đại diện thứ hai để dòng chấm điền tay
        private static void Party(FormRenderContext c, string heading, string partyName, string personField, string titleField)
        {
            c.Writer.Paragraph($"{heading}: {partyName}", FormPdfConst.BODY_SIZE, bold: true, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
            Item(c, "Đại diện là:");
            Item(c, $"1. Ông (bà): {c.Fill(personField)}; Chức vụ: {c.Fill(titleField)}");
            Item(c, $"2. Ông (bà): {FormPdfConst.FILL_DOTS}; Chức vụ: {FormPdfConst.FILL_DOTS}");
        }

        // Phần mở của biên bản theo TT16/2014 PL III: căn cứ, "Chúng tôi gồm" bên giao / bên nhận, câu thống nhất lập biên bản
        private static void MinutesOpening(FormRenderContext c, string secondBasis, (string Name, string Person, string Title) giver, (string Name, string Person, string Title) receiver)
        {
            Basis(c, FormPdfConst.TT05_BASIS, secondBasis);
            Item(c, "Chúng tôi gồm:");
            Party(c, "BÊN GIAO", giver.Name, giver.Person, giver.Title);
            Party(c, "BÊN NHẬN", receiver.Name, receiver.Person, receiver.Title);
            c.Writer.Paragraph("Thống nhất lập Biên bản với những nội dung cụ thể như sau:", FormPdfConst.BODY_SIZE, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
        }

        private static void MinutesClosing(FormRenderContext c, string text)
        {
            c.Writer.Paragraph(text, FormPdfConst.BODY_SIZE, firstIndentMm: FormPdfConst.FIRST_INDENT_MM);
        }

        // Chữ ký hai bên của biên bản (TT16/2014 PL III): bên giao bên trái, bên nhận bên phải, họ tên lấy từ dữ liệu
        private static void MinutesSigners(FormRenderContext c, string giverField, string receiverField)
        {
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns(
                (FormPdfConst.SIGNER_COLUMN_RATIO, MinutesSigner(c, "ĐẠI DIỆN BÊN GIAO", giverField)),
                (FormPdfConst.SIGNER_COLUMN_RATIO, MinutesSigner(c, "ĐẠI DIỆN BÊN NHẬN", receiverField)));
        }

        private static List<FormLine> MinutesSigner(FormRenderContext c, string heading, string nameField) =>
        [
            new(heading, FormPdfConst.BODY_SIZE, Bold: true),
            new(FormPdfConst.MINUTES_SIGN_NOTE, FormPdfConst.BODY_SIZE, Italic: true),
            new(c.Fill(nameField), FormPdfConst.BODY_SIZE, Bold: true, SpaceBefore: FormPdfConst.SIGNATURE_SPACE),
        ];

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
            Item(c, $"1. Thời gian: {c.V("ThoiGian")}");
            Item(c, $"2. Người kiểm tra: {c.V("NguoiKiemTra")}");
            Item(c, $"3. Địa chỉ tra tìm thiết bị lưu trữ: {c.V("DiaChiThietBi")}");
            Item(c, $"4. Nội dung kiểm tra: {c.V("NoiDungKiemTra")}");
            Table(c, "KetQuaKiemTra", CheckWeights);
            Item(c, "5. Đề xuất phương án khắc phục:");
            Item(c, c.V("DeXuatKhacPhuc"));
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
            Item(c, $"1. Thời gian: {c.V("ThoiGian")}");
            Item(c, $"2. Địa điểm: {c.V("DiaDiem")}");
            Item(c, $"3. Người sao lưu: {c.V("NguoiSaoLuu")}");
            Item(c, $"4. Mã phương tiện lưu trữ cũ: {c.V("MaPhuongTienCu")}");
            Item(c, $"5. Mã phương tiện lưu trữ mới: {c.V("MaPhuongTienMoi")}");
            Item(c, $"6. Phương thức sao lưu: {c.V("PhuongThucSaoLuu")}");
            Item(c, "7. Dữ liệu tài liệu lưu trữ sao lưu:");
            Item(c, $"7.1. Tên cơ sở dữ liệu: {c.V("TenCoSoDuLieu")}");
            Item(c, $"7.2. Nội dung dữ liệu sao lưu: {c.V("NoiDungSaoLuu")}");
            Item(c, $"7.3. Dung lượng sao lưu: {c.V("DungLuongSaoLuu")}");
            Item(c, "8. Lỗi xảy ra trong quá trình sao lưu dữ liệu:");
            Item(c, c.V("LoiSaoLuu"));
            Item(c, "9. Giải pháp khắc phục:");
            Item(c, c.V("GiaiPhapKhacPhuc"));
            Item(c, "10. Kết quả:");
            Item(c, c.V("KetQua"));
            Tt05Signers(c, "NGƯỜI SAO LƯU", "ĐẠI DIỆN ĐƠN VỊ");
        }

        private static void Pl704(FormRenderContext c)
        {
            Tt05Header(c);
            Title(c, "BIÊN BẢN", "Xử lý sự cố và phục hồi tài liệu lưu trữ số");
            Item(c, $"1. Thời gian: {c.V("ThoiGian")}");
            Item(c, $"2. Người phục hồi: {c.V("NguoiPhucHoi")}");
            Item(c, $"3. Lý do phục hồi: {c.V("LyDoPhucHoi")}");
            Item(c, $"4. Địa chỉ tra tìm thiết bị lưu trữ: {c.V("DiaChiThietBi")}");
            Item(c, $"5. Tên, ngày tháng file phục hồi: {c.V("TenTepPhucHoi")}");
            Item(c, "6. Nội dung phục hồi:");
            Table(c, "NoiDungPhucHoi", CheckWeights);
            Item(c, $"7. Lỗi xảy ra trong quá trình phục hồi: {c.V("LoiPhucHoi")}");
            Item(c, $"8. Kết quả: {c.V("KetQua")}");
            Tt05Signers(c, "NGƯỜI PHỤC HỒI", "ĐẠI DIỆN ĐƠN VỊ");
        }

        #endregion

        #region Mẫu kho soạn

        // TT05 Đ22.2đ: biên bản khi thu nộp trực tiếp bằng thiết bị
        private static void BbNhanGoi(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Thu nộp hồ sơ, tài liệu");
            MinutesOpening(c, $"Căn cứ {c.Fill(FormTemplateConst.FIELD_CAN_CU)};",
                (c.V("TenCoQuanNop"), "NguoiGiao", "ChucVuNguoiGiao"), (c.T(FormTemplateConst.TEXT_ARCHIVE_NAME), "NguoiNhan", "ChucVuNguoiNhan"));
            Item(c, $"1. Mã đăng ký yêu cầu: {c.V("MaDangKy")}");
            Item(c, $"2. Mã cơ quan, tổ chức nộp: {c.V("MaCoQuanNop")}");
            Item(c, $"3. Tên cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            Item(c, $"4. Số lần nộp: {c.V("SoLanNop")}");
            Item(c, $"5. Tổng số hồ sơ, tài liệu nộp theo đăng ký: {c.V("TongSoTheoDangKy")}");
            Item(c, $"6. Tổng số hồ sơ, tài liệu giao nhận: {c.V("TongSoGiaoNhan")}");
            Item(c, $"7. Tổng số dung lượng: {c.V("TongDungLuong")}");
            Item(c, $"8. Tổng số thiết bị: {c.V("TongSoThietBi")}; tình trạng, mô tả chi tiết thiết bị: {c.V("MoTaThietBi")}");
            Item(c, $"9. Thời gian giao nhận: {c.V("ThoiGianGiaoNhan")}");
            Item(c, $"10. Người giao: {c.V("NguoiGiao")}; người nhận: {c.V("NguoiNhan")}");
            Item(c, $"11. Ghi chú khác: {c.V("GhiChu")}");
            MinutesClosing(c, GIVER_AGENCY_CLOSING);
            MinutesSigners(c, "NguoiGiao", "NguoiNhan");
        }

        // TT05 Đ25.2: biên bản lập sau phê duyệt, không có dung lượng / thiết bị
        private static void BbThuNop(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Thu nộp hồ sơ, tài liệu");
            MinutesOpening(c, $"Căn cứ {c.Fill(FormTemplateConst.FIELD_CAN_CU)};",
                (c.V("TenCoQuanNop"), "DaiDienCoQuanNop", "ChucVuDaiDienCoQuanNop"), (c.T(FormTemplateConst.TEXT_ARCHIVE_NAME), "NguoiThuNop", "ChucVuNguoiThuNop"));
            Item(c, $"1. Mã đăng ký yêu cầu: {c.V("MaDangKy")}");
            Item(c, $"2. Mã cơ quan, tổ chức: {c.V("MaCoQuanNop")}");
            Item(c, $"3. Tên cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            Item(c, $"4. Số lần nộp: {c.V("SoLanNop")}");
            Item(c, $"5. Tổng số hồ sơ, tài liệu theo đăng ký: {c.V("TongSoTheoDangKy")}");
            Item(c, $"6. Tổng số hồ sơ, tài liệu thu nộp theo đăng ký: {c.V("TongSoThuNop")}");
            Item(c, $"7. Tổng số hồ sơ, tài liệu được duyệt: {c.V("TongSoDuocDuyet")}");
            Item(c, $"8. Tổng số hồ sơ, tài liệu trả lại: {c.V("TongSoTraLai")}");
            Item(c, $"9. Thời gian thu nộp: {c.V("ThoiGianThuNop")}");
            Item(c, $"10. Người thu nộp: {c.V("NguoiThuNop")}");
            Item(c, $"11. Ghi chú khác: {c.V("GhiChu")}");
            MinutesClosing(c, GIVER_AGENCY_CLOSING);
            MinutesSigners(c, "DaiDienCoQuanNop", "NguoiThuNop");
        }

        // TT05 Đ25.5a chỉ nêu tên biên bản; bố cục và 8 mục theo TT16/2014 PL III. Mục số lượng đổi hộp / mét giá của tài liệu giấy
        // sang số hồ sơ, tài liệu và dung lượng của tài liệu số (TT05 Đ22.2đ); bảng mục lục theo cột TT06/2025 PL I (bỏ hộp số, tờ đổi sang trang)
        private static void BbGiaoNhan(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Giao nhận hồ sơ, tài liệu vào lưu trữ lịch sử");
            MinutesOpening(c, $"Căn cứ Quyết định số {c.Fill("SoQuyetDinh")} phê duyệt hồ sơ, tài liệu nộp;",
                (c.V("TenCoQuanNop"), "NguoiGiao", "ChucVuNguoiGiao"), (c.T(FormTemplateConst.TEXT_ARCHIVE_NAME), "NguoiNhan", "ChucVuNguoiNhan"));
            Item(c, $"1. Tên phông (khối) tài liệu giao nộp: {c.Fill("TenPhong")}");
            Item(c, $"2. Thời gian của tài liệu: {c.Fill("ThoiGianTaiLieu")}");
            Item(c, "3. Số lượng tài liệu:");
            Item(c, $"- Tổng số hồ sơ, tài liệu: {c.Fill("TongSoGiaoNhan")}");
            Item(c, $"- Tổng dung lượng: {c.Fill("TongDungLuong")}");
            Item(c, $"4. Số lượng Mục lục hồ sơ, tài liệu nộp lưu: {c.Fill("SoLuongMucLuc")}");
            Table(c, "MucLucHoSo", [0.8, 2.8, 4.2, 2, 1.1, 1.4]);
            Item(c, $"5. Cơ sở dữ liệu hồ sơ, tài liệu nộp lưu: {c.Fill("CoSoDuLieu")}");
            Item(c, $"6. Các văn bản hướng dẫn chỉnh lý: {c.Fill("VanBanHuongDan")}");
            Item(c, $"7. Danh mục tài liệu có đóng dấu chỉ các mức độ mật (nếu có): {c.Fill("DanhMucMat")}");
            Item(c, $"8. Tình trạng vật lý của tài liệu giao nộp: {c.Fill("TinhTrangTaiLieu")}");
            MinutesClosing(c, GIVER_AGENCY_CLOSING);
            MinutesSigners(c, "NguoiGiao", "NguoiNhan");
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns(
                (FormPdfConst.SIGNER_COLUMN_RATIO,
                [
                    new("XÁC NHẬN CỦA CƠ QUAN, TỔ CHỨC", FormPdfConst.BODY_SIZE, Bold: true),
                    new(FormPdfConst.MINUTES_CONFIRM_NOTE, FormPdfConst.BODY_SIZE, Italic: true),
                ]),
                (FormPdfConst.SIGNER_COLUMN_RATIO,
                [
                    new("XÁC NHẬN CỦA LƯU TRỮ LỊCH SỬ", FormPdfConst.BODY_SIZE, Bold: true),
                    new("(hoặc của cơ quan chủ quản của Lưu trữ lịch sử)", FormPdfConst.BODY_SIZE, Italic: true),
                    new(FormPdfConst.MINUTES_CONFIRM_NOTE, FormPdfConst.BODY_SIZE, Italic: true),
                    new(c.T(FormTemplateConst.TEXT_SIGNER_TITLE), FormPdfConst.BODY_SIZE, Bold: true),
                    new(c.T(FormTemplateConst.TEXT_SIGNER_NAME), FormPdfConst.BODY_SIZE, Bold: true, SpaceBefore: FormPdfConst.SIGNATURE_SPACE),
                ]));
        }

        // TT05 Đ25.4, 25.5a chỉ nêu tên biên bản, không có mẫu: dùng cùng khung biên bản TT16/2014 PL III; lưu trữ lịch sử là bên giao trả lại
        private static void BbTraLai(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BIÊN BẢN", "Hồ sơ, tài liệu trả lại");
            MinutesOpening(c, $"Căn cứ Quyết định số {c.Fill("SoQuyetDinh")} phê duyệt hồ sơ, tài liệu nộp;",
                (c.T(FormTemplateConst.TEXT_ARCHIVE_NAME), "NguoiGiao", "ChucVuNguoiGiao"), (c.V("TenCoQuanNop"), "NguoiNhan", "ChucVuNguoiNhan"));
            Item(c, $"1. Cơ quan, tổ chức nộp: {c.V("TenCoQuanNop")}");
            Item(c, $"2. Số lần nộp: {c.V("SoLanNop")}");
            Item(c, "3. Danh sách hồ sơ, tài liệu trả lại:");
            Table(c, "DanhSachTraLai", [0.9, 3, 4.1, 3.5]);
            Item(c, $"4. Hình thức trả lại: {c.V("HinhThucTraLai")}");
            Item(c, $"5. Thời gian: {c.V("ThoiGianTraLai")}");
            Item(c, $"6. Người giao: {c.V("NguoiGiao")}; người nhận: {c.V("NguoiNhan")}");
            MinutesClosing(c, "Biên bản này được lập thành 03 bản; bên giao (Lưu trữ lịch sử) giữ 02 bản; bên nhận (cơ quan, tổ chức) giữ 01 bản./.");
            MinutesSigners(c, "NguoiGiao", "NguoiNhan");
        }

        // TT05 Đ25.1a: phê duyệt kèm Báo cáo kết quả xử lý nghiệp vụ, Mục lục được phê duyệt, Danh sách không đạt; thể thức NĐ 30/2020 Mẫu 1.2
        private static void QdPheDuyet(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "QUYẾT ĐỊNH", "Về việc phê duyệt hồ sơ, tài liệu nộp");
            c.Writer.Paragraph($"{Upper(c.T(FormTemplateConst.TEXT_SIGNER_TITLE))} {Upper(c.T(FormTemplateConst.TEXT_ARCHIVE_NAME))}",
                FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Center, spaceAfter: FormPdfConst.AUTHORITY_SPACING);
            Basis(c, FormPdfConst.ARCHIVE_LAW_BASIS, FormPdfConst.TT05_BASIS, $"Theo đề nghị của {c.TextOrDots(FormTemplateConst.TEXT_PROPOSER)}.");
            c.Writer.Paragraph("QUYẾT ĐỊNH:", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Center);
            Item(c, $"Điều 1. Phê duyệt hồ sơ, tài liệu nộp lần {c.V("SoLanNop")} của {c.V("TenCoQuanNop")}, gồm {c.V("TongSoDuocDuyet")}, kèm theo Quyết định này:");
            Item(c, $"1. Báo cáo kết quả xử lý nghiệp vụ số {c.V("SoBaoCao")};");
            Item(c, "2. Mục lục hồ sơ, tài liệu thu nộp được phê duyệt;");
            Item(c, "3. Danh sách hồ sơ, tài liệu không đạt.");
            Item(c, "Điều 2. Quyết định này có hiệu lực kể từ ngày ký.");
            Item(c, $"Điều 3. {c.V("TenCoQuanNop")} và các đơn vị, cá nhân có liên quan chịu trách nhiệm thi hành Quyết định này./.");
            SingleSigner(c,
            [
                new("Nơi nhận:", FormPdfConst.RECIPIENT_TITLE_SIZE, Bold: true, Italic: true, Align: FormAlign.Left),
                new("- Như Điều 3;", FormPdfConst.RECIPIENT_SIZE, Align: FormAlign.Left),
                new("- Lưu: VT, hồ sơ thu nộp.", FormPdfConst.RECIPIENT_SIZE, Align: FormAlign.Left),
            ]);
        }

        // TT05 Đ24.4: viên chức nghiệp vụ lập báo cáo, trình người có thẩm quyền phê duyệt; thể thức NĐ 30/2020 Mẫu 1.4 (có Nơi nhận)
        private static void BcXuLy(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "BÁO CÁO", $"Kết quả xử lý nghiệp vụ hồ sơ, tài liệu nộp lần {c.V("SoLanNop")} của {c.V("TenCoQuanNop")}");
            Item(c, $"1. Tổng số hồ sơ, tài liệu đề xuất thu nộp: {c.V("TongSoDeXuat")}");
            Item(c, $"2. Tổng số hồ sơ, tài liệu có kết quả đạt: {c.V("TongSoDat")}");
            Item(c, $"3. Tổng số hồ sơ, tài liệu không đạt: {c.V("TongSoKhongDat")}; lý do không đạt:");
            Table(c, "DanhSachKhongDat", [0.9, 3, 4.1, 3.5]);
            Item(c, $"4. Đề xuất đối với cơ quan thu nộp: {c.V("DeXuatCoQuan")}");
            Item(c, $"5. Đề xuất đối với người phê duyệt: {c.V("DeXuatNguoiPheDuyet")}");
            c.Writer.Space(FormPdfConst.PARAGRAPH_SPACING);
            c.Writer.Columns(
                (FormPdfConst.SIGNER_COLUMN_RATIO,
                [
                    new("Nơi nhận:", FormPdfConst.RECIPIENT_TITLE_SIZE, Bold: true, Italic: true, Align: FormAlign.Left),
                    new("- Lãnh đạo đơn vị (để phê duyệt);", FormPdfConst.RECIPIENT_SIZE, Align: FormAlign.Left),
                    new("- Lưu: VT, hồ sơ thu nộp.", FormPdfConst.RECIPIENT_SIZE, Align: FormAlign.Left),
                ]),
                (FormPdfConst.SIGNER_COLUMN_RATIO,
                [
                    new(Upper(c.Fill("ChucVuNguoiLap")), FormPdfConst.BODY_SIZE, Bold: true),
                    new(c.Fill("NguoiLap"), FormPdfConst.BODY_SIZE, Bold: true, SpaceBefore: FormPdfConst.SIGNATURE_SPACE),
                ]));
        }

        // TT05 Đ48.4b, c: bảng hồ sơ và bảng tài liệu hết giá trị
        private static void KqThamDinh(FormRenderContext c)
        {
            c.Writer.Columns(
                (FormPdfConst.HEADER_LEFT_RATIO, [new(c.T(FormTemplateConst.TEXT_GOVERNING_BODY), FormPdfConst.AGENCY_SIZE, Bold: true, Underline: true)]),
                (1 - FormPdfConst.HEADER_LEFT_RATIO,
                [
                    new(FormPdfConst.NATIONAL_NAME, FormPdfConst.NATIONAL_SIZE, Bold: true),
                    new(FormPdfConst.MOTTO, FormPdfConst.MOTTO_SIZE, Bold: true, Underline: true),
                ]));
            KhoTitle(c, "KẾT QUẢ THẨM ĐỊNH", "Đề nghị huỷ tài liệu lưu trữ số hết giá trị");
            Item(c, $"1. Đề nghị: {c.V("MaDeNghi")}, danh mục tài liệu hết giá trị năm {c.V("NamDanhMuc")}");
            Item(c, $"2. Người thẩm định: {c.V("NguoiThamDinh")}; ngày thẩm định: {c.V("NgayThamDinh")}");
            Item(c, $"3. Ý kiến chung: {c.V("YKienChung")}");
            Item(c, $"4. Ý kiến từng hồ sơ, tài liệu: đồng ý huỷ {c.V("SoDongDongY")}, không đồng ý {c.V("SoDongKhongDongY")}");
            Table(c, "KetQuaThamDinh", [0.8, 3, 3.6, 2.6, 1.6, 2.6], FormPdfConst.WIDE_TABLE_SIZE);
            c.Writer.Columns(
                (FormPdfConst.SIGNER_COLUMN_RATIO, []),
                (FormPdfConst.SIGNER_COLUMN_RATIO,
                [
                    new("NGƯỜI THẨM ĐỊNH", FormPdfConst.BODY_SIZE, Bold: true),
                    new(c.Fill("NguoiThamDinh"), FormPdfConst.BODY_SIZE, Bold: true, SpaceBefore: FormPdfConst.SIGNATURE_SPACE),
                ]));
        }

        private static void DmHetGiaTri(FormRenderContext c)
        {
            KhoHeader(c);
            KhoTitle(c, "DANH MỤC", "Tài liệu lưu trữ số hết giá trị");
            // TT06/2025 PL II ghi phông (khối) dưới tiêu đề danh mục
            c.Writer.Paragraph($"Phông (khối): {c.Fill("TenPhong")}", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Center);
            c.Writer.Paragraph("I. HỒ SƠ", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Left);
            Table(c, "DanhSachHoSo", [0.8, 3.4, 3.4, 1.4, 1.1, 1.1, 1.6, 1.2], FormPdfConst.WIDE_TABLE_SIZE);
            c.Writer.Paragraph("II. TÀI LIỆU", FormPdfConst.BODY_SIZE, bold: true, align: FormAlign.Left);
            Table(c, "DanhSachTaiLieu", [0.8, 3.8, 3.4, 1.4, 1.1, 1.6, 1.2], FormPdfConst.WIDE_TABLE_SIZE);
            SingleSigner(c);
        }

        #endregion
    }
}
