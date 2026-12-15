# QA — chấm mẫu theo phiếu nhập liệu: cấu hình, phân QA, bốc mẫu, đạt / trượt

> **Phần 18/22** · trước: [17-thong-ke-qa.md](17-thong-ke-qa.md) · mục lục: [README.md](README.md)

QA chấm 100% văn bản thì tốn người. Dự án bật **chấm mẫu** thì mỗi người nhập có một QA phụ trách; khi người nhập kiểm xong **hết** một
phiếu nhập liệu, QA bốc một mẫu (% văn bản) để chấm: mẫu đạt thì văn bản ngoài mẫu tự Đạt, sai chạm ngưỡng thì trả **cả phiếu**. Task 124
làm cấu hình + phân QA (R1, R2); Task 125 làm bốc mẫu, chấm, chốt, bốc lại (R3–R7). Code ở `domain/Module/Construction/QaAssignments/`
(`QaTicket`, `QaSamplingDomainService`, `QaAssignmentDomainService`), `QaAssignmentService`, `SubmissionService` (Check / ReviewQa) và
`AssignmentDomainService`, `SubmissionAssignmentService` (Operation).

**Mỗi dự án chỉ một kiểu:** chấm toàn bộ (giao QA theo hộp / hồ sơ, [23](23-chia-phieu.md)) **hoặc** chấm mẫu (phân QA theo người nhập).
API `reviewer-mode` và bảng `QaReviewerMode` không còn dùng (bảng giữ lại, không ghi). Không có tính năng "mở đợt chấm QA".

## Các chức năng

| Endpoint | Quyền | Việc |
|---|---|---|
| `GET construction/qa-assignment/config?projectId=` | `Function.Construction.ProjectConfig.View` | Cấu hình; chưa có thì trả mặc định (`isDefault = true`, tắt, 30%, ngưỡng 50%) |
| `PUT construction/qa-assignment/config` | `...ProjectConfig.Update` | Upsert `{ projectId, isEnabled, samplePercent, thresholdPercent }` |
| `GET operation/project/{p}/document-type/{d}/qa-reviewer` | `Function.Assignment.Manage` | Người nhập của cặp + QA được phân; `customData.unassignedCount`; lọc `keyword`, `isUnassigned = true` (chỉ người nhập chưa phân QA), phân trang |
| `PUT operation/project/{p}/document-type/{d}/qa-reviewer` | `Function.Assignment.Manage` | `{ dataUserIds (1–50), qaUserId }`; `qaUserId = null` = bỏ phân; trả `assignedCount` / `unassignedCount` / `unchangedCount` |
| `POST construction/qa-assignment/ticket/{id}/sample` | `...Submission.Qa` | Bốc mẫu phiếu chờ (R4), trả chi tiết phiếu |
| `GET construction/qa-assignment/ticket/paging` | `AssignQa`, `Qa` hoặc `Check` | Thêm lọc `dataTicketId`, `statuses` (danh sách trạng thái, vd chỉ phiếu chưa xong); mỗi dòng thêm `dataTicketId`, `dataUserId` / `dataUserName` / `dataFullName`, `failThreshold` (k) |

