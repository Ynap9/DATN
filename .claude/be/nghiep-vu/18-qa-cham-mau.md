# QA — chấm mẫu: cấu hình mẫu, phân QA theo người nhập

> **Phần 18/22** · trước: [17-thong-ke-qa.md](17-thong-ke-qa.md) · mục lục: [README.md](README.md)

QA chấm 100% văn bản thì tốn người. Dự án bật **chấm mẫu** thì mỗi người nhập có một QA phụ trách; QA chỉ chấm một mẫu (% văn bản) của
phiếu nhập liệu, mẫu đạt ngưỡng thì cả phiếu đạt, vượt ngưỡng thì trả cả phiếu (bốc mẫu, chốt phiếu do Task 125). Task 124 làm phần
**cấu hình + phân QA theo người nhập**. Code ở `domain/Module/Construction/QaAssignments/`, `QaAssignmentService`, `AssignmentService` (Operation).

**Mỗi dự án chỉ một kiểu:** chấm toàn bộ (giao QA theo hộp / hồ sơ, [23](23-chia-phieu.md)) **hoặc** chấm mẫu (phân QA theo người nhập).
Không có chế độ theo từng QA; API `reviewer-mode` và bảng `QaReviewerMode` không còn dùng (bảng giữ lại, không ghi).

## Các chức năng

| Endpoint | Quyền | Việc |
|---|---|---|
| `GET construction/qa-assignment/config?projectId=` | `Function.Construction.ProjectConfig.View` | Cấu hình chấm mẫu; chưa có thì trả mặc định (`isDefault = true`, tắt, 30%, ngưỡng 50%) |
| `PUT construction/qa-assignment/config` | `...ProjectConfig.Update` | Upsert `{ projectId, isEnabled, samplePercent, thresholdPercent }` |
| `GET operation/project/{p}/document-type/{d}/qa-reviewer` | `Function.Assignment.Manage` | Người nhập của cặp + QA được phân (`dataUserId`, `fullName`, `isActive`, `heldTicketCount`, `qaUserId`, `qaFullName`); `customData.unassignedCount` = số người nhập chưa có QA; lọc `keyword`, phân trang |
| `PUT operation/project/{p}/document-type/{d}/qa-reviewer` | `Function.Assignment.Manage` | `{ dataUserIds (1–50), qaUserId }`; `qaUserId = null` = bỏ phân; trả `assignedCount` / `unassignedCount` / `unchangedCount` |

Quyền: Admin mọi dự án, Leader của cặp (như các API chia phiếu). Dự án không QA: `PUT config`, `PUT qa-reviewer` → `345`.

## R1. Phân QA theo người nhập (bảng `operation.QaReviewerAssignment`)

- Một dòng `(ProjectId, DocumentTypeId, DataUserId) → QaUserId`; unique lọc `[Deleted] = 0`. Một QA chấm được nhiều người nhập.
- Điều kiện `PUT`: dự án đã bật chấm mẫu (không → `358`); mỗi `dataUserId` là thành viên Data chưa gỡ của cặp (kể cả đang tắt);
  `qaUserId` là thành viên QA **đang hoạt động** của cặp; sai → `811`. Quá 50 người hoặc rỗng → `400`.
- Đã có dòng thì đổi QA; phân lại đúng QA cũ không tính thay đổi (không audit, không thông báo). Thông báo loại "giao phiếu" chỉ gửi QA mới
  khi có người nhập thực sự được phân / đổi sang. Audit `Phân QA chấm người nhập` / `Bỏ phân QA của người nhập`.
