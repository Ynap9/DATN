# Hồ sơ — QA, trả lại, lịch sử QA

> **Phần 13/22** · trước: [12-ho-so-kiem-tra.md](12-ho-so-kiem-tra.md) · mục lục: [README.md](README.md)

Sau khi người nhập liệu kiểm tra hồ sơ ([12-ho-so-kiem-tra.md](12-ho-so-kiem-tra.md)), người QA mở hồ sơ, đối chiếu PDF với dữ liệu
rồi chấm **Đạt** hoặc **Không đạt (kèm lý do)**. Không đạt thì hồ sơ bị **trả lại** cho người nhập liệu sửa. Bản gốc `nhaplieu.be`
không có QA — nghiệp vụ mới hoàn toàn. Không có phân công: ai có quyền đều QA được mọi hồ sơ, kể cả hồ sơ chính mình kiểm.
Kết quả QA với phiếu nhập liệu (trả lần 3 về pool, phiếu Data DONE) ở [23-chia-phieu.md](23-chia-phieu.md#nối-vào-luồng-kiểm-tra--qa).

## Hai trạng thái độc lập

| Cột của `Submission` | `0` | `1` | `2` |
|---|---|---|---|
| `StatusCheck` | Chưa kiểm tra (`NOT_CHECKED`) | Đã kiểm tra (`CHECKED`) | Trả lại (`RETURNED`) |
| `StatusQa` | Chưa QA (`QA_NOT_REVIEWED`) | Đạt (`QA_PASSED`) | Không đạt (`QA_FAILED`) |

Cột QA khác: `QaReason` (lý do Không đạt đang hiệu lực), `QaBy` / `QaDate` (người, lúc QA gần nhất). Migration `Add_SubmissionQa`
thêm cột `int NOT NULL` default `0` nên hồ sơ có từ trước là "Chưa QA".

## Chuyển trạng thái (`StatusCheck` / `StatusQa`)

| Thao tác | Trước | Sau | Ghi chú |
|---|---|---|---|
| Import thêm mới | – | 0 / 0 | |
| Kiểm tra | 0 / 0 | 1 / 0 | |
| Tái kiểm tra không đổi ô nào | 1 / x | 1 / x | |
| Tái kiểm tra có sửa ô, đã QA | 1 / 1 | 1 / 0 | Cần QA lại (18C R9): xoá `QaReason`, giữ `QaBy` / `QaDate` |
| Như trên, dự án `ACCEPTING`, `StatusQa = 1` (Task 74.5) | 1 / 1 | 1 / 1 | Giữ QA đạt, không đụng phiếu / đợt QA; Trả lại / Không đạt giữ luật cũ |
| QA Đạt | 1 / 0, 1 | 1 / 1 | Xoá `QaReason`; lý do gửi kèm bị bỏ qua |
| QA Không đạt | 1 / 0, 1 | 2 / 2 | Lưu `QaReason` đã trim |
| Kiểm tra lại hồ sơ bị trả lại | 2 / 2 | 1 / 0 | Xoá `QaReason` (còn trong lịch sử QA), giữ `QaBy` / `QaDate` |
| QA hồ sơ chưa kiểm tra / đang trả lại | 0 / x, 2 / x | lỗi `320` | |

Luật nằm ở `Submission.ReviewQa` và `Submission.Check`. Hồ sơ `1 / 2` không thể có vì Không đạt luôn kèm trả lại.
Xoá hồ sơ không phải chuyển trạng thái: chỉ được khi `StatusCheck` là `0` hoặc `2`, trừ SuperAdmin ([14-ho-so-xoa-xuat.md](14-ho-so-xoa-xuat.md)).
Xuất Excel không đổi trạng thái nào.
Import overwrite với `overwriteChecked = false` chỉ bảo vệ hồ sơ `CHECKED`: hồ sơ đang trả lại **bị** ghi đè (đang chờ sửa).
Import blank / overwrite không đổi `StatusQa`.

## Các chức năng

Thống kê QA theo trường, theo người nhập và dòng thời gian một văn bản: [17-thong-ke-qa.md](17-thong-ke-qa.md).

| Endpoint (`api/v1/construction/submission/...`) | Quyền | Việc |
|---|---|---|
| `GET qa/paging` | `Function.Construction.Submission.View` | Danh sách cho QA + `customData` `{ totalNotReviewed, totalPassed, totalFailed }` |
| `GET {id:int}/qa` | `...Submission.View` | Chi tiết cho QA: thông tin file, `fields`, QA, người kiểm gần nhất, vị trí |
| `PUT qa` | `Function.Construction.Submission.Qa` | Chấm QA: `{ id, projectId, documentTypeId, result, reason, wrongDocumentFieldIds }`. Chỉ QA của phiếu chứa văn bản, hoặc Admin / SuperAdmin (`334` / `332`, [18C](18-qa-cham-mau.md#18c--phiếu-qa)). Dự án không QA (Task 28, [07](07-du-an.md#có--không-qa--isqaenabled)) → `345`, kiểm ngay sau nạp dự án, trước `334` / `332` / `320` |
| `GET {id:int}/qa-logs` | `...Submission.View` | Lịch sử QA, mới nhất trước |

Đi Sau / Trước giữa các hồ sơ chờ QA: dùng `{id}/next`, `{id}/previous` với `statusCheck=1&statusQa=0`; hai API này trả chi tiết thường
(có `statusQa`, `qaReason`), cần người kiểm / ghi chú kiểm thì gọi thêm `{id}/qa`.

## Danh sách và chi tiết

- Bộ lọc chung ([12-ho-so-kiem-tra.md](12-ho-so-kiem-tra.md#bộ-lọc-chung)) có thêm `statusQa` (bỏ trống = tất cả); vẫn **một** hàm
  `SubmissionQuery.ApplyFilter`, nên `qa/paging.totalItems` bằng `count.total` cùng bộ lọc. FE màn QA mặc định `statusCheck=1&statusQa=0`.
- `pageSize` từ `1` đến `200` (`400`); dự án / loại văn bản sai `303` / `301` / `312`.
- `customData` đếm theo bộ lọc **bỏ** `statusQa` (để 3 tab luôn có số), trong một câu SQL.
- Mỗi dòng: `qaBy`, `qaUserName`, `qaDate`, `checkedBy`, `checkedUserName`, `checkedDate` (từ `SubmissionLog` mới nhất). Không trả dữ liệu trường.
- `{id}/qa` thêm `checkNote` (ghi chú lần kiểm gần nhất); `fields`, `position` dựng cùng hàm với `GET {id}`. Lỗi `305`, `319`.
- `GET {id}`, `{id}/qa`, `next`, `previous` có `qaWrongDocumentFieldIds`: trường sai của lần trả lại gần nhất khi `StatusQa = 2`, còn lại `[]`
  — người nhập liệu biết phải sửa ô nào. Kiểm tra lại xong (`StatusQa` về `0`) thì rỗng, danh sách cũ vẫn xem được ở `qa-logs`.

## Chấm QA

- `result` chỉ nhận `1` / `2` → khác thì `400`. Hồ sơ không `CHECKED` → `320`.
- `id` hồ sơ nằm trong body (không ở route), giống `PUT check`.
- `versionDate` bắt buộc (thiếu → `374` trong envelope, kiểm ở `EnsureVersionUnchanged`); khác mốc hiện tại của hồ sơ (người nhập vừa sửa, import / OCR vừa ghi) → `356`, không có lượt QA mới; kiểm sau khoá văn bản, trước luật chấm ([12](12-ho-so-kiem-tra.md#xung-đột-khi-hai-người-cùng-sửa)).
- Không đạt bắt buộc **cả hai**: lý do chung (rỗng / toàn khoảng trắng → `321`, tối đa 1000 ký tự → `400`) và `wrongDocumentFieldIds` có
  ít nhất một trường (rỗng → `324`); trường gửi trùng → `318`; trường không thuộc cấu hình dự án + loại văn bản → `311`.
- Đạt: `reason` và `wrongDocumentFieldIds` gửi kèm bị bỏ qua, không kiểm, không lưu.
- Được chấm lại hồ sơ đã chấm (Đạt → Không đạt…). QA **không** sửa dữ liệu trường.
- Lỗi khác: hồ sơ không có `305`; sai dự án / loại văn bản `319`; dự án không có `303`; dự án `DONE` `316`, hết hạn `323` (**trừ SuperAdmin**).
- Mỗi lần chấm: **một** `SubmissionQaLog` (trạng thái QA và kiểm tra cũ / mới, `Reason`, mô tả `Người dùng: {UserName} đánh giá
  hồ sơ ĐẠT.` / `... KHÔNG ĐẠT và trả lại.`), các dòng `SubmissionQaLogField (SubmissionQaLogId, DocumentFieldId)` khi Không đạt
  (migration `Add_SubmissionQaLogField`), **một** `AuditLog` `QA văn bản`, `Update` (có `WrongDocumentFieldIds`).
- Hai lần `SaveChanges` trong **một** transaction: lưu log lấy `Id` rồi mới dựng trường sai (`SubmissionQaLog.CreateWrongFields`),
  vì entity không có navigation; lỗi ở bất kỳ bước nào → rollback cả hồ sơ, log, trường sai, audit.
- Task 40: transaction mở **trước** mọi luật, đọc văn bản `WITH (UPDLOCK, ROWLOCK)` như Check — 2 lượt chấm / Xoá cùng văn bản chạy
  lần lượt, lượt sau xét trên trạng thái đã commit. Khoá cặp (`LockPairBeforeSubmissionAsync`) **trước** khoá văn bản, cùng thứ tự
  với Xoá / giao việc; ngược lại thì chấm Không đạt đua Xoá thành deadlock (bẫy ghi ở [12](12-ho-so-kiem-tra.md)).
- Task 104: chấm **Không đạt** khoá thêm dòng `Project` sau văn bản (`EnsureEditableProjectLockedAsync`: khoá, nạp lại, `EnsureEditable`) trước khi ghi.
  Hoàn tất nghiệm thu đang đếm thì chờ lượt chấm commit rồi thấy văn bản bị trả (`340`); Hoàn tất commit trước thì lượt chấm thấy `DONE` → `316`
  (SuperAdmin vẫn chấm). Đạt không khoá thêm ([22](22-nghiem-thu-du-an.md#giới-hạn)).
- Dự án `ACCEPTING` vẫn QA được. Chấm **Đạt** trên dự án `DOING` mà mọi văn bản đã `CHECKED` + `QA_PASSED` → dự án **tự**
  sang `ACCEPTING` trong cùng transaction, sau khối chốt phiếu FULL, kèm audit `Bắt đầu nghiệm thu` `IsAutomatic = true`
  ([22-nghiem-thu-du-an.md](22-nghiem-thu-du-an.md#tự-chuyển-trong-reviewqa--check--delete)).
- Trả `{ submissionId, statusCheck, statusQa, qaReason, wrongDocumentFieldIds, qaLogId, versionDate, ... }` (`versionDate` mới sau khi chấm).
- Import Bổ sung / Ghi đè đổi ô của hồ sơ đã QA **không** đổi trạng thái QA (giữ Đạt, không vào đợt QA lại) và không ghi `SubmissionLog`
  ([30](30-import-ghep-truong.md#văn-bản-đã-qa-bị-import-đổi-ô-task-77)).

Lịch sử QA: phân trang, `CreatedDate` rồi `Id` giảm dần, có `userName`, `fullName` (join `Users` lúc đọc), `wrongDocumentFieldIds` của
từng lần (lấy một lần cho cả trang); hồ sơ không có → `305`.

## Đã kiểm thực tế

Ngày 2026-10-21, gọi API thật trên dữ liệu `.claude/be/sh/db/test-data-ho-so.sql` (dựng lại sạch trước và sau khi test) — 42/42 đạt:

- Không token `401`; `qa/paging` chờ QA đúng 4 hồ sơ `CHECKED`, `customData` đúng trước và sau khi chấm; `pageSize = 0` → `400`.
- `320` (chưa kiểm tra, đang trả lại); `result` 0 / 3 → `400`; thiếu lý do / toàn khoảng trắng → `321`; lý do 1001 ký tự → `400`; các lỗi không ghi gì.
- Đạt → 1/1, `QaReason` null, 1 QaLog + 1 AuditLog; Không đạt → 2/2, lý do đã trim; Đạt → Không đạt được, log `OldStatusQa = 1`.
- `check` hồ sơ trả lại → 1/0, mô tả "kiểm tra lại văn bản bị trả lại", `QaBy` giữ; tái kiểm tra hồ sơ đã Đạt → `StatusQa` vẫn 1 (luật cũ;
  từ 18C chặng 2 chỉ giữ khi không đổi ô nào).
- `319`, `305`; lọc `statusQa` 0 / 1 / 2 khớp `count.total`; `count` có `totalReturned`; `next` / `previous` với `statusQa=0`, hết → `317`.
- `{id}/qa` có người kiểm, người QA, 4 trường, `position` / `totalItems`; `qa-logs` mới nhất trước, `totalItems` thật.
- Thiếu quyền `Qa` → `403` khi `PUT`, quyền `View` vẫn đọc được; dự án `DONE`: người thường `316`, SuperAdmin chấm được.
- Swagger nhóm `construction` đủ 18 route của `SubmissionController` (14 cũ gồm `proxy-file` + 4 mới).

Cùng ngày, sau khi đưa `id` vào body (`PUT qa`, `PUT check`) và thêm trường sai — 51/51 đạt: thêm `324` (không chọn trường), `318`
(chọn trùng), `311` (trường `Ghi chú` ngoài cấu hình); Đạt kèm trường sai không lỗi, không lưu dòng nào; Không đạt lưu đúng 2 dòng
`SubmissionQaLogField` và trả `wrongDocumentFieldIds`; `GET {id}` hồ sơ trả lại có `qaWrongDocumentFieldIds`, kiểm tra lại xong thì rỗng;
`qa-logs` có trường sai từng lần; route cũ `PUT {id}/qa`, `PUT {id}/check` → `405`; thiếu quyền `Qa` (user `viewer`) → `403`.

Ngày 2026-11-13 (Task 28, dự án tạm `ZZTEST28D`, xoá sạch) — **19/19**: dự án không QA `PUT qa` → `345` (cả văn bản chưa kiểm),
`PUT config` (cả cỡ mẫu sai), `PUT reviewer-mode` (cả user không tồn tại), `POST ticket/{id}/cancel` → `345`, không ghi gì; 6 API đọc QA
→ 200; dự án có QA 4 API chạy như cũ (user sai vẫn `103`).

Ngày 2026-11-26 (Task 61, dự án tạm `ZZTEST61`, xoá sạch): `PUT reviewer-mode` Lưu ý: `SAMPLE` tạm chặn bằng `349` tới khi làm 18C ([18](18-qa-cham-mau.md#r1-chế-độ-chấm-theo-từng-qa-trong-từng-dự-án)) —
`SAMPLE` (chưa có dòng / đang `FULL` / dự án không tồn tại) → `349`, bảng `QaReviewerMode` và audit không đổi; `FULL` → `200` như cũ; `XYZ` → `400` lỗi cũ.

## Giới hạn

Lưu ý: **Chưa đo tốc độ** trên 20.000 hồ sơ (mục tiêu `qa/paging` < 250 ms, `{id}/qa` < 80 ms, `PUT` < 100 ms, `qa-logs` < 50 ms).
`qa/paging` chạy subquery `SubmissionLog` mới nhất (index `(SubmissionId, CreatedDate)`) và `Users` cho từng dòng của **một trang**.

Lưu ý: Hai người QA cùng một hồ sơ: người lưu sau ghi đè (last write wins), giống `check`.

Lưu ý: Tái kiểm tra có sửa ô đưa hồ sơ đã QA về Chờ QA, chỉ giữ Đạt khi dự án `ACCEPTING` (bảng trên, `Submission.Check`); import Bổ sung /
Ghi đè đổi ô của hồ sơ đã đạt thì giữ nguyên trạng thái (mục `PUT qa` ở trên). Đổi các luật này là đổi nghiệp vụ, hỏi trước.

Lưu ý: User bị xoá là xoá **cứng** (`UserManager.DeleteAsync`), nên `qaUserName` / `checkedUserName` / `userName` của người đã xoá là `null`.

> **Tiếp:** [14-ho-so-xoa-xuat.md](14-ho-so-xoa-xuat.md) — xoá hồ sơ (mở khoá theo trạng thái kiểm tra) và xuất Excel theo bộ lọc.
