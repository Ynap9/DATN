# Core — khung tác vụ nền (BackgroundTask)

> Cập nhật 2026-12-10. Khung chung cho việc chạy lâu (import, xuất, đóng gói…): một bảng `core.BackgroundTask` theo dõi trạng thái,
> một job Hangfire chung chọn handler theo `Kind`, thử lại lỗi tạm thời, báo tiến độ qua SignalR, watchdog và job dọn. Task 90 chỉ dựng khung
> + Kind kiểm thử `DEV_DELAY`; Task 92 chuyển import hồ sơ sang khung (Kind `SUBMISSION_IMPORT`, [11](11-ho-so-import.md#import-chạy-nền-google-sheet--excel)),
> Task 93 chuyển xuất (`SUBMISSION_EXPORT_EXCEL`, `SUBMISSION_EXPORT_SHEET`, [14](14-ho-so-xoa-xuat.md#xuất-excel-chạy-nền), [29](29-xuat-google-sheet.md)); OCR cả dự án `AI_OCR_PROJECT` (queue `ai-ocr`, `DocumentTypeId` null, [44](44-ai-ocr-ca-du-an.md)); Task 142A chuyển kiểm phiên / dựng gói TT05 (`PACKAGE_VERIFY` / `PACKAGE_BUILD`, queue `default`, không gắn dự án, khoá `PACKAGE_SESSION:{id}`, [32](32-dong-goi-phien-kiem.md#tác-vụ-nền-kiểm-phiên), [33](33-dong-goi-dung-goi.md#luồng)); giải phóng kho `PROJECT_STORAGE_RELEASE` (queue `default`, khoá `PROJECT_STORAGE_RELEASE:{projectId}`, [45](45-giai-phong-kho-luu-tru.md)).

## Bảng `core.BackgroundTask`

Migration `Add_BackgroundTask`. Entity khuôn như `AuditLog` (setter private, tạo qua `Create`), không xoá mềm (job dọn xoá cứng).

| Cột | Ý nghĩa |
|---|---|
| `Kind` (≤ 50) | Loại tác vụ, cũng là key DI của handler |
| `Status` | `0` Chờ · `1` Đang chạy · `2` Đang thử lại · `3` Thành công · `4` Lỗi (`BackgroundTaskConst.STATUS_*`) |
| `ProjectId`, `DocumentTypeId` | Cặp tác vụ thuộc về (có thể null); quyết định phạm vi xem |
| `CreatedByUserId`, `RequestId` | Unique `(CreatedByUserId, RequestId)`: gửi lại cùng `requestId` trả tác vụ cũ |
| `ExclusiveKey` | Unique có lọc `IS NOT NULL`: cặp chỉ được một tác vụ cùng khoá đang chạy; về `null` khi Thành công / Lỗi |
| `Attempt`, `MaxAttempts` | Số lần **thử lại** đã dùng / tối đa (`MAX_ATTEMPTS = 3`, tổng tối đa 4 lần chạy) |
| `Progress`, `ProgressText` | 0–100 và câu mô tả (cắt 500 ký tự) |
| `ParametersJson`, `ResultJson` | Tham số handler đọc; kết quả handler trả (serialize JSON) |
| `ErrorMessage`, `ErrorDetail` | Câu cho người dùng; exception đầy đủ (chỉ Admin xem) |
| `HangfireJobId` | Job Hangfire của lần chạy gần nhất |
| `CreatedDate`, `StartedDate`, `HeartbeatDate`, `FinishedDate` | Giờ Việt Nam; `HeartbeatDate` là nhịp sống |

## Tạo tác vụ — `IBackgroundTaskService.EnqueueAsync`

`EnqueueAsync(kind, projectId, documentTypeId, requestId, parameters, exclusiveKey)` trả id tác vụ. Service nghiệp vụ gọi hàm này sau khi tự kiểm
quyền / dữ liệu của mình.

1. Lấy handler theo `Kind` (keyed DI) để biết queue; không có server Hangfire nghe queue → `211`.
2. Thêm dòng Chờ (`TryAddAsync`). Trùng unique index (kể cả hai request song song):
   - cùng `requestId` của cùng người → trả **id cũ**, không tạo job mới;
   - trùng `ExclusiveKey` → `212`, câu ghép id tác vụ đang giữ khoá: "Cặp đang có tác vụ chạy (tác vụ #id)" (`ApiResponse` lỗi không có `data`).
3. Đưa `BackgroundTaskJob.ExecuteAsync(taskId)` vào queue (tham số duy nhất là id). Không đưa được → chốt Lỗi ngay (nhả khoá) rồi `211`.

## Chạy — `BackgroundTaskJob`

- Một job chung cho mọi Kind. Đọc tác vụ; đã bị dọn hoặc đã chốt (watchdog chuyển Lỗi) thì bỏ lần chạy.
- Chuyển Đang chạy, rồi gọi `IBackgroundTaskHandler.ExecuteAsync(task, progress)` trong **DI scope riêng**: handler lỗi giữa chừng không để
  lại thay đổi dở trên `DbContext` dùng để ghi trạng thái tác vụ.
- Job **tự bắt mọi lỗi** và ghi vào dòng tác vụ, không ném ra Hangfire nên Hangfire không tự thử lại. Đây là cách thay `[AutomaticRetry(Attempts = 0)]`
  vì tầng applications không tham chiếu Hangfire.
- Gọi `OnRunningChangedAsync(task, true)` của handler khi bắt đầu mỗi lần chạy và `(task, false)` khi chốt Thành công / Lỗi (hẹn thử lại không
  gọi); lỗi trong hook chỉ log. Import dùng hook này để đẩy `PairImportChanged`.
- Sau lần lưu cuối, tác vụ đã chốt Thành công / Lỗi thì báo người tạo + thành viên cặp có vai trò trong `NotifiedMemberRoles` (lỗi, hoặc cả Thành công khi handler khai `NotifiesAdminsOnSuccess`: thêm mọi Admin; câu quản lý chỉ người tạo + Admin)
  qua `INotificationService.NotifyAsync` ([37](37-thong-bao.md#nguồn-phát)); ghi thông báo lỗi chỉ log, không đổi trạng thái tác vụ.

| Kết quả | Trạng thái | `ErrorMessage` |
|---|---|---|
| Handler trả về | Thành công, `Progress = 100`, `ResultJson` (handler `SucceedsInOwnTransaction`: job chỉ đọc lại dòng, xem mục dưới) | — |
| Lỗi tạm thời, còn lượt | Đang thử lại, `Attempt + 1`, hẹn chạy lại sau **30 giây / 2 phút / 5 phút** (`RETRY_DELAY_SECONDS`, `IBackgroundJobExternal.Schedule`) | — (`ErrorDetail` giữ lỗi lần trước) |
| Lỗi tạm thời, hết lượt | Lỗi | `TransientErrorMessages.RetryExhausted` "Hệ thống đang bận, đã thử lại nhiều lần…" |
| `UserFriendlyException` | Lỗi | Câu của lỗi nghiệp vụ đó |
| Lỗi khác | Lỗi | `FAILED_MESSAGE` "Tác vụ lỗi do sự cố hệ thống, vui lòng chạy lại" |

**Lỗi tạm thời** (`TransientErrorCodes.IsTransient`, dò cả chuỗi `InnerException`): SQL deadlock `1205`, lock timeout `1222`, HTTP `429` hoặc `≥ 500`
(`HttpRequestException.StatusCode`, `GoogleApiException.HttpStatusCode`), `HttpRequestException` không có mã HTTP (mất mạng, DNS), `TimeoutException`.
`sh.be.shared` không tham chiếu SqlClient / Google nên hai kiểu đó đọc theo tên kiểu + reflection. Nơi đổi lỗi kỹ thuật thành câu nghiệp vụ mà vẫn
muốn khung thử lại thì gắn lỗi gốc làm inner: `new UserFriendlyException(code, ex)` (ví dụ `GoogleSheetReaderExternal` → `203`).

### Chốt Thành công cùng transaction của handler

Handler ghi dữ liệu trong transaction riêng (DbContext khác dòng tác vụ) khai `SucceedsInOwnTransaction = true` và gọi
`IBackgroundTaskService.SucceedInTransactionAsync(taskId, result)` ngay trước Commit, **cùng DI scope** với service ghi dữ liệu. Hàm chạy một câu
UPDATE (`TrySucceedRunningAsync`) đặt Thành công / 100 / `ResultJson` / nhả `ExclusiveKey` `WHERE Id AND Status = Đang chạy`; 0 dòng (watchdog
đã chốt Lỗi) → `215` "Tác vụ đã bị chốt" để handler Rollback. Job thấy cờ thì `ReloadAsync` dòng thay vì gọi `Succeed`, nên không ghi đè.
Job nhận `215` (lần chạy còn sống sau khi watchdog đã chốt và đã báo) thì chỉ ghi WARN rồi thoát: không chốt lại, giữ `ErrorMessage` của
watchdog, không báo lần hai.

Lưu ý: báo tiến độ phải xong **trước** câu chốt: sau câu UPDATE dòng tác vụ bị khoá tới Commit, `ReportAsync` (DbContext của job) sẽ chờ chính
transaction đang giữ nó. Tiến độ gộp chưa lưu không có timer ghi muộn nên không dính khoá này.

## Tiến độ và SignalR

- Handler gọi `IBackgroundTaskProgress.ReportAsync(percent, text)` (tuần tự, không song song). Mỗi lần gọi cập nhật tiến độ + `HeartbeatDate` trên
  dòng, nhưng **ghi DB tối đa 1 lần / giây** (`PROGRESS_SAVE_INTERVAL_MILLISECONDS`); lần báo dày hơn để lần ghi sau mang theo.
- Sau **mỗi lần lưu** (bắt đầu, tiến độ, hẹn thử lại, xong, lỗi) đẩy sự kiện `BackgroundTaskUpdated` với
  `{ id, kind, status, progress, progressText, projectId, documentTypeId }`, **không** có `ErrorDetail`.
- Người nhận tính một lần lúc bắt đầu chạy: người tạo + Leader đang hoạt động của dự án + mọi Admin / SuperAdmin (gửi người không online là
  no-op). Lỗi đẩy SignalR chỉ ghi log, không làm hỏng tác vụ.
- Phần "báo tác vụ" dùng chung cho job và watchdog nằm ở `IBackgroundTaskService`: `GetUpdatedRecipientUserIdsAsync` (tập người nhận trên),
  `SendUpdatedAsync`, `NotifyRunningChangedAsync` (hook, lỗi chỉ log), `NotifyFinishedAsync` (hook `false` + thông báo Thành công / Lỗi).

## Watchdog và dọn

| Job định kỳ (cron trong `BackgroundJob:Jobs`) | Luật |
|---|---|
| `background-task-watchdog` (`*/5 * * * *`) | Đang chạy có nhịp sống cuối (chưa báo thì lấy `StartedDate`) cũ hơn **10 phút** → Lỗi "Tác vụ bị gián đoạn, vui lòng chạy lại". Chờ quá **30 phút** mà Kind không có handler hoặc không có server nghe queue → Lỗi câu `211`. Cả hai nhả `ExclusiveKey` |
| `background-task-cleanup` (`0 2 * * *`) | Xoá cứng tác vụ Thành công / Lỗi có `FinishedDate` quá **30 ngày**, cùng thông báo quá 30 ngày ([37](37-thong-bao.md#nguồn-phát)). File kết quả do handler tự dọn |

Sau khi lưu, mỗi tác vụ watchdog vừa chốt được báo như job tự chốt: đẩy `BackgroundTaskUpdated`, Kind còn handler thì gọi thêm
`OnRunningChangedAsync(task, false)` (import: `PairImportChanged`, màn đang mở tự nhả khoá) và gửi `FailedNotificationType` cùng tham số như job.
Kind không còn handler chỉ đẩy sự kiện. Báo lỗi ở một tác vụ chỉ ghi log, tác vụ sau vẫn được báo, trạng thái đã lưu không đổi.

Lưu ý: handler chậm, không báo tiến độ quá 10 phút sẽ bị watchdog chốt Lỗi (và báo Lỗi) nhưng vẫn chạy tiếp; khi xong job ghi đè thành
Thành công và báo thêm tin Thành công (handler `SucceedsInOwnTransaction` như import thì ngược lại: chốt nhận `215`, Rollback, tác vụ giữ Lỗi,
chỉ một tin Lỗi). Lần chạy còn sống vẫn có thể đẩy một `BackgroundTaskUpdated` mang trạng thái Đang chạy cũ trước khi thoát. Handler
chạy lâu phải gọi `ReportAsync` đều (dưới 10 phút một lần), đừng nới mốc watchdog để chữa.

Lưu ý: `ReportAsync` lưu nhịp sống tối đa 1 lần / giây; lần báo cách lần lưu trước dưới 1 giây chỉ giữ trên entity, chờ lần sau mang theo.
Nên khoảng im lặng watchdog thấy là giữa hai lần **đã lưu**: import Thêm mới dựng kế hoạch dưới 1 giây nên mốc 60 không được lưu, im lặng là 30 → 90.

Đã đo 2026-12-03 (Task 100) import lớn trên LocalDB cùng máy (i5-10400F 6 nhân, RAM 16 GB, SSD NVMe, BE Release), dự án 10 trường, đọc
`HeartbeatDate` mỗi 0,5 s; mọi lượt Thành công ở lần chạy đầu. Khoảng im lặng dài nhất (tổng thời gian):

| Lượt | Google | Excel (s3rver) |
|---|---|---|
| Thêm mới 20.000 / 50.000 / 100.000 dòng đủ 10 ô | 4,8 / 11,9 / **28,3 s** (6,8 / 15,3 / 33,5 s) | 4,9 / 11,7 / 23,6 s (6,7 / 15,2 / 30,6 s) |
| Ghi đè 1 trường trên 100.000 hồ sơ | 6,4 s, đọc nguồn (11,7 s) | 7,0 s, đọc nguồn (11,8 s) |
| Thêm mới 100.000 chỉ 5 trường, rồi Bổ sung 5 trường còn lại (500.000 ô) | 24,8 s (28,9 s) · 9,8 s, 60 → 90 (18,4 s) | 23,3 s (28,6 s) · 9,6 s (19,5 s) |

Kết luận: dài nhất 28,3 s, dưới 10 % ngưỡng 5 phút (nửa mốc watchdog) nên **không** chia lô bước ghi. Tăng gần tuyến tính (~0,28 s / 1.000
dòng đủ 10 ô). Server thật qua mạng chậm hơn LocalDB nhưng bước ghi là bulk lô 100.000 nên ít lượt đi – về; thêm luật ghi theo từng văn bản
(vòng lặp gọi DB) trong transaction import thì phải đo lại.

Đã kiểm 2026-12-04 (Task 102) trên LocalDB riêng, BE Release, Chrome headless: import Đang chạy mất nhịp và Chờ quá lâu không có server
(19/19) → màn Nhập liệu / QA đang mở tự mất banner, mở Lưu / Đạt; người tạo + Data + QA một tin `IMPORT_FAILED`, Admin có "Xem chi tiết".
Watchdog chốt khi import 100.000 dòng còn chạy thật (8/8): job gặp `215`, giữ câu watchdog, mỗi người một tin, Rollback.

## API

| Endpoint (`api/v1/core/background-task/...`) | Quyền | Việc |
|---|---|---|
| `GET paging` | `Function.Core.BackgroundTask.View` | Lọc `kind`, `status`, `projectId`, `documentTypeId`, `fromDate` / `toDate` (theo ngày tạo, trọn ngày cuối), phân trang; mới nhất trước |
| `GET {id:int}` | như trên | Thêm `parametersJson`, `resultJson`, `hangfireJobId`, `heartbeatDate`, `errorDetail` |
| `POST dev-delay` | như trên | Chỉ có khi chạy Development (mục dưới) |

Hai route đọc (`paging`, `{id}`) trả `title`: tên cho người đọc do `BackgroundTaskDomainService.BuildTitle` dựng từ `Kind` + `ParametersJson` — "Import Google · Thêm mới
/ Bổ sung / Ghi đè", "Import Excel · …", "Xuất Excel", "Xuất Google Sheet", "OCR cả dự án · Ghi đè tất cả / Bỏ qua văn bản đã sửa", "Kiểm phiên đóng gói #id", "Dựng gói TT05 · phiên #id", "Tác vụ kiểm thử"; Kind lạ, JSON hỏng hoặc thiếu nguồn / kiểu thì
`title` = nguyên `Kind`. Sự kiện SignalR không mang `title`.

Quyền seed cho Admin (tự có) và **Leader** (bộ mặc định), **không** cho Data / QA — người tạo tác vụ chỉ là Admin hoặc Leader được phân. Key nằm
thẳng dưới `Menu.Core`. Phạm vi lọc ngay trong query (`IBackgroundTaskQuery`), dùng chung cho danh sách và chi tiết:

- Admin / SuperAdmin: mọi tác vụ, có `errorDetail`.
- Người khác: chỉ tác vụ có `ProjectId` mà mình là Leader đang hoạt động (`ProjectMember`, `IsActive`), kể cả do người khác tạo; `errorDetail = null`.
  Tác vụ không gắn dự án chỉ Admin thấy. Ngoài phạm vi hoặc không tồn tại → `213` "Tác vụ nền không tồn tại".

## Kind kiểm thử `DEV_DELAY`

`DevDelayBackgroundTaskHandler` (queue `default`) chỉ đăng ký khi `IsDevelopment`. Body `POST dev-delay`: `requestId`, `seconds` (1–600),
`failTimes`, tuỳ chọn `projectId`, `documentTypeId`, `exclusiveKey`. `failTimes` lần chạy đầu ném `HttpRequestException` 503 (lỗi tạm thời), sau
đó chạy đủ `seconds` giây, báo tiến độ mỗi giây: `failTimes = 2` → thử lại 2 lần rồi Thành công; `failTimes = 5` → Lỗi sau 3 lần thử lại.

Action gắn `[DevelopmentOnly]`; ngoài Development `DevelopmentOnlyConvention` (`sh.be.api/Attributes`) gỡ hẳn action nên route không tồn tại, Swagger
không hiện.

Lưu ý: ngoài Development gọi `POST dev-delay` nhận HTTP **405**, không phải 404 — mọi POST không khớp route dưới `api/v1/...` đều ra 405 (API
versioning). Đó vẫn là "không có route", đừng thêm action trả 404 để chữa.

## Thêm một Kind mới

1. Hằng `KIND_*` + class `IBackgroundTaskHandler` (`Queue`, `SucceededNotificationType` / `FailedNotificationType` — Type thông báo gửi
   người tạo khi xong / lỗi, [37](37-thong-bao.md#nguồn-phát), `ExecuteAsync`) ở `applications/Module/<M>/Jobs/`; đọc tham số từ
   `ParametersJson`, gọi `ReportAsync` đều, trả object kết quả (hoặc `null`). Tuỳ chọn (mặc định giữ như cũ): `NotifiedMemberRoles`, `NotifiesAdminsOnSuccess`,
   `SucceedsInOwnTransaction`, `OnRunningChangedAsync`.
2. `Program.cs`: `AddKeyedScoped<IBackgroundTaskHandler, XxxHandler>(KIND_XXX)`; thêm hằng `TITLE_*` + nhánh trong `BuildTitle` (thiếu thì hiện mã Kind).
3. Service nghiệp vụ kiểm quyền / dữ liệu rồi gọi `EnqueueAsync`; việc không được chạy song song trên cặp thì truyền `exclusiveKey`.
4. Lỗi nghiệp vụ trong handler ném `UserFriendlyException` (không thử lại); lỗi hạ tầng để nguyên cho khung phân loại.

## Kiểm thử trên máy dev

- Kích tay job định kỳ: `POST /hangfire/recurring/trigger` (form `jobs[]=background-task-watchdog`, header `X-Requested-With: XMLHttpRequest`);
  dashboard không cần đăng nhập khi chạy Development. Watchdog thử bằng cách lùi `HeartbeatDate` bằng SQL; giả "không có server nghe queue"
  bằng cách lùi `LastHeartbeat` dòng server của queue trong `HangFire.Server` quá 90 giây (server tự ghi lại sau khoảng 30 giây).

Lưu ý: DB dev dùng chung: máy đồng đội chạy code cũ cũng nghe queue (`HangFire.Server`, cột `Id` có tên máy) và nhận job của mình — Kind
không có handler bên đó nên tác vụ bị chốt Lỗi `FAILED_MESSAGE` ở tiến độ 0. Khi máy mình đang bận worker, máy kia luôn lấy job chờ. Xem server
đã chạy job trong `HangFire.State` (`Processing`, `ServerId`) trước khi kết luận lỗi code; tốt nhất nhờ tắt server đó khi test.

Lưu ý: `DELETE` / `UPDATE` trên `core.BackgroundTask` bằng `sqlcmd` lỗi `Msg 1934 … QUOTED_IDENTIFIER` vì bảng có filtered index
(`IX_BackgroundTask_ExclusiveKey`). Chạy `sqlcmd` với cờ `-I`; đừng gỡ filter của index để chữa.

## Chưa làm

Kiểm MinIO thật cho xuất Excel là Task 98. Lưu ý: watchdog chốt Lỗi trong lúc lần chạy còn sống (handler không tự chốt trong
transaction) thì lần chạy đó kết thúc vẫn ghi đè trạng thái và báo lần hai; Kind đóng gói tự dừng khi phiên đã bị chốt nên chỉ ghi lại Lỗi.

> **Tiếp:** [README.md](README.md) — mục lục nghiệp vụ.
