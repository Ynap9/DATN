# Core — thông báo theo vai trò (UserNotification)

> Cập nhật 2026-12-12. Thông báo trong ứng dụng cho từng người: một dòng `core.UserNotification` mỗi người nhận, câu dựng theo vai trò,
> gom tin dồn dập, tổng hợp QA trả lại 17:30 cho Leader, API "của tôi" và SignalR. Phát từ kết thúc [tác vụ nền](36-tac-vu-nen.md), job tổng hợp
> và các điểm nghiệp vụ (QA trả lại, nghiệm thu, hạn dự án, import bắt đầu, phiếu, thành viên — mục "Nguồn phát").

## Bảng `core.UserNotification`

Migration `Add_UserNotification`. Entity khuôn như `BackgroundTask` (setter private, tạo qua `Create`), không xoá mềm (job dọn xoá cứng).
Index `(UserId, IsRead, CreatedDate)` phục vụ đếm chưa đọc và danh sách.

| Cột | Ý nghĩa |
|---|---|
| `UserId` | Người nhận; mỗi người nhận một dòng |
| `Type` (≤ 50) | `NotificationConst.TYPE_*` (22 Type, đều đã có nguồn phát) |
| `Title` (≤ 200), `Body` (≤ 1000) | Câu đã dựng sẵn theo vai trò người nhận; dài hơn thì cắt |
| `ProjectId`, `DocumentTypeId` | Cặp (có thể null); khoá gom tin |
| `BackgroundTaskId` | Chỉ ghi ở dòng của Admin / SuperAdmin để mở chi tiết kỹ thuật ([36](36-tac-vu-nen.md#api)) |
| `PayloadJson` | `{ "SubmissionIds": [...], "TotalCount": n }` — tối đa 200 id mới nhất; `TotalCount` là số văn bản thật (không bị trần 200), câu "n văn bản" dùng số này |
| `GroupCount` | Số lần tin đã gom vào dòng |
| `IsRead`, `ReadDate`, `CreatedDate` | Giờ Việt Nam; gom tin đẩy `CreatedDate` lên lần gom cuối |

## Phát — `INotificationService.NotifyAsync`

Nghiệp vụ gọi **sau `CommitAsync`** (nghiệp vụ lỗi / rollback thì không phát), với `NotifyRequestDto`: `Type`, cặp, `BackgroundTaskId`, `UserIds`,
`MemberRoles`, `RecipientRole`, `IncludeAdmins`, `ActorUserId`, `ExcludeActor`, `IsManagerTextActorOnly`, `ErrorMessage`, `SubmissionIds`, `ProjectCounts`, `DeadlineType` / `EndedAt` / `DaysLeft`.

- Người nhận = `UserIds` ∪ thành viên **đang hoạt động** của cặp có vai trò trong `MemberRoles` (không truyền loại văn bản thì mọi loại của dự
  án) ∪ mọi Admin / SuperAdmin khi `IncludeAdmins`; bỏ trùng, nên người vừa là người tạo vừa là Admin chỉ có một dòng.
- `ExcludeActor` bỏ `ActorUserId` khỏi người nhận: người tự bấm không nhận tin về việc mình vừa làm (kể cả Admin tự thêm mình làm Leader).
- `NotificationService` mở **DI scope riêng** rồi giao `NotificationWriter` ghi: DbContext / transaction riêng, lỗi ghi không để lại thay đổi dở
  trên DbContext của nghiệp vụ. Mọi lỗi **chỉ ghi log**, không ném ra — nghiệp vụ vẫn thành công.
- Lưu xong đẩy SignalR `NotificationCreated` `{ id, type, title, body, projectId, documentTypeId, backgroundTaskId, createdDate, unreadCount }`
  tới từng người nhận; `backgroundTaskId` như cột cùng tên (chỉ dòng của Admin), để FE hiện link chi tiết ngay không cần gọi lại REST.

## Câu theo vai trò — `NotificationTextBuilder`

Admin / SuperAdmin hệ thống và Leader của cặp nhận **câu quản lý**; Data / QA nhận **câu nghiệp vụ**, không số liệu kỹ thuật. Nơi phát bật
`IsManagerTextActorOnly` (tin import bắt đầu và mọi tin kết quả tác vụ nền, Task 106) thì câu quản lý chỉ cho Admin / SuperAdmin và `ActorUserId`
(người chạy), Leader khác của cặp nhận câu nghiệp vụ; chọn ở `NotificationWriter.ResolveManagerUserIds`. Câu chữ là hằng ở
`NotificationConst`; "cặp" = "Dự án · Loại văn bản" (tin cấp dự án — nghiệm thu, hạn — chỉ có tên dự án). Phiếu và thành viên chọn câu theo
vai trò của người nhận trong cặp (`MemberRole`), không theo cột quản lý / nghiệp vụ: lấy `RecipientRole` nếu nơi phát truyền, không thì tra
thành viên đang hoạt động của cặp.

| Type | Leader / Admin | Data / QA |
|---|---|---|
| `IMPORT_DONE` | "Import xong" — "cặp. Người chạy: X" | "Đã cập nhật xong dữ liệu" — "cặp. Bạn có thể nhập liệu tiếp." |
| `IMPORT_FAILED` | "Import không thành công" — "cặp. lý do. Dữ liệu chưa thay đổi" | "Dự án đã mở lại nhập liệu" — "cặp. Bạn có thể nhập liệu tiếp." |
| `EXPORT_DONE` | "Xuất dữ liệu xong" — "cặp. Mở màn Nhập / Xuất để lấy kết quả" | không nhận (không xuất) |
| `EXPORT_FAILED` | "Xuất dữ liệu không thành công" — "cặp. lý do" | không nhận |
| `QA_RETURNED` | "n văn bản bị QA trả lại" — "cặp" (n = số văn bản khác nhau trong payload) | như cột trái |
| `QA_RETURNED_DAILY` | "QA trả lại trong ngày" — "n văn bản ở m dự án: A (x), B (y)" | không nhận |
| `IMPORT_STARTED` | "Import đang chạy" — "cặp. Người chạy: X" | "Dự án đang cập nhật dữ liệu" — "cặp. Tạm dừng sửa văn bản cho tới khi xong." |
| `PROJECT_DEADLINE` | "Dự án sắp hết hạn" — "dự án. Còn n ngày, kết thúc dd/MM/yyyy"; "Dự án đã hết hạn" / "Dự án đang nghiệm thu đã quá hạn" — "dự án. Đã kết thúc dd/MM/yyyy" | không nhận |
| `ACCEPTANCE_STARTED` | "Dự án vào nghiệm thu" — "dự án. Người thực hiện: X" (tự vào: "Tự động") | không nhận |
| `ACCEPTANCE_REOPENED` | "Dự án được mở lại nghiệm thu" — "dự án. Người thực hiện: X" | không nhận |
| `ACCEPTANCE_DONE` | "Dự án đã hoàn tất nghiệm thu" — "dự án. Người thực hiện: X" | không nhận |
| `TICKET_ASSIGNED` | — | Data "n văn bản mới được giao nhập liệu"; QA "n văn bản mới chờ bạn chấm", n = 0 thì "Bạn được giao phụ trách QA" — body "cặp" |
| `QA_SAMPLE_READY` | — | QA "Phiếu nhập liệu sẵn sàng bốc mẫu" (vòng sau: "Phiếu đã rà lại, mẫu mới sẵn sàng") — "cặp. Người nhập: X, m văn bản" |
| `QA_SAMPLE_CONCLUDED` | Leader: như cột phải kèm "Người nhập: X" | Chỉ khi trượt: "Phiếu nhập liệu bị trả cả phiếu" — "cặp. f/n mẫu sai, rà lại m văn bản", `SubmissionIds` = mẫu sai |
| `TICKET_REVOKED` | — | Data "n văn bản đã được rút khỏi phiếu của bạn"; QA "n văn bản đã được rút khỏi phần bạn chấm" |
| `TICKET_TRANSFERRED` | — | Data "n văn bản được chuyển cho bạn"; QA "n văn bản được chuyển sang phần bạn chấm" |
| `MEMBER_ADDED` | Leader "Bạn được thêm làm Leader" — "cặp" | Data "Bạn được thêm vào dự án nhập liệu"; QA "Bạn được thêm vào dự án chấm QA" |
| `MEMBER_REMOVED` | "Bạn đã được gỡ khỏi dự án" — "cặp" | như cột trái |
| `PACKAGE_VERIFY_DONE` / `PACKAGE_BUILD_DONE` | "Kiểm phiên đóng gói xong" / "Dựng gói TT05 xong" — "Mở màn Kiểm tra & đóng gói để xem kết quả" (không có cặp) | không nhận (chỉ Admin đóng gói) |
| `PACKAGE_VERIFY_FAILED` / `PACKAGE_BUILD_FAILED` | "Kiểm phiên đóng gói không thành công" / "Dựng gói TT05 không thành công" — "lý do" | không nhận |
| `PROJECT_STORAGE_RELEASE_DONE` / `_FAILED` | "Giải phóng kho xong" — "Dự án. File gốc của văn bản đã ký đã xoá, dự án chuyển Lưu trữ" / "Giải phóng kho không thành công" — "Dự án. lý do" ([45](45-giai-phong-kho-luu-tru.md)) | không nhận (chỉ Admin chạy) |

Thêm Type mới: hằng câu ở `NotificationConst` + một nhánh trong `NotificationTextBuilder.Build`; Type chưa có nhánh ném lỗi (bị nuốt thành log).

## Gom tin

Áp cho `GROUPED_TYPES` = `QA_RETURNED`, `QA_SAMPLE_READY`, `TICKET_ASSIGNED`, `TICKET_REVOKED`, `TICKET_TRANSFERRED`; `IMPORT_*` / `EXPORT_*` không gom. Có dòng
**chưa đọc** cùng người + Type + cặp tạo trong **10 phút** (`GROUP_WINDOW_MINUTES`) → cập nhật dòng đó (`Regroup`): `GroupCount + 1`, gộp id
văn bản (bỏ trùng, giữ 200 mới nhất), `TotalCount` cộng thêm số id **chưa có** trong danh sách cũ, dựng lại câu, `CreatedDate = now`. Dòng đã
đọc hoặc cũ hơn 10 phút → thêm dòng mới. Ví dụ giao 3 rồi 2 văn bản trong 10 phút → một dòng "5 văn bản…", `GroupCount` 2.

## Nguồn phát

| Nguồn | Luật |
|---|---|
| Kết thúc tác vụ nền (`BackgroundTaskJob`) | Sau lần lưu cuối, tác vụ đã chốt và còn handler → báo **người tạo** + thành viên cặp có vai trò trong `NotifiedMemberRoles` bằng Type handler khai (`SucceededNotificationType` / `FailedNotificationType`). `SUBMISSION_IMPORT` = `IMPORT_DONE` / `IMPORT_FAILED`, thêm mọi thành viên cặp (Leader, Data, QA) và mọi Admin cả khi xong (`NotifiesAdminsOnSuccess`, Task 106); `IMPORT_STARTED` phát lúc bắt đầu, xem dòng dưới; `SUBMISSION_EXPORT_EXCEL` / `SUBMISSION_EXPORT_SHEET` = `EXPORT_DONE` / `EXPORT_FAILED`, chỉ người tạo, không gom tin; `PACKAGE_VERIFY` / `PACKAGE_BUILD` = `PACKAGE_*_DONE` / `PACKAGE_*_FAILED`, chỉ người tạo (không cặp, không gom tin); `DEV_DELAY` = Type import, chỉ người tạo. Lỗi → thêm `IncludeAdmins` (mỗi Admin một dòng có `BackgroundTaskId`). Luôn bật `IsManagerTextActorOnly`: câu quản lý chỉ người tạo + Admin (xuất không tách câu nên không đổi). Dựng yêu cầu ở `BackgroundTaskService.BuildFinishedNotifyRequest`. Watchdog chốt Lỗi báo y như vậy ([36](36-tac-vu-nen.md#watchdog-và-dọn)); hẹn thử lại, Kind không còn handler: không báo |
| `notification-qa-returned-daily` (`30 17 * * *`, `BackgroundJob:Jobs:QaReturnedDailyNotification`) | Đếm văn bản **khác nhau** có lượt QA Không đạt (`SubmissionQaLog.NewStatusQa = QA_FAILED`) trong ngày, theo dự án; văn bản / dự án đã xoá không tính. Mỗi Leader đang hoạt động một dòng `QA_RETURNED_DAILY` gồm các dự án mình được phân, xếp số giảm dần. Ngày trống không gửi; Admin / SuperAdmin không nhận kể cả khi là Leader dự án |
| Phiếu chấm mẫu chờ bốc / bốc lại vòng sau / đổi QA ([18](18-qa-cham-mau.md)) | `QA_SAMPLE_READY` cho QA của phiếu, `ExcludeActor`, sau commit |
| Phiếu chấm mẫu chốt (`ReviewQa`) | Chỉ khi trượt: `QA_SAMPLE_CONCLUDED` cho người nhập + Leader của cặp, không gom; đạt không gửi tin |
| QA chấm Không đạt (`SubmissionService.ReviewQa`) | `QA_RETURNED` cho Data đang giữ văn bản, `ExcludeActor`. Người giữ đọc **trước** khi lượt trả thứ 3 nhả văn bản về pool; văn bản không có người giữ thì không phát |
| Tự vào nghiệm thu (`Check` dự án không QA, `ReviewQa` Đạt, `Delete`) | `ACCEPTANCE_STARTED` cho Leader dự án + Admin, **không** gửi `ActorUserId` → câu "Tự động", Leader / Admin vừa bấm vẫn nhận, Data / QA vừa bấm thì không |
| Nghiệm thu bằng tay (`ProjectService` Start / Finish / Reopen) | `ACCEPTANCE_STARTED` / `ACCEPTANCE_DONE` / `ACCEPTANCE_REOPENED` cho Leader dự án + Admin, `ExcludeActor`. `ExpireAcceptance` không phát (đã có `PROJECT_DEADLINE`) |
| Import bắt đầu chạy (`SubmissionImportBackgroundTaskHandler.OnRunningChangedAsync`) | `IMPORT_STARTED` khi tác vụ chuyển Đang chạy ở lượt đầu (`Attempt == 0`; lượt thử lại không phát) cho thành viên cặp mọi vai trò + Admin; actor = người tạo, `ExcludeActor`, `IsManagerTextActorOnly` (Leader khác nhận câu nghiệp vụ); dựng ở `BuildStartedNotifyRequest` |
| Job hạn dự án (`ProjectDeadlineJob`, [15](15-han-du-an.md)) | `PROJECT_DEADLINE` cho Leader dự án + Admin theo mốc `ClassifyDeadlineMilestone`; chạy **trước** nhánh mail nên không phụ thuộc công tắc mail; dự án đã có tin trong ngày thì bỏ qua (`GetNotifiedProjectIdsAsync`) |
| Phiếu (`AssignmentService`, [23](23-chia-phieu.md), [26](26-thu-hoi-chuyen-phieu.md)) | `TICKET_*` cho đúng một người mỗi tin, `ExcludeActor`; số văn bản là văn bản đổi thật. Chia hàng loạt: mỗi người một tin số của chính họ. Chuyển: người nhận `TRANSFERRED`, người mất `REVOKED`. Thu hồi / chuyển truyền `RecipientRole` theo vai trò phiếu (nhập liệu Data, phụ trách QA cả hai bên QA), nên QA đang tắt vẫn nhận câu của QA. Thu hồi / chuyển phụ trách QA không rút văn bản nào thì không phát |
| Thành viên (`ProjectMemberService`, [21](21-thanh-vien-du-an.md)) | `MEMBER_ADDED` cho từng người vừa thêm (mọi đường thêm đi qua `SaveAddedAsync`; người bị bỏ qua không nhận), `MEMBER_REMOVED` cho người bị gỡ; `ExcludeActor`. Đổi vai trò người dùng tự gỡ cũng phát `MEMBER_REMOVED` từng cặp sau commit (`UserService`), xoá người dùng không phát. Sửa giá / bật tắt không phát |

Lưu ý: người nhận dựng lúc phát, nên Data đã bị gỡ khỏi dự án vẫn nhận `QA_RETURNED` của văn bản mình còn giữ, còn Leader đã gỡ không nhận
tin nghiệm thu (lọc thành viên đang hoạt động). Đừng lọc thêm người giữ theo tư cách thành viên — văn bản vẫn đứng tên họ.

Lưu ý: tin nghiệm thu chỉ gửi Leader + Admin vì nghiệm thu chỉ khoá import (Data / QA vẫn nhập liệu và chấm) và tin dẫn tới màn Báo cáo
tiến độ mà Data / QA không vào được. Đừng thêm lại Data / QA vào người nhận; tin cũ đã phát cho họ trong DB để nguyên.

Dọn: gộp vào `background-task-cleanup` (02:00) — xoá cứng dòng có `CreatedDate` quá **30 ngày** (`RETENTION_DAYS`), đã đọc hay chưa.

## API

Controller `core/notification`, mọi người **đã đăng nhập**, không key quyền; chỉ thao tác trên dòng của chính mình. Dòng của người khác hoặc
không tồn tại → `214` "Thông báo không tồn tại".

| Endpoint (`api/v1/core/notification/...`) | Việc |
|---|---|
| `GET my/paging` | Lọc `isRead`, `type`, `types` (nhiều Type một lần, FE lọc theo nhóm; gửi cùng `type` thì thoả cả hai), `projectId`, `fromDate` / `toDate` (trọn ngày cuối); mới nhất trước; kèm `projectName`, `documentTypeName`, `backgroundTaskId`, `groupCount`, `isPassed` (chỉ `QA_SAMPLE_CONCLUDED`: đọc lại từ tiêu đề, `false` = trượt, `true` chỉ còn ở tin đạt đã lưu trước khi ngừng gửi; Type khác `null`; sự kiện SignalR `NotificationCreated` cũng có, tin mới luôn `false`) |
| `GET my/unread-count` | Số chưa đọc |
| `POST {id:int}/read` | Đánh dấu đã đọc (đọc lại giữ `ReadDate` cũ); trả số chưa đọc còn lại |
| `POST my/read-all` | Đọc hết một câu UPDATE; trả số chưa đọc còn lại (đếm lại sau UPDATE). FE gọi khi mở chuông |
| `GET {id:int}/returned-submissions` | Dòng `QA_RETURNED` hoặc `QA_SAMPLE_CONCLUDED` có `SubmissionIds` (trượt); khác → `214`. Mỗi văn bản trong payload lấy lượt QA Không đạt **mới nhất**: `fileName`, `box`, `profileRange`, `reason`, `fieldNames`, `returnedDate`; văn bản đã xoá bỏ qua |
| `POST dev-notify` | Chỉ Development (`[DevelopmentOnly]`, [36](36-tac-vu-nen.md#kind-kiểm-thử-dev_delay)): nhận thẳng `NotifyRequestDto` rồi gọi `NotifyAsync` |

Người nhận không có vai Admin / SuperAdmin **không thấy** tin gắn dự án Lưu trữ ([45](45-giai-phong-kho-luu-tru.md)): ẩn ở danh sách,
số chưa đọc và đọc theo id (`214`), qua `NotificationScopeExtension.VisibleToReceiver`.

Sau `read` / `read-all` đẩy SignalR `NotificationRead` `{ unreadCount }` tới mọi kết nối của chính người đó để các tab khác đồng bộ.

Lưu ý: Data / QA mở chi tiết tác vụ nền từ thông báo nhận **403** (thiếu `Function.Core.BackgroundTask.View`), không phải 404 — dòng của họ vốn
không có `backgroundTaskId`. Đừng cấp quyền xem tác vụ nền cho Data / QA để chữa; FE chỉ hiện nút chi tiết khi có `backgroundTaskId`.

## Đã kiểm thực tế

API thật trên DB dev chung ngày 2026-12-04, dữ liệu ZZTEST101 đã dọn về 0, đếm dòng `core.UserNotification` theo dự án tạm: 9 / 9 đạt.

| Ca | Thao tác | Kết quả |
|---|---|---|
| Bấm tay | Admin Start, Reopen, rồi Start + Finish (ép) | Mỗi lần Leader + 2 Admin khác nhận câu quản lý kèm "Người thực hiện"; Data, QA, người bấm không có dòng |
| Tự vào | QA chấm Đạt văn bản cuối của dự án có QA | Dự án `ACCEPTING`; Leader + cả 3 Admin nhận "Tự động"; Data, QA không nhận |
| QA đang tắt | Tắt QA rồi thu hồi phụ trách hộp 2 văn bản | QA nhận "2 văn bản đã được rút khỏi phần bạn chấm" |
| QA đang tắt | Tắt QA rồi chuyển phụ trách sang QA khác | Người nhận "2 văn bản được chuyển sang phần bạn chấm", người bị lấy câu rút của QA |

Kiểm bù chạy thật ngày 2026-12-04 (Task 99, DB dev chung, `ZZTEST99` đã dọn, file Sheet đã xoá khỏi Drive; ca hạn dự án chạy trên LocalDB riêng `ZZTEST99B4` đã drop) — **25/25 đạt**:

| Ca | Kết quả |
|---|---|
| QA trả lại | Hai lần trả trong 10 phút → Data đang giữ một dòng gom "2 văn bản bị QA trả lại", `GroupCount` 2; QA bấm và Leader không nhận; chuông → "Xem văn bản" mở popup đúng 2 văn bản kèm lý do, trường sai; lần trả thứ 3 (văn bản về pool) Data vẫn nhận |
| Phiếu | Giao Data / QA, thu hồi, chuyển cả hai vai trò: đúng người, đúng số văn bản đổi thật, người mất nhận câu "rút", Leader bấm mọi lượt không có tin |
| Thành viên | Leader thêm rồi gỡ Data: người đó nhận "Bạn được thêm vào dự án nhập liệu" / "Bạn đã được gỡ khỏi dự án" |
| Hạn dự án | Tắt mail: 3 mốc (còn 3 ngày, vừa hết hạn, nghiệm thu quá hạn) Leader + mọi Admin nhận đúng câu, Data không; ngoài mốc không phát; chạy lại cùng ngày không thêm tin |
| Import Google qua job (luật trước Task 106) | Bắt đầu: Data / QA câu nghiệp vụ, Admin "Import đang chạy", Leader chạy không nhận; xong: Leader + Data / QA, Admin không; lỗi: Leader + Admin kèm lý do, Data / QA "Dự án đã mở lại nhập liệu", chỉ dòng Admin có `BackgroundTaskId` |

Task 106 ngày 2026-12-04 (LocalDB riêng, import Excel thật lên MinIO thật, Leader A chạy, cặp có Leader B / Data / QA, Admin thường + SuperAdmin; dữ liệu và file đã dọn) — **8/8 đạt**, cùng 6 unit test `NotificationRecipientTests`:

| Ca | Kết quả |
|---|---|
| K5 bắt đầu | Leader A không nhận; Leader B, Data, QA "Dự án đang cập nhật dữ liệu"; hai Admin "Import đang chạy" |
| K3 xong | Leader A + hai Admin "Import xong"; Leader B, Data, QA "Đã cập nhật xong dữ liệu"; `BackgroundTaskId` chỉ dòng Admin |
| K4 lỗi (file thiếu cột Pdf) | Leader A + hai Admin "Import không thành công" kèm lý do; Leader B, Data, QA "Dự án đã mở lại nhập liệu", không lý do |
| K6 Admin thường chạy | Người chạy không nhận tin bắt đầu, nhận "Import xong"; Leader A, B nhận câu nghiệp vụ |
| K7 xuất Excel xong | Chỉ Leader A (người tạo) "Xuất dữ liệu xong", Admin không nhận như cũ; ca xuất lỗi chỉ kiểm bằng unit test |

## Kiểm thử trên máy dev

- Kích tay job: `POST /hangfire/recurring/trigger` (`jobs[]=notification-qa-returned-daily`), như [36](36-tac-vu-nen.md#kiểm-thử-trên-máy-dev).
- Tác vụ lỗi không cần chờ đủ 3 lượt thử lại: `dev-delay` với `failTimes` lớn, khi Đang thử lại thì SQL đặt `Attempt = MaxAttempts`.
- Giả lỗi ghi: `sp_rename` bảng vài giây; log ghi `| ERROR | … NotificationService | NotifyAsync`. Trên DB dev chung nhớ trả tên ngay.

Lưu ý: kích tay job tổng hợp trên DB dev chung gửi cả cho Leader thật nếu dự án thật có văn bản bị QA trả hôm nay; dọn theo `CreatedDate` từ
lúc bắt đầu test. Kích tay `deadline-check/run` cũng quét mọi dự án thật: xem trước dự án nào rơi vào mốc hôm nay, và thêm tạm dòng
`ProjectConfig` `DeadlineMailEnabled = false` để không gửi mail thật.

Lưu ý: queue `import` trên DB dev chung có cả server Hangfire của máy đồng đội; job bị máy khác nhận thì chạy bằng code của họ (Task 99 gặp
lỗi "sự cố hệ thống" như vậy). Đọc `ServerId` ở trạng thái `Processing` trong `hangfire.State` trước khi kết luận, lệch máy thì chạy lại.

> **Tiếp:** [38-kiem-tron-luong-demo.md](38-kiem-tron-luong-demo.md) — kết quả kiểm trọn luồng 4 vai trò trên DB demo.

Đã kiểm 2026-12-13 trên DB demo: mở chuông đánh dấu đã đọc một lần, nút Đánh dấu đã đọc và trang Thông báo đều đọc hết, tin realtime đến khi chuông mở không bị đọc ngầm.