- Gỡ thành viên khỏi cặp ([21](21-thanh-vien-du-an.md#gỡ--thu-hồi)): gỡ Data → dòng của người đó bị xoá; gỡ QA → mọi dòng QA đó phụ trách
  trong **cùng cặp** bị xoá (người nhập về "chưa phân"). Tắt (`IsActive = false`) thì giữ dòng. Xoá mềm dự án xoá mềm cả bảng này.
- Phiếu chấm mẫu đã bốc giữ QA cũ khi đổi phân công; chuyển phiếu do Task 125.

## R2. Cấu hình chấm mẫu theo dự án

Cấu hình theo **dự án**. Chưa có dòng = mặc định (`QaSamplingConfig.Default`, không lưu DB):

| Trường | Ý nghĩa | Mặc định | Ràng buộc |
|---|---|---|---|
| `IsEnabled` | Dự án chấm mẫu | `false` | – |
| `SamplePercent` | % văn bản của phiếu nhập liệu bốc để chấm | `30` | `1`–`100`, tối đa 2 chữ số thập phân, `decimal(5,2)` |
| `ThresholdPercent` | % văn bản mẫu sai tối đa để phiếu vẫn đạt | `50` | `1`–`100`, tối đa 2 chữ số thập phân |

Cột `StrategyCode`, `StrategyParamsJson`, `StopEarlyOnReject` giữ nguyên giá trị mặc định, không còn nhận từ API. Cột `SampleSize` đã bỏ.

- Sai khoảng → `400`. Dự án không có → `303`; dự án không QA → `345`.
- **Tắt** khi còn phiếu chấm mẫu chưa xong (`WAITING` / `ACTIVE` / `REJECTED`) → `357`.
- **Bật** khi dự án đã có hoạt động QA chấm toàn bộ (phiếu QA chưa huỷ, người QA được giao văn bản, log QA, hoặc văn bản `StatusQa ≠ 0`)
  hoặc còn phiếu phụ trách QA theo hộp / hồ sơ → `360` (mỗi dự án một kiểu).
- Dự án đã bật chấm mẫu: `POST operation/.../assignment` và `bulk` (kể cả preview) Role QA, và chuyển phiếu QA → `359`; thu hồi phụ trách cũ vẫn cho.
- Unique `(ProjectId)` lọc `[Deleted] = 0`; audit `Cập nhật cấu hình chấm mẫu`, nội dung "bật|tắt, mẫu x%, ngưỡng y%", có dữ liệu cũ / mới.
- Danh sách cặp (`GET project/pair/paging`) và chi tiết dự án trả thêm `isQaSamplingEnabled` để FE chọn màn phân QA.

## R3. Cỡ mẫu và số sai cho phép

`QaAssignmentDomainService.CalculateSampleSize(documentCount, sampleSize, thresholdPercent)` là hàm thuần; 18C gọi lúc giao phiếu và lúc bốc lại.

```text
n         = min(SampleSize, số văn bản của phiếu)
MaxFailed = floor(n × ThresholdPercent / 100)
```

| Phiếu | Cỡ mẫu | Ngưỡng | Kết quả `(n, MaxFailed)` |
|---|---|---|---|
| 200 văn bản | 20 | 50% | `(20, 10)` |
| 12 văn bản | 20 | 50% | `(12, 6)` |
| 200 văn bản | 20 | 5% | `(20, 1)` |
| 12 văn bản | 20 | 5% | `(12, 0)` |
| 200 văn bản | 20 | 10% / 0% | `(20, 2)` / `(20, 0)` |

## R4. Kiểm thuật toán bốc mẫu

Đã bỏ `ValidateStrategy` và tham số thuật toán khỏi API cấu hình (Task 124); thuật toán bốc mẫu do Task 125 quyết định lại.

## Schema (migration `Add_QaAssignment`)

| Bảng | Ghi chú |
|---|---|
| `QaSamplingConfig` | Cấu hình R2, FK `Project`, xoá mềm; migration `Add_QaSampling_Percent_And_QaReviewerAssignment` thêm `IsEnabled`, `SamplePercent`, bỏ `SampleSize` |
| `QaReviewerMode` | Không còn dùng (giữ bảng, không đọc / ghi) |
| `operation.QaReviewerAssignment` | Phân QA theo người nhập R1, FK `Project` / `DocumentType`, xoá mềm |
| `QaTicket` | Phiếu QA (18C): chụp `Mode`, `SampleSize`, `MaxFailed`, `ThresholdPercent`, `StrategyCode` / `Params`, `Seed`, `StopEarlyOnReject` lúc giao; `Round` từ 1, `Status` `ACTIVE` / `PASSED` / `REJECTED` / `CANCELLED`, các bộ đếm. FK `Project`, `DocumentType`, xoá mềm |
| `SubmissionUser` | Người được giao của văn bản, dùng chung cho QA (18C) và người nhập (Operation Task 9) |

`SubmissionUser`: một dòng cho mỗi `(văn bản, vai trò)`. `Role` lấy từ `RoleConstants` (`Data` hoặc `QA`, ngoài hai giá trị thì `400`).
`TicketId` trỏ `operation.AssignmentTicket` (Data) hoặc `construction.QaTicket` (QA). `IsSample` chỉ dùng cho QA, `ReturnCount` chỉ
dùng cho Data. Unique `(SubmissionId, Role)` **không** filter, nên DB tự chặn giao trùng. Bảng `Submission` không thêm cột nào
(chốt 2026-10-26: `Submission` chỉ giữ dữ liệu văn bản).

Lưu ý: `TicketId` không có FK vì trỏ sang hai bảng tuỳ `Role`, nên luôn lọc kèm `Role`. **Đừng** "sửa" bằng cách thêm FK.

Lưu ý: `SubmissionUser` không xoá mềm: thu hồi hoặc huỷ phiếu là **xoá cứng** dòng; lịch sử nằm ở phiếu và audit. Thêm xoá mềm sẽ làm unique không filter chặn lần giao lại.

Lưu ý: Operation Task 9 dùng `SubmissionUser` với role `Data` và không thêm cột vào `Submission`, nên phải merge task này **trước** Task 9.

## Mã lỗi khai sẵn cho 18C

| Mã | Hằng | Thông điệp |
|---|---|---|
| `327` | `ConstructionErrorQaTicketNotFound` | Không tìm thấy phiếu QA |
| `328` | `ConstructionErrorQaNoSubmissionToAssign` | Không có văn bản phù hợp để giao QA |
| `329` | `ConstructionErrorQaTicketTooLarge` | Một phiếu QA tối đa 5000 văn bản |
| `330` | `ConstructionErrorQaAssignConflict` | Có văn bản vừa được giao QA cho người khác, hãy thử lại |
| `331` | `ConstructionErrorQaSameAsEntry` | Người QA không được trùng người nhập liệu của văn bản |
| `332` | `ConstructionErrorQaSubmissionLocked` | Văn bản đang trong phiếu QA chấm mẫu, không thao tác riêng được |
| `333` | `ConstructionErrorQaSubmissionNotSample` | Văn bản không nằm trong mẫu cần chấm |
| `334` | `ConstructionErrorQaNotAssignee` | Văn bản không được giao QA cho bạn |
| `335` | `ConstructionErrorQaTicketStatusInvalid` | Phiếu QA không ở trạng thái cho phép thao tác này |
| `336` | `ConstructionErrorSubmissionInProgressNotDeletable` | Không được xoá văn bản đang sửa hoặc đang QA (18C) |
| `337` | `ConstructionErrorProjectNotManaged` | Bạn không được phân quản lý dự án / loại văn bản này (18C) |
| `338` | `ConstructionErrorQaReviewerNotMember` | Người QA không phải thành viên QA đang hoạt động của dự án / loại văn bản (Task 11). Không còn ném: API `POST ticket` đã xoá, giao QA kiểm `811` |
| `339` | `ConstructionErrorQaReviewerNotManaged` | Leader chỉ giao phiếu QA cho QA mình quản lý (Task 11). Không còn ném: Leader quản lý cả cặp |
| `349` | `ConstructionErrorQaSampleNotSupported` | Không còn ném (Task 124) |
| `357` | `ConstructionErrorQaSamplingInUse` | Dự án còn phiếu chấm mẫu chưa xong, chưa tắt được |
| `358` | `ConstructionErrorQaSamplingDisabled` | Dự án chưa bật chấm mẫu |
| `359` | `ConstructionErrorQaSamplingByEntryUser` | Dự án chấm mẫu phân QA theo người nhập, không giao theo hộp / hồ sơ |
| `360` | `ConstructionErrorQaSamplingHasQaActivity` | Dự án đã có văn bản vào QA chấm toàn bộ, không bật được chấm mẫu |

Key quyền `Function.Construction.Submission.AssignQa` ("Giao QA cho văn bản") đã seed sẵn cho 18C. Admin tự có; Admin gán thêm cho Leader.

## Kiểm thử (2026-10-26)

Gọi thật trên DB dev, dữ liệu gắn tag `ZZTEST`, xoá sạch sau khi test: **37/37 đạt**. Gồm: mặc định khi chưa cấu hình; tạo rồi sửa
vẫn một dòng, audit cũ / mới; 11 trường hợp sai → `400`; dự án không có → `303`; đặt `SAMPLE` rồi `FULL` cho QA; user không có role
QA, mode `X` → `400`; user không có → `103`; không quyền → `403`; không token → `401`. Chèn trùng `(SubmissionId, "QA")` thì DB báo lỗi unique. `QaAssignmentDomainService.CalculateSampleSize` đạt cả 6 trường hợp ở bảng R3. Bộ test Task 18 vẫn đạt 50/50.

## 18C — Phiếu QA

Chặng 1–3 (2026-10-26) xong phần **FULL**; phiếu `SAMPLE` chờ 18D. Mỗi lần giao = 1 `QaTicket` của **đúng 1** QA + 1 dòng `SubmissionUser` Role `QA` / văn bản.

| Endpoint (`api/v1/construction/qa-assignment/...`) | Quyền | Việc |
|---|---|---|
| `GET ticket/paging` | `AssignQa` hoặc `Qa` | Lọc `projectId`, `documentTypeId`, `qaUserId`, `mode`, `status`; mới nhất trước |
| `GET ticket/{id:int}` | `AssignQa` hoặc `Qa` | Tham số chụp, vòng, số đếm, `passedCount`, `samples` (rỗng với phiếu FULL; trường mẫu `null`) |
| `POST ticket/{id:int}/cancel` | `AssignQa` | Huỷ phiếu (R7), trả chi tiết phiếu; không thấy phiếu → `327`; dự án không QA → `345` |

Giao QA qua `POST operation/.../assignment` ([23](23-chia-phieu.md)); API `POST ticket` đã xoá 2026-11-12 (Task 26).

**Giao (R1).** Lưu ý: Luật của API `POST ticket` đã xoá, giữ lại vì code vẫn ở `QaAssignmentDomainService` (`SelectAssignableAsync`,
`EnsureAssignableModeAsync`) cho 18D dùng lại; `EnsureQaMemberAsync` (`338` / `339`) đã xoá vì không còn ai gọi. Gửi **đúng một** trong `items` / `count`, sai → `400`. `items`: `box` bắt buộc, `profileRange` bỏ trống = cả hộp, có thì
chỉ hồ sơ đó trong hộp đó. `count` `1`–`5000`: lấy N văn bản đầu theo `Box`, `ProfileRange`, `Id`.
- Văn bản phù hợp: chưa xoá, `StatusCheck = 1`, `StatusQa = 0`, chưa có dòng `SubmissionUser` Role `QA`. Không có → `328`, > 5000 → `329`.
- QA phải có role `QA` (`400`, không tồn tại `103`). Có văn bản mà người nhập (log kiểm tra mới nhất, luật Task 18) là chính QA → `331`.
- Task 11 (luật của API cũ): QA phải là `ProjectMember` Role `QA`, `IsActive`, chưa gỡ của **đúng** cặp → `338`. Đường giao hiện tại
  ([23](23-chia-phieu.md)) kiểm cùng ý bằng `811`, Leader giao mọi QA đang hoạt động của cặp. Phiếu giao trước luật giữ nguyên, vẫn chấm
  được; QA bị tắt vẫn chấm phiếu đang giữ; QA bị gỡ thì phiếu mở đã bị huỷ lúc gỡ ([21](21-thanh-vien-du-an.md#gỡ--thu-hồi)).
- Dự án `DONE` / `EXPIRED`: người thường `316` / `323`; Admin, SuperAdmin giao được (`EnsureEditableProjectAsync`).
- Dự án đã bật chấm mẫu → `359` (R2).
- Một transaction: thêm phiếu → `SaveChanges` lấy `Id` → bulk insert dòng giao → audit `Giao phiếu QA` (dữ liệu mới có danh sách
  `SubmissionIds`). Bảng `Submission` **không** đổi.
- Hai người giao trùng văn bản cùng lúc: unique `(SubmissionId, Role)` chặn, lỗi SQL `2601` / `2627` → `330`, rollback cả phiếu. Request đến sau khi phiếu kia đã commit thì không còn văn bản phù hợp → `328`.

Lưu ý: Sắp `Box`, `ProfileRange` theo **chuỗi** (như 5sdb): `"10"` trước `"2"`. Đừng ép kiểu số — thứ tự phải khớp cây Hộp → Hồ sơ.

**Phạm vi (R10).** Admin = role `Admin` hoặc `SuperAdmin`: mọi dự án. Người khác chỉ thao tác trên cặp (dự án, loại văn bản) mình là
`operation.ProjectMember` Role `Leader`, `IsActive`, chưa gỡ (Construction đọc thẳng bảng này trong `QaTicketRepository`):
giao ngoài cặp → `337`; danh sách chỉ gồm phiếu của cặp được phân **cộng** phiếu mà mình là QA; xem phiếu không được thấy → `327` (không lộ là có phiếu). QA xem phiếu của mình không cần là `ProjectMember`.

**Lọc theo phiếu.** `qaTicketId` ([bộ lọc chung](12-ho-so-kiem-tra.md#bộ-lọc-chung)) kiểm quyền xem phiếu như trên — cửa vào màn chấm.

**Chấm theo phiếu (R2).** `PUT submission/qa` gọi `QaAssignmentDomainService.EnsureReviewableAsync` trước khi chấm. Admin / SuperAdmin
(`PermissionDomainService.IsAdmin`) chấm mọi văn bản. Người khác: văn bản không thuộc phiếu nào, phiếu `CANCELLED` hoặc phiếu của QA khác → `334`;
phiếu `REJECTED` → `332`; phiếu `PASSED` chỉ chấm lại được văn bản `StatusQa = 0` (cần QA lại), còn lại → `334`. Kết quả trả thêm
`qaTicketId`, `ticketStatus` (`null` khi văn bản không thuộc phiếu).

**Phiếu FULL tự chốt (R5).** Cùng transaction chấm: phiếu `ACTIVE` chế độ FULL không còn văn bản (chưa xoá) `StatusQa ≠ 1` → `PASSED`,
`ConcludedDate`, audit `Chốt phiếu QA`. Ai chấm Đạt văn bản cuối (cả Admin) cũng chốt. Đổi trạng thái bằng `UPDATE ... WHERE Status =
'ACTIVE'` nên hai request cùng chốt chỉ một lần thắng. Phiếu đã `PASSED` không mở lại khi văn bản sau đó bị chấm Không đạt hay sửa.

**Sửa sau QA (R9).** Tái kiểm tra văn bản đã QA mà đổi ≥ 1 trường → `StatusQa = 0`, `QaReason = null` (giữ `QaBy` / `QaDate`), log "… cần QA lại.", `check` trả thêm `statusQa`; không đổi trường thì giữ nguyên. Import overwrite **không** đổi trạng thái QA (đã bỏ phần import).

**Huỷ (R7).** Dự án `DONE` / `EXPIRED`: người thường `316` / `323`, Admin huỷ được (như giao). Chỉ `ACTIVE` / `REJECTED` → `CANCELLED`
bằng `UPDATE ... WHERE Status IN (ACTIVE, REJECTED)` (không ghi đè phiếu vừa tự chốt), còn lại `335`. Cùng transaction xoá cứng dòng `QA` của văn bản `StatusQa ≠ 1`
(`ReleaseNotPassedAsync`, văn bản về "chưa giao", đang bị trả vẫn bị trả) + audit `Huỷ phiếu QA`. Văn bản Đạt **giữ** dòng trỏ phiếu đã
huỷ: không giao lại được, chấm lại chỉ Admin / SuperAdmin. Lịch sử QA giữ nguyên. Cả hai bước nằm trong
`QaAssignmentDomainService.CancelTicketAsync` (trả số văn bản đã trả về); gỡ QA khỏi dự án (Task 11) gọi lại đúng hàm này.

**Chặn xoá (R8).** `DELETE submission`: văn bản `StatusCheck = 2` hoặc thuộc phiếu `ACTIVE` / `REJECTED` → `336` (liệt kê Id) với **mọi**
người, kể cả SuperAdmin; kiểm sau khi nạp hồ sơ, **trước** `325` (`QaAssignmentDomainService.EnsureDeletableAsync`).

Kiểm thử (DB dev, `ZZTEST`, xoá sạch): chặng 1 **63/63**, chặng 2 **28/28**, chặng 3 **32/32** (huỷ `335` / `316` / `323`, `336` trước `325`).
Luật Task 11 (`338` / `339`, phiếu cũ vẫn chấm) kiểm trong bộ test Task 11; bộ test 18C cũ **chưa** chạy lại (cần thêm thành viên QA cho dữ liệu cũ).

> **Tiếp:** [19-nhom-nhan-vien.md](19-nhom-nhan-vien.md) — nhóm nhân viên của module Operation: nhóm thuần Data hoặc QA, Leader chỉ thấy nhóm mình.