Quyền cấu hình chấm mẫu: chỉ Admin (key `ProjectConfig.Update`, Leader không có theo seeder). Phân QA theo người nhập: Admin mọi dự án,
Leader của cặp (key `Assignment.Manage`). Dự án không QA: `PUT config`, `PUT qa-reviewer` → `345`.
Danh sách phiếu: QA thấy phiếu của mình, Leader phiếu của cặp, người nhập thấy phiếu chấm mẫu của phiếu nhập liệu **mình giữ**.
Lọc văn bản ([bộ lọc chung](12-ho-so-kiem-tra.md#bộ-lọc-chung)) thêm `isSample` (đi kèm `qaTicketId`): màn QA mở "chỉ mẫu", ◀ ▶ đi trong mẫu.

## R1. Phân QA theo người nhập (bảng `operation.QaReviewerAssignment`)

- Một dòng `(ProjectId, DocumentTypeId, DataUserId) → QaUserId`; unique lọc `[Deleted] = 0`. Một QA chấm được nhiều người nhập.
- Điều kiện `PUT`: dự án đã bật chấm mẫu (không → `358`); `dataUserId` là thành viên Data chưa gỡ (kể cả đang tắt); `qaUserId` là thành
  viên QA **đang hoạt động** của cặp; sai → `811`. Quá 50 người hoặc rỗng → `400`. Phân lại đúng QA cũ không tính thay đổi.
- Cùng transaction với phân công, phiếu **chờ bốc mẫu** (`WAITING`) của người nhập đi theo: đổi QA → phiếu chuyển sang QA mới, QA mới nhận
  `QA_SAMPLE_READY`; bỏ phân → huỷ phiếu chờ; phiếu nhập liệu đã kiểm xong mà chưa có phiếu chấm mẫu thì tạo ("phân thêm sau").
  Phiếu đang chấm / đang bị trả **giữ QA cũ** (QA cũ chấm cả vòng sau).
- Gỡ Data → dòng của người đó bị xoá, phiếu chấm mẫu chưa xong của phiếu nhập liệu họ giữ bị huỷ; gỡ QA → mọi dòng QA đó phụ trách trong
  cặp bị xoá, phiếu chấm mẫu `WAITING` / `ACTIVE` / `REJECTED` của QA bị huỷ ([21](21-thanh-vien-du-an.md#gỡ--thu-hồi)). Tắt thì giữ.

## R2. Cấu hình chấm mẫu theo dự án

| Trường | Ý nghĩa | Mặc định | Ràng buộc |
|---|---|---|---|
| `IsEnabled` | Dự án chấm mẫu | `false` | – |
| `SamplePercent` | % văn bản của phiếu nhập liệu bốc làm mẫu | `30` | `1`–`100`, tối đa 2 chữ số thập phân |
| `ThresholdPercent` | % số mẫu sai làm trượt | `50` | `1`–`100`, tối đa 2 chữ số thập phân |

- Sai khoảng → `400`; dự án không có → `303`; không QA → `345`. **Tắt** khi còn phiếu chấm mẫu chưa xong → `357`. **Bật** khi đã có
  hoạt động QA chấm toàn bộ hoặc phụ trách QA theo hộp / hồ sơ → `360`. Dự án chấm mẫu: giao QA theo hộp / hồ sơ, bulk, chuyển phiếu QA → `359`.
- Cấu hình **chụp vào phiếu lúc bốc**; đổi cấu hình chỉ áp cho lần bốc sau (kể cả vòng sau của phiếu đang bị trả).

## R3. Tạo phiếu chờ bốc mẫu

`PUT submission/check` ở dự án chấm mẫu **không** dùng phụ trách QA theo nút. Văn bản có người giữ Data thuộc phiếu nhập liệu T:
tạo `QaTicket` Mode `SAMPLE`, `WAITING`, `DataTicketId = T`, `DocumentCount` = số văn bản của T, QA = người được phân (R1), báo
`QA_SAMPLE_READY` sau commit — khi **đủ cả**: T còn hoạt động; mọi văn bản của T `StatusCheck = CHECKED`; còn ít nhất một văn bản chưa
QA Đạt; T chưa có phiếu chấm mẫu `WAITING` / `ACTIVE` / `REJECTED` / `PASSED` (phiếu `CANCELLED` thì tạo lại được); người nhập đã có QA.
Cùng luật chạy sau thu hồi / chuyển / xoá văn bản / phân QA. Phiếu Data không tự `DONE` lúc kiểm xong (DONE khi mọi văn bản QA Đạt).
Không có khoá chống tạo trùng: mỗi phiếu nhập liệu chỉ một người giữ, không hai người cùng kiểm văn bản cuối.

## R4. Bốc mẫu (`POST ticket/{id}/sample`)

- Không có / không phải `SAMPLE` → `327`; không phải QA của phiếu và không phải Admin → `334`; dự án không Đang triển khai → `316` /
  `323` / `341` (cả SuperAdmin); sau khoá cặp, phiếu không `WAITING` → `335`.
- Đọc lại văn bản của phiếu nhập liệu: còn văn bản chưa kiểm / bị trả → `361`; không còn văn bản → huỷ phiếu (audit "phiếu không còn văn bản"), báo `361`.
- `n = ceil(m × SamplePercent / 100)`, trong `[1, m]`; `k = max(1, ceil(n × ThresholdPercent / 100))`, sai **≥ k** là trượt, `MaxFailed = k − 1`.
  Ví dụ 10 văn bản 30% → `n = 3`, 50% → `k = 2`; 11 văn bản → `n = 4`; 100 văn bản → `n = 30`, `k = 15`; `n = 7`, 50% → `k = 4`.
- Bốc ngẫu nhiên đơn giản `QaSamplingDomainService.SelectSimpleRandom` (Fisher-Yates trên Id tăng dần, `new Random(seed)`, seed mới mỗi
  lần), `StrategyCode = SIMPLE_RANDOM`, `StopEarlyOnReject = true`.
- Ghi dòng `SubmissionUser` Role QA cho **mọi** văn bản của phiếu (`IsSample = true` cho n mẫu) để danh sách / tiền công đọc người giữ QA
  như cũ. Văn bản đang có người giữ QA ở phiếu khác (hiếm) bị bỏ khỏi phiếu, ghi log cảnh báo. Phiếu → `ACTIVE`, vòng `Round + 1`.
  Audit `Bốc mẫu phiếu QA #{id}: {n}/{m} văn bản, ngưỡng {k} sai`.

## R5. Chấm mẫu và chốt phiếu

- Phiếu `ACTIVE`: chỉ chấm mẫu; văn bản ngoài mẫu → `333` (cả Admin); văn bản đã kiểm của phiếu không sửa được → `332`. Admin / SuperAdmin
  chấm hộ được, tính như QA của phiếu. Phiếu `REJECTED` → `332`; phiếu `PASSED` chỉ chấm lại văn bản `StatusQa = 0` (mẫu sai đã sửa).
  Dự án chấm mẫu mà văn bản không thuộc phiếu chấm mẫu nào → `334` (Admin `333`). Dự án không Đang triển khai → `316` / `323` / `341`.
- Luồng chấm có sẵn chạy như thường (Không đạt: lý do + trường sai, văn bản bị trả, +1 lần trả, `QA_RETURNED`). Cùng transaction:
  `ReviewedCount` / `FailedCount` tính theo **lượt chấm đầu** của mỗi mẫu từ `RoundStartedDate` (chấm lại không xoá lần sai).
- `QaTicket.Evaluate()`: sai ≥ k → **trượt ngay** (dừng sớm); mọi mẫu đã có lượt đầu → sai ≤ `MaxFailed` là **đạt**, ngược lại trượt.
  Đổi trạng thái bằng `UPDATE ... WHERE Status = 'ACTIVE'` nên chỉ một lượt chốt thắng.
- **Đạt:** văn bản ngoài mẫu đang `CHECKED` + chưa QA → Đạt, `QaBy` = QA của phiếu, mỗi văn bản một `SubmissionQaLog` `IsAutoPassed = true`,
  mô tả `Tự đạt theo mẫu phiếu QA #{id} ({ok}/{n} mẫu đạt)` (khúc `UPDATE_CHUNK_SIZE`). Mẫu sai → người nhập sửa → QA chấm lại tới khi Đạt.
  Xét DONE phiếu Data, tự vào nghiệm thu như chấm Đạt thường. Đạt không gửi tin cho ai (audit vẫn ghi).
- **Trượt:** mọi văn bản còn thuộc phiếu → `RETURNED`; mẫu sai giữ `QA_FAILED` + lý do riêng; văn bản khác (cả mẫu đã đạt) → `StatusQa = 0`,
  lý do `Phiếu QA #{id} không đạt ({failed}/{n} mẫu sai, ngưỡng {t}%), rà lại toàn bộ`. Mỗi văn bản +1 lần trả **trừ** mẫu đã bị chấm
  Không đạt trong vòng (đã +1 lúc chấm); quá 2 lần → về pool như luật cũ, bỏ dòng QA, giảm `DocumentCount`. `REJECTED`, `RejectedCount + 1`.
  Báo người nhập + Leader của cặp, `SubmissionIds` = các mẫu sai.

## R6. Bốc lại vòng sau

`PUT submission/check` trên văn bản của phiếu `REJECTED`: khi **mọi** văn bản còn thuộc phiếu đã `CHECKED` → cùng transaction bỏ
`IsSample` cũ, bốc mẫu mới theo cấu hình **hiện tại** trên số văn bản còn lại, seed mới, QA giữ nguyên, `ACTIVE`, audit `Bốc lại mẫu
phiếu QA`, báo QA `QA_SAMPLE_READY` câu "vòng sau". Không giới hạn số vòng. Bốc lại không kiểm trạng thái dự án (chấm vẫn bị chặn R5).

## R7. Thu hồi, chuyển, xoá, phiếu rỗng, trạng thái dự án

- Thu hồi / chuyển phiếu Data ([26](26-thu-hoi-chuyen-phieu.md)) khi phiếu chấm mẫu của nó `ACTIVE` / `REJECTED` → `362` (rollback);
  `WAITING` → huỷ phiếu chấm mẫu, phần còn lại kiểm xong thì tạo phiếu chờ mới (R3).
- Phiếu chấm mẫu không còn văn bản (về pool / thu hồi / xoá / phiếu nhập liệu huỷ) → tự `CANCELLED` trong cùng transaction, audit `Huỷ phiếu QA` lý do "phiếu không còn văn bản".
- Admin chuyển trạng thái dự án (nghiệm thu, hoàn tất có force) **không** bị chặn bởi phiếu chấm mẫu mở; phiếu giữ trạng thái, dự án mở lại thì làm tiếp.
- Tái kiểm văn bản đã QA Đạt ở dự án chấm mẫu (kể cả tự đạt): sửa ô vẫn **giữ Đạt**, log "đã tái kiểm tra văn bản" thường. Dự án chấm toàn bộ giữ luật cũ (về Chờ QA).
- Tiền công QA ([24](24-don-gia-tien-cong.md)) **tính** lượt tự đạt; thống kê chất lượng / năng suất QA và `FindLastQaPassedDays` **bỏ** lượt
  tự đạt. Lịch sử văn bản vẫn hiện lượt tự đạt.

Lưu ý: văn bản mẫu về pool giữa vòng (lần trả thứ 3) **vẫn** giữ lượt chấm đầu trong số mẫu / số sai và giữ dòng QA tới khi chốt; lúc chốt
mới bỏ dòng QA của văn bản đã rời phiếu nhập liệu. Đừng bỏ dòng ngay lúc về pool — mẫu sẽ thiếu và phiếu không bao giờ đủ lượt để chốt.

Bẫy: trượt mà mọi văn bản về pool thì phiếu rỗng bị huỷ ngay; `CancelTicketAsync` xoá thẳng dòng QA bằng `ExecuteDelete`, nếu dòng QA
đang chờ xoá trong EF chưa lưu thì `SaveChanges` báo lệch số dòng (500). Phải `SaveChanges` **trước** khi huỷ; đừng bỏ bước huỷ để né.

Kiểm thử (2026-12-10, LocalDB riêng `ZZTEST125` vì DB dev chưa có migration 121 / 124, đã xoá): **36/36** — tạo phiếu chờ, bốc `n = 3`
`k = 2`, `333` / `332` / `335` / `334`, đạt tự đạt 7 văn bản, trượt dừng sớm, vòng 2, trượt lần 3 về pool + huỷ phiếu rỗng, `362`,
đổi / bỏ / phân lại QA, `341` khi nghiệm thu, tái kiểm giữ Đạt. Bảng `n` / `k` 100 văn bản kiểm bằng unit test.

## Schema

| Bảng | Ghi chú |
|---|---|
| `QaSamplingConfig` | Cấu hình R2, FK `Project`, xoá mềm; cột `StrategyCode`, `StrategyParamsJson`, `StopEarlyOnReject` không nhận từ API, `SampleSize` đã bỏ |
| `operation.QaReviewerAssignment` | Phân QA theo người nhập R1, xoá mềm |
| `QaTicket` | `Mode` `FULL` / `SAMPLE`; `Status` `WAITING` / `ACTIVE` / `PASSED` / `REJECTED` / `CANCELLED`; chụp `SamplePercent`, `SampleSize`, `MaxFailed`, `ThresholdPercent`, `StrategyCode`, `Seed`, `StopEarlyOnReject`; `DataTicketId` (phiếu chấm mẫu); `Round` (0 khi chờ), `RoundStartedDate`, bộ đếm |
| `SubmissionUser` | Một dòng mỗi `(văn bản, vai trò)`, `Role` `Data` / `QA`; `IsSample` chỉ QA, `ReturnCount` chỉ Data; unique `(SubmissionId, Role)` không filter |
| `SubmissionQaLog.IsAutoPassed` | Lượt tự đạt theo mẫu |

Lưu ý: `SubmissionUser.TicketId` không có FK vì trỏ `operation.AssignmentTicket` (Data) hoặc `construction.QaTicket` (QA) tuỳ `Role`, luôn lọc kèm `Role`. **Đừng** thêm FK.

Lưu ý: thu hồi / huỷ phiếu là **xoá cứng** dòng `SubmissionUser`; thêm xoá mềm sẽ làm unique không filter chặn lần giao lại.

## Mã lỗi

| Mã | Hằng | Thông điệp |
|---|---|---|
| `327` | `ConstructionErrorQaTicketNotFound` | Không tìm thấy phiếu QA |
| `328`–`331` | `QaNoSubmissionToAssign`, `QaTicketTooLarge`, `QaAssignConflict`, `QaSameAsEntry` | Luật giao phiếu chấm toàn bộ |
| `332` | `ConstructionErrorQaSubmissionLocked` | Văn bản đang trong phiếu QA chấm mẫu, không thao tác riêng được |
| `333` | `ConstructionErrorQaSubmissionNotSample` | Văn bản không nằm trong mẫu cần chấm |
| `334` | `ConstructionErrorQaNotAssignee` | Văn bản không được giao QA cho bạn |
| `335` | `ConstructionErrorQaTicketStatusInvalid` | Phiếu QA không ở trạng thái cho phép thao tác này |
| `336` | `ConstructionErrorSubmissionInProgressNotDeletable` | Không được xoá văn bản đang sửa hoặc đang QA |
| `337` | `ConstructionErrorProjectNotManaged` | Bạn không được phân quản lý dự án / loại văn bản này |
| `338`, `339`, `349` | – | Không còn ném |
| `357` | `ConstructionErrorQaSamplingInUse` | Dự án còn phiếu chấm mẫu chưa xong, chưa tắt được |
| `358` | `ConstructionErrorQaSamplingDisabled` | Dự án chưa bật chấm mẫu |
| `359` | `ConstructionErrorQaSamplingByEntryUser` | Dự án chấm mẫu phân QA theo người nhập, không giao theo hộp / hồ sơ |
| `360` | `ConstructionErrorQaSamplingHasQaActivity` | Dự án đã có văn bản vào QA chấm toàn bộ, không bật được chấm mẫu |
| `361` | `ConstructionErrorQaSampleNotReady` | Phiếu nhập liệu chưa kiểm xong hết, chưa bốc mẫu được |
| `362` | `ConstructionErrorQaSampleTicketLocked` | Phiếu đang chấm mẫu, chưa thu hồi / chuyển được |

## 18C — Phiếu QA chấm toàn bộ (FULL)

Mỗi lần giao (qua `POST operation/.../assignment`, [23](23-chia-phieu.md)) = 1 `QaTicket` FULL của **đúng 1** QA + 1 dòng `SubmissionUser`
Role `QA` / văn bản. `GET ticket/{id}` trả tham số chụp, vòng, số đếm, `passedCount`, `samples`; `POST ticket/{id}/cancel` (`AssignQa`) huỷ phiếu.

- **Phạm vi.** Admin = `Admin` hoặc `SuperAdmin`: mọi dự án. Người khác chỉ cặp mình là Leader đang hoạt động: ngoài cặp → `337`; xem
  phiếu không được thấy → `327`. `qaTicketId` ở bộ lọc chung kiểm quyền xem phiếu như trên.
- **Chấm (`EnsureReviewableAsync`).** Admin chấm mọi văn bản. Người khác: không thuộc phiếu, phiếu `CANCELLED` hoặc của QA khác → `334`;
  `REJECTED` → `332`; `PASSED` chỉ chấm lại văn bản `StatusQa = 0`. Kết quả trả `qaTicketId`, `ticketStatus`.
- **Tự chốt.** Phiếu FULL `ACTIVE` không còn văn bản `StatusQa ≠ 1` → `PASSED` (`UPDATE ... WHERE Status = 'ACTIVE'`), audit `Chốt phiếu QA`.
- **Sửa sau QA.** Tái kiểm văn bản đã QA mà đổi ≥ 1 trường → `StatusQa = 0` (dự án chấm mẫu: giữ Đạt, R7).
- **Huỷ.** `WAITING` / `ACTIVE` / `REJECTED` → `CANCELLED`, còn lại `335`; xoá cứng dòng QA của văn bản chưa Đạt (`CancelTicketAsync`,
  gỡ QA khỏi dự án gọi lại hàm này); văn bản Đạt giữ dòng trỏ phiếu đã huỷ.
- **Chặn xoá.** Văn bản bị trả hoặc thuộc phiếu `ACTIVE` / `REJECTED` → `336` với mọi người, trước `325`.

Lưu ý: sắp `Box`, `ProfileRange` theo **chuỗi** (như 5sdb): `"10"` trước `"2"`. Đừng ép kiểu số.

> **Tiếp:** [19-nhom-nhan-vien.md](19-nhom-nhan-vien.md) — nhóm nhân viên của module Operation: nhóm thuần Data hoặc QA, Leader chỉ thấy nhóm mình.
