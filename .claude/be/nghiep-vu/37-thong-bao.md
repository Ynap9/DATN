# Core — thông báo theo vai trò (UserNotification)

> Cập nhật 2026-12-02. Thông báo trong ứng dụng cho từng người: một dòng `core.UserNotification` mỗi người nhận, câu dựng theo vai trò,
> gom tin dồn dập, tổng hợp QA trả lại 17:30 cho Leader, API "của tôi" và SignalR. Hiện phát từ 2 nguồn: kết thúc
> [tác vụ nền](36-tac-vu-nen.md) (gồm import hồ sơ Task 92, xuất Excel / Google Sheet Task 93) và job tổng hợp; các nguồn khác (mục cuối) gọi cùng service ở task sau.

## Bảng `core.UserNotification`

Migration `Add_UserNotification`. Entity khuôn như `BackgroundTask` (setter private, tạo qua `Create`), không xoá mềm (job dọn xoá cứng).
Index `(UserId, IsRead, CreatedDate)` phục vụ đếm chưa đọc và danh sách.

| Cột | Ý nghĩa |
|---|---|
| `UserId` | Người nhận; mỗi người nhận một dòng |
| `Type` (≤ 50) | `NotificationConst.TYPE_*` (16 Type khai sẵn, đợt này phát `IMPORT_DONE`, `IMPORT_FAILED`, `EXPORT_DONE`, `EXPORT_FAILED`, `QA_RETURNED`, `QA_RETURNED_DAILY`) |
| `Title` (≤ 200), `Body` (≤ 1000) | Câu đã dựng sẵn theo vai trò người nhận; dài hơn thì cắt |
| `ProjectId`, `DocumentTypeId` | Cặp (có thể null); khoá gom tin |
| `BackgroundTaskId` | Chỉ ghi ở dòng của Admin / SuperAdmin để mở chi tiết kỹ thuật ([36](36-tac-vu-nen.md#api)) |
| `PayloadJson` | `{ "SubmissionIds": [...] }` — chỉ id, tối đa 200 id mới nhất; chi tiết đọc lại từ bảng gốc khi xem |
| `GroupCount` | Số lần tin đã gom vào dòng |
| `IsRead`, `ReadDate`, `CreatedDate` | Giờ Việt Nam; gom tin đẩy `CreatedDate` lên lần gom cuối |

## Phát — `INotificationService.NotifyAsync`

Nghiệp vụ gọi **sau khi đã lưu**, với `NotifyRequestDto`: `Type`, cặp, `BackgroundTaskId`, `UserIds`, `MemberRoles`, `IncludeAdmins`,
`ActorUserId`, `ErrorMessage`, `SubmissionIds`, `ProjectCounts`.

- Người nhận = `UserIds` ∪ thành viên **đang hoạt động** của cặp có vai trò trong `MemberRoles` (không truyền loại văn bản thì mọi loại của dự
  án) ∪ mọi Admin / SuperAdmin khi `IncludeAdmins`; bỏ trùng, nên người vừa là người tạo vừa là Admin chỉ có một dòng.
- `NotificationService` mở **DI scope riêng** rồi giao `NotificationWriter` ghi: DbContext / transaction riêng, lỗi ghi không để lại thay đổi dở
  trên DbContext của nghiệp vụ. Mọi lỗi **chỉ ghi log**, không ném ra — nghiệp vụ vẫn thành công.
- Lưu xong đẩy SignalR `NotificationCreated` `{ id, type, title, body, projectId, documentTypeId, backgroundTaskId, createdDate, unreadCount }`
  tới từng người nhận; `backgroundTaskId` như cột cùng tên (chỉ dòng của Admin), để FE hiện link chi tiết ngay không cần gọi lại REST.

## Câu theo vai trò — `NotificationTextBuilder`

Admin / SuperAdmin hệ thống và Leader của cặp nhận **câu quản lý**; Data / QA nhận **câu nghiệp vụ**, không số liệu kỹ thuật. Câu chữ là hằng ở
`NotificationConst`; "cặp" = "Dự án · Loại văn bản".

| Type | Leader / Admin | Data / QA |
|---|---|---|
| `IMPORT_DONE` | "Import xong" — "cặp. Người chạy: X" | "Đã cập nhật xong dữ liệu" — "cặp. Bạn có thể nhập liệu tiếp." |
| `IMPORT_FAILED` | "Import không thành công" — "cặp. lý do. Dữ liệu chưa thay đổi" | "Dự án đã mở lại nhập liệu" — "cặp. Bạn có thể nhập liệu tiếp." |
| `EXPORT_DONE` | "Xuất dữ liệu xong" — "cặp. Mở màn Nhập / Xuất để lấy kết quả" | không nhận (không xuất) |
| `EXPORT_FAILED` | "Xuất dữ liệu không thành công" — "cặp. lý do" | không nhận |
| `QA_RETURNED` | "n văn bản bị QA trả lại" — "cặp" (n = số văn bản khác nhau trong payload) | như cột trái |
| `QA_RETURNED_DAILY` | "QA trả lại trong ngày" — "n văn bản ở m dự án: A (x), B (y)" | không nhận |

Thêm Type mới: hằng câu ở `NotificationConst` + một nhánh trong `NotificationTextBuilder.Build`; Type chưa có nhánh ném lỗi (bị nuốt thành log).

## Gom tin

Áp cho `GROUPED_TYPES` = `QA_RETURNED`, `TICKET_ASSIGNED`, `TICKET_REVOKED`, `TICKET_TRANSFERRED`; `IMPORT_*` / `EXPORT_*` không gom. Có dòng
**chưa đọc** cùng người + Type + cặp tạo trong **10 phút** (`GROUP_WINDOW_MINUTES`) → cập nhật dòng đó (`Regroup`): `GroupCount + 1`, gộp id
văn bản (bỏ trùng, giữ 200 mới nhất), dựng lại câu, `CreatedDate = now`. Dòng đã đọc hoặc cũ hơn 10 phút → thêm dòng mới.

## Nguồn phát đợt này

| Nguồn | Luật |
|---|---|
| Kết thúc tác vụ nền (`BackgroundTaskJob`) | Sau lần lưu cuối, tác vụ đã chốt và còn handler → báo **người tạo** + thành viên cặp có vai trò trong `NotifiedMemberRoles` bằng Type handler khai (`SucceededNotificationType` / `FailedNotificationType`). `SUBMISSION_IMPORT` = `IMPORT_DONE` / `IMPORT_FAILED`, thêm Data + QA của cặp (cả xong lẫn lỗi; không phát `IMPORT_STARTED`); `SUBMISSION_EXPORT_EXCEL` / `SUBMISSION_EXPORT_SHEET` = `EXPORT_DONE` / `EXPORT_FAILED`, chỉ người tạo, không gom tin; `DEV_DELAY` = Type import, chỉ người tạo. Lỗi → thêm `IncludeAdmins` (mỗi Admin một dòng có `BackgroundTaskId`). Hẹn thử lại, watchdog chốt Lỗi, Kind không còn handler: không báo |
| `notification-qa-returned-daily` (`30 17 * * *`, `BackgroundJob:Jobs:QaReturnedDailyNotification`) | Đếm văn bản **khác nhau** có lượt QA Không đạt (`SubmissionQaLog.NewStatusQa = QA_FAILED`) trong ngày, theo dự án; văn bản / dự án đã xoá không tính. Mỗi Leader đang hoạt động một dòng `QA_RETURNED_DAILY` gồm các dự án mình được phân, xếp số giảm dần. Ngày trống không gửi; Admin / SuperAdmin không nhận kể cả khi là Leader dự án |

Dọn: gộp vào `background-task-cleanup` (02:00) — xoá cứng dòng có `CreatedDate` quá **30 ngày** (`RETENTION_DAYS`), đã đọc hay chưa.

## API

Controller `core/notification`, mọi người **đã đăng nhập**, không key quyền; chỉ thao tác trên dòng của chính mình. Dòng của người khác hoặc
không tồn tại → `214` "Thông báo không tồn tại".

| Endpoint (`api/v1/core/notification/...`) | Việc |
|---|---|
| `GET my/paging` | Lọc `isRead`, `type`, `types` (nhiều Type một lần, FE lọc theo nhóm; gửi cùng `type` thì thoả cả hai), `projectId`, `fromDate` / `toDate` (trọn ngày cuối); mới nhất trước; kèm `projectName`, `documentTypeName`, `backgroundTaskId`, `groupCount` |
| `GET my/unread-count` | Số chưa đọc |
| `POST {id:int}/read` | Đánh dấu đã đọc (đọc lại giữ `ReadDate` cũ); trả số chưa đọc còn lại |
| `POST my/read-all` | Đọc hết một câu UPDATE; trả `0` |
| `GET {id:int}/returned-submissions` | Chỉ dòng `QA_RETURNED` (khác → `214`). Mỗi văn bản trong payload lấy lượt QA Không đạt **mới nhất**: `fileName`, `box`, `profileRange`, `reason`, `fieldNames`, `returnedDate`; văn bản đã xoá bỏ qua |
| `POST dev-notify` | Chỉ Development (`[DevelopmentOnly]`, [36](36-tac-vu-nen.md#kind-kiểm-thử-dev_delay)): nhận thẳng `NotifyRequestDto` rồi gọi `NotifyAsync` |

Sau `read` / `read-all` đẩy SignalR `NotificationRead` `{ unreadCount }` tới mọi kết nối của chính người đó để các tab khác đồng bộ.

Lưu ý: Data / QA mở chi tiết tác vụ nền từ thông báo nhận **403** (thiếu `Function.Core.BackgroundTask.View`), không phải 404 — dòng của họ vốn
không có `backgroundTaskId`. Đừng cấp quyền xem tác vụ nền cho Data / QA để chữa; FE chỉ hiện nút chi tiết khi có `backgroundTaskId`.

## Kiểm thử trên máy dev

- Kích tay job: `POST /hangfire/recurring/trigger` (`jobs[]=notification-qa-returned-daily`), như [36](36-tac-vu-nen.md#kiểm-thử-trên-máy-dev).
- Tác vụ lỗi không cần chờ đủ 3 lượt thử lại: `dev-delay` với `failTimes` lớn, khi Đang thử lại thì SQL đặt `Attempt = MaxAttempts`.
- Giả lỗi ghi: `sp_rename` bảng vài giây; log ghi `| ERROR | … NotificationService | NotifyAsync`. Trên DB dev chung nhớ trả tên ngay.

Lưu ý: kích tay job tổng hợp trên DB dev chung gửi cả cho Leader thật nếu dự án thật có văn bản bị QA trả hôm nay; dọn theo `CreatedDate` từ
lúc bắt đầu test.

## Chưa làm

Phát từ các nguồn khác — QA trả lại từng văn bản, hạn dự án, phiếu,
nghiệm thu, thành viên (Task 94) — và màn FE thông báo (Task 95).

> **Tiếp:** [README.md](README.md) — mục lục nghiệp vụ.
