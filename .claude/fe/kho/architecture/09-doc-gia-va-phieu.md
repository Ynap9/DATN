# Độc giả và phiếu yêu cầu

> Màn của KT-A (đăng ký độc giả), KT-D (phiếu đọc / sao), KT-E (bản cấp), KT-G (phiếu cung cấp thông tin), DV-B (theo dõi hạn), DV-C (sổ). Nghiệp vụ và API ở
> [BE 13–15](../../../be/kho/architecture/README.md); trang này chỉ ghi phần FE.

## Thành phần

| Màn | Route, quyền | Nội dung |
|---|---|---|
| `auth/reader-register` | `/auth/reader-register`, không cần đăng nhập | Cùng khung trang đăng nhập; gửi xong báo xét trong 01 ngày làm việc. Link "Đăng ký độc giả" ở trang đăng nhập |
| `usage/reader/reader-list`, `reader-detail` | `/kho/usage/reader[/:id]`, `Menu.SuDung.Reader` / `Reader.View` / `Reader.Approve` | Bảng lọc trạng thái, hạn duyệt chỉ hiện khi Chờ duyệt, quá hạn tô đỏ. Chi tiết: Duyệt (chọn Nội bộ / Bên ngoài), Từ chối (lý do), Sửa đối tượng |
| `usage/my-request/my-request-list` | `/kho/usage/my-request`, `Request.Create` | Phiếu của độc giả; nút Phiếu cung cấp thông tin, Phiếu đang lập |
| `usage/my-request/my-request-form` | `/kho/usage/my-request/new?kind=1\|2\|3` | Đọc: dòng là hồ sơ trong giỏ; Sao: dòng là văn bản, chọn trang, định dạng, hình thức; Cung cấp thông tin: 3 thẻ hình thức, chủ đề, trường tin, hồ sơ liên quan |
| `usage/my-request/my-request-detail` | `/kho/usage/my-request/:id` | Kết quả từng dòng đã duyệt, bản cấp (Đọc / Tải), huỷ khi Chờ xét. Link trong thư báo bản cấp (`UsageCopyConst.MY_REQUEST_PATH_FORMAT`) trỏ vào đây |
| `usage/request/request-list` | `/kho/usage/request`, `Request.Review` / `Approve` / `StateApprove` / `Info.Approve` | Tab Tất cả, Chờ duyệt (Lãnh đạo), Chờ phê duyệt kết quả (`Info.Approve`), Được trình (QLNN, chỉ tab này) |
| `usage/request/request-detail` | `/kho/usage/request/:id` | Xét từng dòng, Trình QLNN, Trình duyệt đợt, Duyệt đợt, ý kiến QLNN, cấp bản, khối kết quả cung cấp thông tin |

## Theo dõi hạn

`usage/tracking/tracking-list` ở `/kho/usage/tracking`, quyền `Menu.SuDung.Tracking` / `Tracking.View`; mục menu "Theo dõi hạn"
(pi-clock) đứng ngay dưới Trang chủ. Bảng một dòng một việc đang chờ, BE đã lọc theo quyền xem màn gốc và sắp quá hạn lên đầu. Nhãn
Còn / quá: đỏ Quá N ngày, vàng Đến hạn hôm nay, xanh Còn N ngày. Ô Trạng thái chỉ mở khi chọn loại là phiếu (các loại khác mỗi loại
một trạng thái chờ). Bấm Loại mở chi tiết gốc: đăng ký nộp, độc giả hoặc phiếu. Tin `TRACKING_DUE` / `TRACKING_OVERDUE` ở chuông mở
cùng chỗ theo `refType`.

Lệch thiết kế: bộ lọc ngày gửi để trống mặc định thay vì 30 ngày, vì việc gửi lâu hơn 30 ngày chính là việc quá hạn cần thấy.

## Sổ

`usage/ledger/ledger-page` ở `/kho/usage/ledger`, quyền `Menu.SuDung.Ledger` / `Ledger.View`; tab "Sổ" đứng trước "Nhật ký truy cập"
trong mục menu "Sổ và nhật ký". Bốn tab theo bốn sổ, cột đúng mẫu TT06 (`LEDGER_COLUMNS`), lọc khoảng ngày mặc định năm hiện tại. Nút
Xuất Excel mở hộp nhập địa danh (bắt buộc, in ở tờ bìa) rồi tải tệp của tab đang mở theo khoảng ngày đang lọc.

Dùng chung ở `usage/shared`: `usage-cart-panel` (khung Phiếu đang lập), `usage-request-info` (phần khai), `usage-request-history`,
`usage-reading-dialog` (bản đọc trong `app-pdf-viewer`), `usage-template-dialog` (chọn mẫu chữ ký), `usage-deadline-cell`.

Menu: mục "Phiếu của tôi" (`Request.Create`) sau Tra cứu; mục "Độc giả và phiếu" có tab Phiếu yêu cầu, Độc giả.

## Quy ước

- Giỏ phiếu đang lập (`UsageCartService`) giữ ở `localStorage` (`kho.usage.cart`), không có nháp ở BE. Gửi phiếu thành công mới xoá
  giỏ loại đó. Giỏ là `signal` để ô "Thêm vào phiếu" trong bảng đổi theo khi bỏ dòng ở khung giỏ.
- Phiếu Đọc thêm ở bảng tra cứu và trang hồ sơ; phiếu Sao thêm ở từng văn bản trong mục lục. Hồ sơ liên quan của phiếu cung cấp thông
  tin lấy từ hồ sơ đang có trong giỏ phiếu đọc.
- Trần số hồ sơ mỗi phiếu là quy tắc nghiệp vụ, FE chỉ đếm, BE chặn (`REQUEST_MAX_DOSSIERS`). FE không tính trước hạn xét; hạn lấy từ kết
  quả gửi phiếu.
- Xét dòng: chỉ gửi dòng đã đổi ý kiến. Dòng có điều kiện đồng ý thì vẫn Chờ xét tới khi Trình QLNN. Nút Trình duyệt đợt ẩn khi còn ý
  kiến chưa lưu.
- Cấp bản (KT-E) theo nhóm: Cấp bản sao (bản số không xác thực / có xác thực), Dựng DIP, Đã cấp bản giấy, Ký xác thực, Cấp lại (bản đang Chờ ký), Đóng gói DIP;
  mỗi nút áp cho mọi dòng đủ điều kiện. Cơ quan quản lý nhà nước không gọi API bản cấp. Tạo tệp chạy tác vụ nền, xong (SignalR, mất kết nối thì hỏi lại) thì nạp lại bản cấp.
- Ký (bản sao có xác thực, kết quả trích xuất / tổng hợp) chọn mẫu chữ ký rồi mở màn ký với `?batchId=`.
- Tải bản cấp và bản đọc đi qua `DownloadService` (blob); lỗi nghiệp vụ là JSON trong blob, đọc bằng `readErrorResponse`.

Bẫy: thiết kế có cột "Kết quả" ở Phiếu của tôi và bộ lọc "Mọi quốc tịch" ở danh sách độc giả, nhưng API danh sách không trả / không lọc
các trường đó; muốn có thì thêm ở BE trước.

Đã bấm trên trình duyệt với kho thật 2026-12-28: phiếu sao bản số (trả lại viên chức, trình lại, duyệt, cấp, độc giả tải), phiếu đọc hồ sơ có điều kiện
(QLNN cho ý kiến, lãnh đạo duyệt, độc giả đọc trên màn). Phiếu DIP, bản sao có xác thực và kết quả trích xuất đã ký token thật, độc giả tải được.

> **Tiếp:** [README.md](README.md)
