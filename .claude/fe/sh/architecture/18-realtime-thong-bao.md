# Realtime và Thông báo (Core)

> **Phần 18/19** · trước: [17-man-kiem-tra-dong-goi.md](17-man-kiem-tra-dong-goi.md) · mục lục: [README.md](README.md)

Task 95 (2026-12-02): kết nối SignalR một lần cho cả app, chuông + popover ở topbar, toast cho tin cần làm ngay,
2 dialog (văn bản QA trả lại, chi tiết tác vụ nền) và trang `/sohoa/core/notification`. Nghiệp vụ phát tin, API và
sự kiện ở [BE 37](../../../be/sh/nghiep-vu/37-thong-bao.md); tác vụ nền ở [BE 36](../../../be/sh/nghiep-vu/36-tac-vu-nen.md).

## File

| Thứ | Chỗ |
|---|---|
| Kết nối hub | `core/realtime/realtime.service.ts` + `shared/constants/realtime.constants.ts` (`@microsoft/signalr`) |
| Trạng thái thông báo | `core/notification/notification.store.ts` (số chưa đọc + 20 tin mới nhất, toast) |
| Bấm tin đi đâu | `core/notification/notification-action.service.ts`, dùng chung cho chuông và trang |
| Chuông + popover | `core/layout/app-notification-bell/`, đặt trong `app-topbar` trước chấm Trực tuyến; style `.app-topbar-bell`, `.app-notification-pop` ở `_topbar.scss` |
| 2 dialog | `shared/components/returned-submissions-dialog/`, `shared/components/background-task-detail-dialog/` |
| Trang | `features/core/notification/` (`notification-list` + ô `notification-title-cell`) |
| API / hằng | `NotificationService`, `BackgroundTaskService.findById`, `ProjectService.findDropdown`; `notification.constants.ts`, `background-task.constants.ts` |

Lưu ý: action service và 2 dialog được cả `core/layout` (chuông) lẫn `features` (trang) dùng, nên đặt ở `core/notification`
và `shared/components`. Đừng chuyển về `features/core/...`: `core` import `features` là ngược chiều phụ thuộc ([README](README.md)).

## Kết nối realtime

- `AppLayout` (khung đã đăng nhập) gọi `RealtimeService.start()` + `NotificationStore.start()`, `DestroyRef` gọi `stop()`
  nên đăng xuất / hết phiên là đóng kết nối, không thử lại.
- Hub `/hubs/notification` xác thực bằng cookie `sh_access_token` như API, FE chỉ cần `withCredentials: true`.
- Tự nối lại theo mốc `0 / 2 / 5 / 10 s`; hết lượt (hoặc server đóng) thì thử lại đều mỗi 5 s cho tới khi được.
- `status` (signal): `connected` → topbar "Trực tuyến" chấm xanh; còn lại "Đang kết nối lại" chấm cam (`is-offline`).
- `on<T>(event)` trả Observable; người nghe giữ theo tên sự kiện nên kết nối tạo mới vẫn gắn lại được.
- Sự kiện (`REALTIME_EVENT`): `NotificationCreated`, `NotificationRead`; Task 96 thêm `BackgroundTaskUpdated` (màn Tiến độ xử lý, wizard,
  tab Xuất, màn Kiểm tra & đóng gói [17](17-man-kiem-tra-dong-goi.md)) và `PairImportChanged` (`PairImportStore`, [19](19-man-tien-do-xu-ly.md)).

## NotificationStore

- REST là nguồn chính: `start()` và **mỗi lần nối lại** (trừ lần kết nối đầu) gọi `my/paging` (20) + `my/unread-count`,
  vì tin phát lúc mất mạng không tới được. Lần nạp sau huỷ lần nạp trước.
- `NotificationCreated`: tin mới (hoặc tin gom cùng id) lên đầu, giữ tên dự án / loại văn bản của dòng cũ (sự kiện không
  mang), số chưa đọc lấy theo sự kiện. Type `IMPORT_STARTED`, `QA_RETURNED`, `TICKET_ASSIGNED` hiện toast `info`.
- `NotificationRead` (đọc ở tab khác): đặt lại số; về 0 thì đánh dấu đã đọc cả danh sách đang giữ.
- `markRead` / `markAllRead` lấy số chưa đọc theo BE trả về, không tự trừ. `markAllRead(readIds)` đánh dấu đã đọc đúng các id đó trong danh
  sách đang giữ (không dựa vào số, vì tin mới tới sau câu UPDATE làm số > 0).

## Chuông, popover

- Badge đỏ khi có tin chưa đọc, quá 99 hiện `99+`. Popover 400px, `appendTo="body"`.
- Tab Tất cả (từ store) / Chưa đọc (gọi REST `isRead=false`, 20 tin, không lọc trên 20 tin của store). Nhóm Hôm nay /
  Hôm qua / Trước đó; giờ: dưới 60 phút "n phút", hôm nay / hôm qua `HH:mm`, cũ hơn `dd/MM HH:mm`.
  Giờ hiện tại là signal `_now` cập nhật mỗi phút và khi mở popover; chữ "n phút" và nhóm ngày tính theo nó. Lưu ý: đừng gọi `Date.now()`
  / `new Date()` trong đường tính chữ của template: lúc sang phút mới bản dev ném `NG0100`.
- Mở chuông là đọc hết (chốt 2026-12-12, sohoa và kho giống nhau): còn tin chưa đọc thì lấy REST `isRead=false` trước, có tập id rồi mới
  gọi `read-all` (một lần mỗi lần mở), số về theo BE trả. Trong lần mở đó các dòng vừa đọc vẫn tô, tab Chưa đọc giữ danh sách lúc mở, không
  gọi lại REST; đóng popover thì bỏ tô. Tin mới tới khi đang mở không tự đánh dấu (tô, số tăng); lần mở sau mới đọc. Hai nút "Đánh dấu
  đã đọc" (popover, trang Thông báo) giữ nguyên.
