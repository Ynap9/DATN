# Kiểm trọn luồng 4 vai trò trên DB demo

> Cập nhật 2026-12-05 (Task 108). Kết quả chạy trọn nghiệp vụ trên giao diện thật bằng 4 vai trò, một dự án có QA và một dự án không QA,
> trên DB demo `SO_HOA_DEMO` ([../db/demo.md](../db/demo.md)). Không đổi nghiệp vụ, không sửa code BE / FE.

## Cách chạy

- Chrome headless điều khiển qua CDP, bấm chuột / gõ phím thật trên FE `ng serve` (cổng 4200), BE Debug trỏ DB demo, MinIO thật, SMTP giả.
- Mỗi thao tác đối chiếu DB demo ngay sau khi màn báo xong. Tài khoản: Admin thường `admin.lan`, Leader `leader.minh`, Data `data.an` /
  `data.binh` / `data.cuong`, QA `qa.dung`.
- Dự án có QA "Số hoá hồ sơ lưu trữ UBND huyện Gia Lâm năm 2026" (Công văn, 20 văn bản), dự án không QA "Số hoá quyết định Sở Nội vụ Hà Nội
  năm 2026" (Quyết định, 12 văn bản). Hai dự án giữ lại làm dữ liệu demo.

## Kết quả

| Mục | Vai trò | Thao tác | Kết quả |
|---|---|---|---|
| A1 | Admin | Tạo metadata Công văn (4 trường qua form + trường danh mục "Thời hạn bảo quản" tạo danh mục ngay trong form), Quyết định (Thêm nhanh), bật Tính tiền | Đạt 7/7 |
| A1 | Admin | Tạo 2 dự án (có QA / không QA, không Google Sheet), thêm Leader vào từng cặp | Đạt 5/5 |
| A2 | Leader, Admin | Leader thêm Data / QA (dự án không QA khoá nút QA); chưa có giá công ty thì Leader bị khoá ô giá thực nhận; Admin đặt giá công ty, Leader đặt giá thực nhận | Đạt 20/20 |
| A2 | Leader | Import Excel "Thêm mới" qua wizard (chọn file thật, file lên MinIO), chia phiếu Data theo hộp | Đạt 11/11 |
| Menu | 4 vai trò | Mở từng mục menu: đúng đường dẫn, không HTTP 403, không toast lỗi (Admin 21, Leader 12, Data 4, QA 4 mục) | Đạt 45/45 |
| A3 | Data | Nhập liệu 25 văn bản ở màn Nhập liệu (có ô danh mục); dự án không QA văn bản không vào QA | Đạt |
| A3 | Leader | Giao QA phụ trách 2 hộp (cây QA chỉ có nút có văn bản đã kiểm) | Đạt |
| A3 | QA, Data | Chấm Đạt 9, Trả lại 3 (đánh "Sai" trường + lý do); Data sửa ("Lưu · gửi QA lại"), QA chấm Đạt lại | Đạt |
| A3 | Data, QA, Leader | Trả lần 2 → tag "Trả 2 / 3" + dòng cam; trả lần 3 → về pool, người cũ mở thấy "không được giao cho bạn"; Leader thấy "1 về pool", giao lại; người mới sửa, QA Đạt | Đạt |
| A4 | Data, Admin, Leader | Kiểm văn bản cuối dự án không QA → tự vào Đang nghiệm thu (audit người kiểm); Admin Hoàn tất → Đã xong; Leader tải biên bản PDF (có tên dự án); Data mở văn bản → chỉ đọc | Đạt 5/5 |
| A5 | Data, QA, Leader | Màn Tiền công khớp khối lượng tính lại từ DB × giá thực nhận (data.an 45 × 250, data.binh 35 × 250, qa.dung 16 × 800, Leader tổng 32.800 đ); Data / QA không thấy dòng người khác | Đạt 7/7 |
| A6 | Admin, Leader | Xuất Excel ở tab Xuất dữ liệu, tải về đủ 20 / 12 văn bản | Đạt 2/2 |
| A6 | Admin | Tải thư mục hồ sơ (Excel mẫu + 12 PDF), kiểm, đóng gói SIP, tải ZIP có đủ 12 PDF | Đạt |
| A6 | Leader | Gọi API tạo phiên đóng gói → HTTP 403; mở thẳng màn → chuyển `/auth/access` | Đạt 2/2 |

## Ghi nhận

- Leader mặc định **không** có `Function.Construction.Project.Accept` ([03](03-vai-tro-mac-dinh.md)): màn Báo cáo tiến độ của Leader không có nút
  Bắt đầu / Hoàn tất nghiệm thu, Admin bấm. Đúng phân quyền hiện tại; demo Leader nghiệm thu thì gán thêm key cho role Leader.
- Trường mới tạo mặc định tắt Tính tiền: chưa bật thì khối lượng Data ở màn Tiền công là 0 ([24](24-don-gia-tien-cong.md) K1). Khi dựng dự án
  phải bật cột "Tính tiền" ở bảng trường.
- Giao QA phụ trách chỉ làm được sau khi có văn bản đã kiểm: cây QA rỗng ("Không còn hộp / hồ sơ chưa giao") khi Data chưa kiểm gì
  ([23](23-chia-phieu.md)).
- Lưu ý: Khi tự động hoá màn Nhập liệu, chuyển trang ngay khi DB đã ghi (trước khi FE nhận phản hồi Lưu) thì form còn trạng thái đang sửa và
  trình duyệt bật hộp "Rời trang?". Không phải lỗi màn: chờ toast "Đã lưu" rồi mới điều hướng. Mở rồi rời văn bản không gõ gì không bật hộp.
- Lưu ý: Thư mục đóng gói tự sinh phải đặt mã lưu trữ tài liệu (`docCode`) = mã hồ sơ + "." + 7 chữ số; để bằng tên file thì mọi tài liệu lỗi
  ([32](32-dong-goi-phien-kiem.md)). Mã tài liệu `docId` vẫn là tên file để ghép file với dòng.

> **Tiếp:** [39-trang-chu-theo-vai.md](39-trang-chu-theo-vai.md) — trang chủ theo vai trò (Task 85).
