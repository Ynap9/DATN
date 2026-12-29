# Trang chủ số liệu và báo cáo thống kê theo kỳ

> `DashboardService` (module Core): thẻ số liệu, việc cần chú ý, hoạt động trong kỳ, xuất Excel (NĐ 113 Đ21.1, TT05 Đ44.3b). Cập nhật 2026-12-28.
> Màn: [FE 13](../../../fe/kho/architecture/13-trang-chu-so-lieu.md).

Chỉ đọc bảng của các module khác, không bảng riêng, không migration. Mỗi khối số liệu một truy vấn gộp ở SQL, không tải dòng về đếm.

## API

`api/v1/core/dashboard`, mọi API cần `Function.Core.Dashboard.View` (mặc định Lãnh đạo lưu trữ, Viên chức lưu trữ, Admin).

| API | Trả về |
|---|---|
| `GET summary` | Phông; hồ sơ, gói tài liệu, văn bản, trang, dung lượng (byte) của hồ sơ Đang lưu; số Xem xét hủy, Đã hủy; `publishLevels` hồ sơ theo mức công bố, `documentTypes` văn bản theo tên loại |
| `GET attention` | Danh sách khối có việc: `type`, `typeName`, `count`, `refId` |
| `GET activity?fromDate&toDate` | Hoạt động và tỷ lệ đúng hạn trong kỳ, `receivedDays` / `requestDays` theo ngày và loại; thiếu ngày thì lấy 30 ngày gần nhất, tính cả hôm nay |
| `GET export?fromDate&toDate` | Tệp `ThongKeKho_<từ>_<đến>.xlsx`; lỗi trả HTTP 200 kèm JSON |

Mã lỗi: 4501 khoảng ngày sai, 4502 xuất quá 1 năm (chỉ `export` giới hạn, `activity` thì không).

## Việc cần chú ý

Khối chỉ trả về khi đếm được lớn hơn 0 **và** người xem có quyền mở màn đích (`DashboardConst.ATTENTION_PERMISSIONS`). FE chọn màn đích theo `type`.

| `type` | Đếm gì | Quyền | `refId` |
|---|---|---|---|
| 1 | Đăng ký Chờ xác nhận quá `ResponseDeadline` | `ThuNop.Registration.View` | |
| 2 | Đăng ký Đã trình quá `ApprovalDeadline` (60 ngày từ ngày tiếp nhận, như màn phê duyệt) | `ThuNop.Approve` | |
| 8 | Đăng ký Đang xử lý (chưa trình) quá `ApprovalDeadline`; trả ngay sau type 2 | `ThuNop.Receive` | |
| 3 | Phiếu Chờ xét / Đang xét quá `Deadline` | `SuDung.Request.Review` hoặc `.Approve` | |
| 4 | Lượt sao lưu gần nhất đã chạy xong mà không Đạt (0 hoặc 1) | `BaoQuan.Backup.View` | Lượt đó |
| 5 | Lượt kiểm toàn vẹn còn lỗi Chưa xử lý | `BaoQuan.Integrity.View` | Lượt mới nhất còn lỗi |
| 6, 9, 10, 7 | Chữ ký Bị thu hồi, Không hợp lệ, Hết hạn bảo vệ, Sắp hết hạn bảo vệ (đúng 4 loại vào chuông) của lượt kiểm hoàn thành gần nhất | `BaoQuan.Signature.View` | Tác vụ của lượt |

Khối 5 bỏ lỗi của hồ sơ / tài liệu đã huỷ. Khối 6, 7 bỏ văn bản đã huỷ hoặc có phiên bản tạo sau lúc kiểm (đã gia hạn / ký lại), nên có thể ít hơn màn
Kiểm chữ ký: màn đó hiện nguyên kết quả của lượt.

## Cách tính trong kỳ

- **Hồ sơ vào kho**: trạng thái Đang lưu, Xem xét hủy hoặc Đã hủy. Hồ sơ thu nộp tính theo ngày **phê duyệt** đăng ký, hồ sơ nạp gói tính theo
  ngày nạp, riêng hồ sơ phải chờ xử lý trùng thì theo ngày quyết tiếp nhận (`DecidedDate`). Hồ sơ Chờ duyệt, Chờ xử lý trùng, Không tiếp nhận không tính.
- **Tỷ lệ đúng hạn** (`CountOnTime`): lấy đơn nhận trong kỳ. Đã trả lời thì so với hết ngày hạn; chưa trả lời mà quá hạn là trễ; chưa trả lời còn
  hạn thì chưa tính. Chưa có đơn nào thì `percent` null.
- **Đăng ký nộp** so với lần trả lời **đầu tiên** (đồng ý, yêu cầu sửa, từ chối) lấy từ `SubmissionStatusHistory`, vì hạn chỉ tính một lần từ lần
  gửi đầu. Đừng dùng `ReviewedDate`: lần xét lại ghi đè cột này, kho sẽ bị tính trễ vì cơ quan nộp sửa lâu.
- **Phiếu yêu cầu** so với lúc chuyển Đã trả kết quả / Từ chối; phiếu độc giả tự huỷ bỏ ra.
- **Chữ ký sắp hết hạn bảo vệ** lấy từ lượt kiểm hoàn thành gần nhất trong kỳ; kỳ không có lượt nào thì null, khác với 0.

- **Theo ngày**: chỉ trả ngày có phát sinh, FE tự điền 0. `receivedDays` cùng truy vấn với số hồ sơ vào kho nên cộng lại luôn bằng nhau.
- **Văn bản theo loại** (không theo kỳ): đọc trường `type_name` của hồ sơ Đang lưu, mã ngoài bảng mã thì hiện nguyên; văn bản chưa có loại
  không nằm trong danh sách, FE cộng vào "Loại khác".

## Tệp Excel

| Sheet | Nội dung |
|---|---|
| Tài liệu | Theo phông: hồ sơ, gói, văn bản, trang, dung lượng **tại thời điểm xuất**; cột cuối là số tiếp nhận trong kỳ |
| Thu nộp | Số đăng ký gửi / hoàn thành, hồ sơ và gói vào kho, trạng thái hiện tại, tỷ lệ đúng hạn |
| Khai thác | Phiếu theo loại và kết quả, tỷ lệ đúng hạn, độc giả theo hai trục |
| Bảo quản | Sao lưu, kiểm toàn vẹn, kiểm chữ ký, sự cố |
| Huỷ | Đề nghị lập trong kỳ theo trạng thái, hồ sơ và tài liệu riêng lẻ đã huỷ theo lý do |

Lưu ý: hệ thống không lưu số liệu từng ngày nên sheet Tài liệu của một kỳ cũ vẫn là hiện trạng lúc xuất; câu đầu sheet ghi rõ thời điểm.

`IExcelExternal.CreateWorkbook` dựng nhiều sheet, mỗi sheet nhiều bảng và giữ ô kiểu số. `CreateTable` cũ ghi mọi ô dạng chữ, dùng cho danh sách có mã.

## Hiệu năng

Đo trên LocalDB với 20.310 văn bản (2026-12-21, gọi qua API, 5 lần mỗi loại): `summary` 15–71 ms, `attention` 39–54 ms, `activity` 16–73 ms,
`export` 85–117 ms.
