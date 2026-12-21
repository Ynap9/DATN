# Module sử dụng: theo dõi hạn chung

> **Phần 16** · trước: [15-module-cung-cap-thong-tin.md](15-module-cung-cap-thong-tin.md) · tiếp: [17-module-so-phuc-vu-doc-gia.md](17-module-so-phuc-vu-doc-gia.md) · liên quan: [10-module-thu-nop.md](10-module-thu-nop.md), [12-module-doc-gia.md](12-module-doc-gia.md), [13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-21 (KHO-DV-B).

Một bảng chung mọi việc đang chờ xử lý và job nhắc hạn (NĐ 113 Đ19.1). Service `TrackingService`, route `api/v1/usage/tracking`,
hằng `TrackingConst`, bảng `sudung.TrackingReminder`, job `TrackingRemindJob`. Chỉ đọc bảng gốc, không thêm cột vào bảng của module khác.

## Nguồn

| Loại | Bảng gốc, điều kiện | Hạn | Bước đang chờ |
|---|---|---|---|
| 1 Đăng ký nộp chờ xác nhận | `SubmissionRegistration` Status 2 | `ResponseDeadline` | Viên chức |
| 2 Đăng ký nộp Đã trình | `SubmissionRegistration` Status 8 | `ApprovalDeadline` (60 ngày lịch từ lúc tiếp nhận) | Lãnh đạo |
| 3 Đăng ký độc giả | `Reader` Chờ duyệt | `Deadline` | Viên chức |
| 4–6 Phiếu đọc / sao / cung cấp thông tin | `UsageRequest` Chờ xét / Đang xét | `Deadline` | Lãnh đạo nếu còn đợt trình chưa duyệt, QLNN nếu còn dòng trình QLNN, còn lại Viên chức |

- Các nguồn gộp bằng `Concat` (SQL `UNION ALL`), lọc và phân trang ở DB, sắp theo hạn tăng dần nên quá hạn lên đầu.
- Phiếu cung cấp thông tin Đang xử lý / Chờ phê duyệt kết quả không vào bảng: `Deadline` của phiếu là hạn xét, không phải hạn trả kết quả.
- "Còn / quá" đếm ngày làm việc (`IWorkingDayService.CountWorkingDays`), chỉ tính cho các dòng của trang. Hạn rơi vào ngày nghỉ thì vẫn
  tính ít nhất một ngày.

## API và quyền

| Route | Quyền | Việc |
|---|---|---|
| `GET` | `Tracking.View` | Lọc loại, trạng thái (theo bảng gốc, dùng kèm loại), tình trạng hạn (1 quá, 2 hôm nay, 3 còn, 4 quá và hôm nay), khoảng ngày gửi, từ khoá mã / người gửi |

Người xem chỉ thấy loại việc mà mình có quyền xem màn gốc, kiểm bằng `IPermissionService.HasAnyPermission`:

- đăng ký nộp: `ThuNop.Registration.View`;
- độc giả: `Reader.View` hoặc `.Approve`;
- phiếu: `Request.Review`, `.Approve` hoặc `Info.Approve`.

Mã lỗi `3211` loại sai, `3212` tình trạng hạn sai, `3213` từ ngày sau đến ngày.

## Job nhắc

`BackgroundJob:Jobs:TrackingRemind` (mặc định `0 7 * * *`). Ngày nghỉ thì `RemindDue` tự bỏ qua.

- Việc hết hạn hôm nay: tin `TRACKING_DUE` tới người có quyền xử lý bước đang chờ (`Registration.Review`, `ThuNop.Approve`,
  `Reader.Approve`, `Request.Review` / `.StateApprove` / `.Approve`).
- Việc đã quá hạn: tin `TRACKING_OVERDUE` tới những người đó và mọi người có vai trò `LanhDaoLuuTru`.
- Mỗi việc mỗi mốc ghi một dòng `TrackingReminder` (chỉ mục duy nhất `RefType, RefId, Milestone`), nên chỉ nhắc một lần.
- Tin mang `RefType` `Registration` / `Reader` / `UsageRequest` và `RefId` của bảng gốc để FE mở màn chi tiết.

Lưu ý: hạn rơi vào ngày nghỉ (hay gặp với hạn phê duyệt tính theo ngày lịch) thì sáng hôm đó job không chạy. Việc đó chỉ được nhắc mốc
Quá hạn vào ngày làm việc kế tiếp, không có tin Đến hạn.

Chưa kiểm: chưa chạy job và chưa gọi API trên DB thật. Câu gộp đã in thử bằng `ToQueryString()` và dịch được.