- Icon + màu theo Type ở `NOTIFICATION_ICONS` (tone có cả `toneClass` và `severity`, tag cột Loại của trang dùng chung).
- Dòng là `div role="button"` vì bên trong có nút link hành động (button lồng button không hợp lệ).

## Bấm tin đi đâu

| Type | Bấm dòng / link |
|---|---|
| `QA_RETURNED` | Link "Xem văn bản": dialog văn bản QA trả lại của cặp |
| `QA_SAMPLE_*` (nhóm Chấm mẫu QA) | Tin chốt trượt (`isPassed = false`, icon đỏ): "Xem văn bản sai" mở dialog như trên; còn lại sang danh sách văn bản cặp `?view=qa` ([25](25-man-cham-mau-qa.md)) |
| `QA_RETURNED_DAILY`, `MEMBER_*` | Danh sách dự án |
| `IMPORT_*`, `EXPORT_*` | Màn Nhập / Xuất, cặp truyền qua `?projectId=&documentTypeId=` (picker đọc URL) |
| Lỗi Import / Xuất | Có `backgroundTaskId` (chỉ dòng của Admin): link "Xem chi tiết" mở dialog tác vụ; không có: "Mở Nhập / Xuất" |
| `TICKET_*` | Danh sách văn bản của cặp |
| `PROJECT_DEADLINE`, `ACCEPTANCE_*` | Màn dự án |
| `PROJECT_STORAGE_RELEASE_*` (nhóm Giải phóng kho) | Danh sách dự án; tin lỗi của Admin có "Xem chi tiết" |
| `PACKAGE_*` (nhóm Đóng gói: kiểm / dựng xong, lỗi) | Màn Kiểm tra & đóng gói (tự khôi phục phiên đang nhớ); tin lỗi của Admin có "Xem chi tiết" |

Thiếu id để đi thì chỉ đánh dấu đã đọc. Đánh dấu đã đọc do nơi gọi làm, action service chỉ điều hướng.

Lưu ý: BE gắn `backgroundTaskId` cho dòng của Admin cả khi tác vụ **thành công**; "Xem chi tiết" chỉ cho tin lỗi
(`hasTaskDetail`), đừng nới thành "có `backgroundTaskId` là hiện".

- Dialog QA trả lại: tiêu đề = tiêu đề tin, bảng Văn bản / Hộp › hồ sơ ("(Không có hộp)") / Lý do / Trường sai (tag đỏ) /
  Lúc / "Mở" (màn Nhập liệu); "Mở danh sách Trả lại" sang danh sách cặp `?statusCheck=2`. Văn bản đã xoá BE không trả.
- Dialog tác vụ: Kind dạng chữ (`BACKGROUND_TASK_KIND_LABELS`, chưa khai thì hiện mã), Dự án, Người chạy, Kết quả
  ("thử lại a / b lần"), Thời gian, Mã job (`hangfireJobId`), khối `<pre>` `errorDetail` chỉ khi API trả (Admin).
  Task 96 làm lại dialog và thêm nút "Mở Tiến độ xử lý": xem [19](19-man-tien-do-xu-ly.md).

## Trang Thông báo

- Route `core/notification` không key quyền (đủ `authGuard` của layout), không có trên menu; vào từ "Xem tất cả thông báo".
- Lọc: pill Tất cả / Chưa đọc n, Loại theo `NOTIFICATION_GROUPS` (gửi `types`), Dự án (`project/dropdown`, ẩn khi không có
  `Project.View`), Từ ngày / Đến ngày (2 `app-calendar`; `selectionMode="range"` của thư viện còn `console.log`). Đổi lọc về trang 1.
- Bảng server, cỡ trang 25 (khớp `rowsPerPageOptions`); thao tác qua menu chuẩn: Mở / Xem chi tiết.
- Nạp lại theo `effect` trên `unreadCount` của store: đọc / tin mới ở đâu bảng cũng tự cập nhật. Lượt nạp mới huỷ lượt
  đang chạy, tránh kết quả chưa lọc về sau đè kết quả đã lọc.

## Kiểm thử

Trình duyệt headless qua CDP trên DB dev, 2026-12-02: kết nối 8/8, store + toast 7/7, chuông 22/22, điều hướng + dialog 14/14,
trang 23/23, test tổng theo checklist 19/19 (DEV_DELAY xong / lỗi thật, 2 tab, QA trả 3 văn bản). Dữ liệu tạm `ZZTEST95` đã dọn.

Lưu ý: Hangfire trên DB dev chung có cả server máy khác; job bị máy kia nhận thì `NotificationCreated` phát trên hub máy kia,
trình duyệt nối vào server mình không thấy badge nhảy. Không phải lỗi FE; khi demo / test thì dùng DB riêng hoặc tạo lại tác vụ.

> **Tiếp:** [19-man-tien-do-xu-ly.md](19-man-tien-do-xu-ly.md) — màn Tiến độ xử lý và khoá nút khi cặp đang import.

Đã kiểm 2026-12-13 trên DB demo (sohoa) và DB kho cục bộ (kho, đã xoá): nhãn giờ chạy theo phút, mở chuông gọi `my/paging?isRead=false` rồi `my/read-all` đúng một lần, tab Chưa đọc là bản chụp lúc mở (không nhận tin realtime, có từ trước), hai tab đồng bộ badge qua SignalR. Kho: chưa kiểm được tin đẩy realtime vì kho chưa có tác vụ nào sinh tin.
