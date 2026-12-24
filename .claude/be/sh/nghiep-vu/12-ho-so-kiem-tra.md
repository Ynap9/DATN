# Hồ sơ — xem, lọc, kiểm tra

> **Phần 12/22** · trước: [11-ho-so-import.md](11-ho-so-import.md) · mục lục: [README.md](README.md)

Sau khi import ([11-ho-so-import.md](11-ho-so-import.md)), người kiểm tra mở màn hình hồ sơ của **một dự án + một loại văn bản**:
xem bảng, lọc, mở từng hồ sơ (PDF bên trái qua `proxy-file`, form trường bên phải), sửa dữ liệu rồi bấm **Kiểm tra**.
Phạm vi xem / kiểm do Vận hành quyết định ([Phạm vi và phân việc](#phạm-vi-và-phân-việc)): nhân viên chỉ thấy văn bản mình giữ. Xoá hồ sơ và xuất Excel nằm ở [14-ho-so-xoa-xuat.md](14-ho-so-xoa-xuat.md).

## Các chức năng

| Endpoint (`api/construction/submission/...`) | Quyền | Việc |
|---|---|---|
| `GET paging` | `Function.Construction.Submission.View` | Danh sách phân trang + lọc; `customData` = các cột của bảng |
| `GET {id}` | `...Submission.View` | Chi tiết hồ sơ + form trường; `includePosition = true` thì có `position` / `totalItems` |
| `GET {id}/next` | `...Submission.View` | Hồ sơ kế tiếp trong bộ lọc (nút "Sau"), trả chi tiết như `GET {id}` |
| `GET {id}/previous` | `...Submission.View` | Hồ sơ liền trước trong bộ lọc (nút "Trước"), trả chi tiết như `GET {id}` |
| `GET count` | `...Submission.View` | `total`, `totalChecked`, `totalNotChecked`, `totalReturned` theo bộ lọc (`statusCheck` trống: `total` = tổng ba số) |
| `PUT check` | `Function.Construction.Submission.Check` | Sửa dữ liệu + chuyển `CHECKED` + ghi lịch sử (`id` hồ sơ nằm trong body) |
| `GET {id}/logs` | `...Submission.View` | Lịch sử kiểm tra, mới nhất trước |

Route có ràng buộc `{id:int}` để `paging`, `count`, `proxy-file` không khớp nhầm route `{id}`.

## Bộ lọc chung

Năm API đọc (và hai API QA ở [13-ho-so-qa.md](13-ho-so-qa.md)) nhận cùng bộ lọc query: `projectId`, `documentTypeId` (bắt buộc),
`statusCheck` (`0` chưa kiểm tra, `1` đã kiểm tra, `2` trả lại; bỏ trống = tất cả), `statusQa` (`0` / `1` / `2`, bỏ trống = tất cả), `keyword`,
`documentFieldId1` + `fieldValue1` / `isEmpty1`, `documentFieldId2` + `fieldValue2` / `isEmpty2`, `inPool`. Mọi API lọc qua **một** hàm `SubmissionQuery.ApplyFilter`,
nên `count.total` luôn bằng `paging.totalItems`, và vị trí, hồ sơ liền kề cũng khớp với danh sách.

- Thứ tự: `Submission.Id` tăng dần (= thứ tự import).
- `keyword`: chứa trong tên file, Hồ sơ hoặc Hộp; không phân biệt hoa thường (theo collation DB).
- `qaTicketId` (Task 18C): chỉ văn bản có dòng `SubmissionUser` Role `QA` thuộc phiếu đó. Người gọi phải xem được phiếu (luật ở
  [18-qa-cham-mau.md](18-qa-cham-mau.md#18c--phiếu-qa)), không thì `327`; áp cho cả paging, count, next / previous, chi tiết, tree, xuất Excel.
  `assignmentTicketId` (Task 25, mở từ "Phiếu của tôi"): chỉ văn bản có `SubmissionUser` Role `Data` thuộc phiếu đó; không kiểm người gọi.
- Cặp trường / giá trị: hồ sơ phải có `SubmissionData` của trường đó với `Data` **bằng đúng** giá trị đã trim. Thiếu một vế thì bỏ
  qua cặp đó. Có hai cặp thì phải thoả cả hai. `isEmpty1` / `isEmpty2` = lọc trường trống (Task 42A, luật + `400` / `311` ở
  [28-van-ban-dang-lam.md](28-van-ban-dang-lam.md#lọc-trường-trống)); văn bản đang làm gần nhất (`latest-working`) cũng ở file đó.
- `inPool = true`: chỉ văn bản **về pool** = `RETURNED` và không còn `SubmissionUser` Role `Data` ([23](23-chia-phieu.md#nối-vào-luồng-kiểm-tra--qa)).
  Data / QA (người bị giới hạn phạm vi) gửi lên thì bỏ qua. Nằm trong `ApplyFilter` nên số tab, ◀ ▶ và xuất Excel cũng theo lọc.
- Trước khi lọc: kiểm dự án / loại văn bản bằng một query; chỉ khi sai mới kiểm chi tiết để trả đúng mã `303` / `301` / `312`. Dự án `DONE` vẫn xem được.

## Danh sách

- `pageSize` phải từ `1` đến `200` (`SubmissionConst.MAX_PAGE_SIZE`), không nhận `-1` → `400`. `customData`: trường thuộc cấu hình
  dự án + loại văn bản và có `IsShowTableView = true`, sắp theo `OrderTableView`.
- Mỗi dòng (và chi tiết `GET {id}`, `next`, `previous`) có `statusCheck`, `statusQa`, `qaReason`, `returnCount` (số lần bị trả với người
  nhập đang giữ, `null` khi không ai giữ). Dòng danh sách thêm `isInPool` (luật như lọc `inPool`).
- Mỗi dòng có `holderUserName`: `UserName` người đang giữ Data của văn bản (`SubmissionUser` vai trò `Data`), `null` khi chưa giao hoặc người đó đã bị xoá
  (Task 58, FE dùng ở dialog xoá văn bản). Chỉ danh sách này có; `GET {id}`, `next`, `previous` không trả.
- Dòng danh sách có `signedDate` và `signingBatchId` (bản ký do lô ký theo dự án ghi, [10](10-lo-ky.md#ký-theo-dự-án); chưa ký thì `null`). `GET {id}/signed-url` (quyền `Submission.View`, cùng luật xem như chi tiết) trả link bản ký sống 15 phút, mở xem trong trình duyệt (`inline`), văn bản chưa ký → `353`.
- Mỗi dòng có `submissionDatas` theo thứ tự cột: `id`, `documentFieldId`, `data`, `indexRow`, `indexGoogleSheet` và `documentField`
  đầy đủ (khuôn `GetListDocumentFieldDto`, lấy **một lần** cho cả trang rồi gắn vào từng ô). Trường chưa có dữ liệu thì không có phần tử.

## Chi tiết và vị trí

- `fields`: **mọi** trường thuộc cấu hình dự án + loại văn bản của hồ sơ, sắp theo `OrderListView`, kể cả `IsShowListView = false`
  (FE tự ẩn) để gửi lại form không mất dữ liệu. Trường chưa có dữ liệu: `submissionDataId = null`, `data = ""`.
- Hồ sơ không tồn tại → `305`; hồ sơ thuộc dự án / loại văn bản khác bộ lọc → `319`.
- `versionDate` (chi tiết `GET {id}`, `next`, `previous`, `{id}/qa`): mốc phiên bản của hồ sơ, xem [Xung đột khi hai người cùng sửa](#xung-đột-khi-hai-người-cùng-sửa). `modifiedDate` / `modifiedBy` = lần sửa gần nhất, kể cả import Bổ sung / Ghi đè và OCR cả dự án có đổi ô (Task 122, cột "Sửa lúc" đổi theo); `modifiedUserName` = tên đăng nhập của `modifiedBy` (hộp gộp FE).
- `includePosition = false` (mặc định): `position`, `totalItems` là `null`. `true`: tính bằng một câu SQL; `position` đếm từ `1`,
  hồ sơ nằm ngoài bộ lọc thì `position = null`. FE chỉ cần xin vị trí một lần khi mở màn hình hoặc đổi bộ lọc, sau đó tự cộng / trừ 1.

## Hồ sơ liền kề

- Theo keyset: `next` = hồ sơ có `Id` nhỏ nhất lớn hơn `{id}` trong bộ lọc, `previous` ngược lại; nhanh như nhau ở đầu / cuối, không nhảy cóc.
- Hồ sơ `{id}` **không cần** thoả bộ lọc, cũng không cần còn tồn tại: kiểm xong hồ sơ hiện tại (ra khỏi lọc "chưa kiểm tra") vẫn đi tiếp được.
- Hết hồ sơ → `317` (FE tắt nút). Hai route riêng thay cho một route có tham số `direction`: không có giá trị sai để bắt `400`.

## Kiểm tra hồ sơ

Body: `{ id, projectId, documentTypeId, datas: [{ documentFieldId, data }], note }` (trước 2026-10-21 là `PUT {id}/check`, id ở route).

- Hồ sơ luôn chuyển sang `CHECKED`, kể cả đã `CHECKED` (tái kiểm tra) hoặc đang `RETURNED`. Mỗi lần bấm sinh đúng **một** `SubmissionLog` + **một** `AuditLog`, kể cả không sửa ô nào.
- `Description` của log: `Người dùng: {UserName} đã kiểm tra văn bản.`, `... đã tái kiểm tra văn bản.` hoặc `... đã kiểm tra lại văn bản bị trả lại.`. Log ghi trước khi đổi chữ vẫn giữ "hồ sơ", không migration dữ liệu.
- Hồ sơ bị trả lại: `StatusQa` về `0`, xoá `QaReason` để QA chấm lại. Tái kiểm tra hồ sơ đã QA mà sửa ≥ 1 ô cũng về `0` (log "… sửa N
  trường sau QA — cần QA lại.", 18C R9); không sửa ô nào thì giữ `StatusQa`. Dự án `ACCEPTING` + `QA_PASSED` thì giữ QA đạt (không về `0`, không vào đợt / phiếu, log "… giữ kết quả QA đạt.", Task 74.5). Kết quả trả thêm `statusQa` ([13-ho-so-qa.md](13-ho-so-qa.md)).
- Dữ liệu:
  - trường đã có dữ liệu → so sau `NormalizeImportValue` (bỏ khoảng trắng, U+200B, U+FEFF ở hai đầu, Task 77.9), khác thì ghi (cho phép xoá trắng; ô chỉ có ký tự vô hình lưu thành rỗng); giữ nguyên `IndexGoogleSheet`, `IndexRow`;
  - trường chưa có dữ liệu → giá trị rỗng thì bỏ qua, khác rỗng thì thêm mới (`IndexRow` = `OrderFieldImport`, `IndexGoogleSheet` rỗng);
  - trường không gửi lên → giữ nguyên.
- Lỗi, không ghi gì: hồ sơ không tồn tại `305`; sai dự án / loại văn bản `319`; dự án không tồn tại `303`; dự án `DONE` `316`, hết hạn `323`
  (**trừ SuperAdmin**); trường gửi trùng `318`; trường không thuộc cấu hình dự án + loại văn bản `311`; ghi chú quá 1000 ký tự `400`;
  giá trị trường dài quá 4000 ký tự sau khi trim `355` (kiểm trong entity `SubmissionData`, mọi chỗ ghi `Data` đều qua đây).
- `versionDate` bắt buộc (thiếu → `374` trong envelope, kiểm ở `EnsureVersionUnchanged`); lệch mốc hiện tại → `356`, không ghi gì ([Xung đột khi hai người cùng sửa](#xung-đột-khi-hai-người-cùng-sửa)); kết quả trả `versionDate` mới.
- `changedDataCount` = số ô sửa + số ô thêm; audit `Kiểm tra văn bản`, `Update` lưu `StatusCheck` và giá trị cũ / mới từng trường. Task 43A: log
  lưu thêm `ChangedDatas` = JSON `[{ documentFieldId, oldData, newData }]` theo thứ tự `SubmissionCheckPlan.Changes` (ô thêm `oldData = ""`, không sửa → `"[]"`, log trước 43A `null`).
- Task 40: mở transaction **trước** mọi luật, đọc văn bản `WITH (UPDLOCK, ROWLOCK)` (`EnsureSubmissionExistsForUpdateAsync`) giữ tới commit —
  Check / QA / Xoá cùng văn bản chạy lần lượt, request sau xét trên trạng thái đã commit (không còn ghi vào văn bản vừa bị xoá).
- Thứ tự khoá chung **cặp `ProjectDocumentType` → văn bản** (như Xoá / import / giao việc): mọi dự án (kể cả không QA, Task 77.11) gọi
  `LockPairBeforeSubmissionAsync` trước khi khoá dòng văn bản (timeout 5 giây → `812`), nên Check xếp hàng với import cùng cặp, ô vừa lưu không bị import ghi đè. Văn bản đang QA đạt khoá thêm dòng dự án sau văn bản (Task 106, [22](22-nghiem-thu-du-an.md#giới-hạn)) để Hoàn tất không chốt Xong trước khi Check commit.
- Lưu ý: Check khoá văn bản trước rồi mới khoá cặp ở `AssignCheckedToQaAsync` → đua với Xoá (khoá cặp trước) thành deadlock, Xoá nhận
  500 ở 10/10 vòng → nguyên nhân: hai luồng khoá ngược chiều → mọi thao tác cần cả hai khoá phải lấy cặp trước, văn bản sau
  (kiểm thật 20/11: 0/28 vòng lỗi sau khi sửa). Deadlock còn sót ở chỗ khác trả `423`, xem [06-shared](../architecture/06-shared.md).
- Một transaction (Task 25): lưu `Submission`, `SubmissionData`, `SubmissionLog`, `AuditLog` → `AssignCheckedToQaAsync` (kiểm lại người giữ `820`; dự án không QA thì xét `DONE` phiếu Data, không giao QA) → lưu → (dự án không QA, Task 28: tự vào nghiệm thu khi văn bản cuối được kiểm, [22](22-nghiem-thu-du-an.md#tự-chuyển-trong-reviewqa--check--delete)) → commit; lỗi ở đâu cũng không ghi gì.
- Sau khi kiểm, import overwrite với `overwriteChecked = false` bỏ qua hồ sơ này.

## Xung đột khi hai người cùng sửa

Check gửi **toàn bộ** trường nên người lưu sau sẽ ghi đè sạch phần người trước vừa sửa; QA có thể chấm trên bản đã cũ. Task 122A chặn bằng mốc phiên bản:

- `versionDate` = ngày lớn nhất trong `Submission.ModifiedDate` và `ModifiedDate ?? CreatedDate` của mọi `SubmissionData` chưa xoá của hồ sơ; không có ngày nào thì lấy `Submission.CreatedDate`
  (`SubmissionDomainService.GetVersionDate`). Từ Task 122 import / OCR cũng ghi `Submission.ModifiedDate` (`MarkDataModified` / `MarkDataModifiedAsync`), mốc gộp vẫn giữ cho dữ liệu cũ.
  `FillFieldsAndPositionAsync` tính từ danh sách ô đã đọc sẵn, không thêm câu SQL.
- `PUT check` và `PUT qa` bắt buộc gửi lại đúng `versionDate` lúc mở hồ sơ (JSON giữ 7 chữ số lẻ giây, so chính xác). Server đọc ô **dưới khoá văn bản** rồi so (`EnsureVersionUnchanged`);
  khác → `356` "Văn bản vừa được người khác cập nhật, hãy tải lại để xem bản mới", không ghi gì. Admin sửa hộ đi cùng đường Check nên cũng được bảo vệ.
- Thứ tự lỗi: các lỗi quyền / trạng thái đứng trên (`305`, `319`, `820`, `826`, `316`, `323`…) ra trước `356`. Ở `PUT qa` `356` đứng trước luật chấm (`EnsureReviewableAsync`).
- Thay đổi chỉ về **trạng thái** (QA vừa trả hồ sơ, `Submission.ModifiedDate` đổi, dữ liệu không đổi) cũng ra `356`: người lưu nên thấy chip trường sai trước khi lưu tiếp.
- Kết quả `PUT check` / `PUT qa` trả thêm `versionDate` mới (tính lại sau khi ghi) để lưu tiếp mà không phải tải lại chi tiết.
- Xoá hồ sơ đang mở vẫn `305`. Không khoá thêm, không bảng mới, không SignalR.

## Phạm vi và phân việc

Luật phân việc thuộc Operation: Thi công chỉ gọi `ISubmissionAssignmentService` (implement `SubmissionAssignmentService`, Task 25, thân
Task 15); implement được `SaveChanges`, không mở / commit transaction. Không gọi ở xuất Excel (chỉ Admin / Leader dự án).
Lỗi: `820` không giữ văn bản / đã bị gỡ khỏi cặp, `826` người nhập kiểm lại văn bản đã QA đạt, `812` chờ khoá cặp quá 5 giây. Luật đủ ở
[23-chia-phieu.md](23-chia-phieu.md#nối-vào-luồng-kiểm-tra--qa). `SubmissionUser` có cờ xoá mềm từ Task 29 nhưng chỉ bật khi Admin
xoá dự án ([25](25-xoa-du-an-danh-sach-cap.md)); về pool / gỡ thành viên vẫn xoá cứng dòng người giữ.

| Method | Gọi ở |
|---|---|
| `ResolveRestrictedUserIdAsync` (khác `null` = chỉ văn bản có `SubmissionUser.UserId` này) | `paging`, `count`, `next` / `previous`, `tree`, `field-values`, `qa/paging`, vị trí ở `{id}` / `{id}/qa`; Task 40 (chốt 14/11): `logs` dự án, `summary`, `qa-stats/summary`, `qa-stats/fields`, `qa-stats/entry-users` — Data / QA chỉ tính văn bản mình đang giữ ([17](17-thong-ke-qa.md)) |
| `EnsureCanViewAsync` (nạp hồ sơ trước) | `{id}`, `{id}/qa`, `{id}/logs`, `{id}/qa-logs`, `{id}/timeline` |
| `EnsureCanCheckAsync` · `AssignCheckedToQaAsync` | `check`: trước khi dựng kế hoạch · sau lần lưu đầu, trong transaction |
| `ApplyQaResultToAssignmentAsync` | `qa`: sau lưu log QA + trường sai, trước chốt phiếu FULL và tự nghiệm thu ([13](13-ho-so-qa.md)) |

## Lịch sử kiểm tra

Phân trang, sắp `CreatedDate` rồi `Id` giảm dần; mỗi dòng có `userName`, `fullName` (join bảng `Users` lúc đọc), `oldStatus`, `newStatus`,
`description`, `note`, `changedDataCount`. `totalItems` là tổng thật. Hồ sơ không tồn tại → `305`.

## Tra cứu và thống kê

Bốn API chỉ đọc, quyền `Function.Construction.Submission.View`, không audit; dự án / loại văn bản sai → `303` / `301` / `312`.

| Endpoint | Việc |
|---|---|
| `GET field-values?documentFieldId=` + bộ lọc chung | Giá trị khác nhau của một trường cho dropdown lọc: `[{ value, submissionCount }]`, sắp theo `value`, tối đa 200 (`FIELD_VALUE_MAX_ITEMS`), bỏ ô rỗng |
| `GET tree` + bộ lọc chung | Cây Hồ sơ → Hộp: `{ profileRanges: [{ profileRange, count, boxes: [{ box, count }] }], total }`, `count` = `total`, `totalNotChecked`, `totalChecked`, `totalReturned`, `totalQaPassed`, `totalQaFailed` |
| `GET logs` | Lịch sử kiểm tra cả dự án + loại văn bản: lọc `userId`, `oldStatus`, `fromDate`, `toDate`; mỗi dòng như `{id}/logs` + `fileName`, `profileRange`, `box` |
| `GET summary` | Tiến độ: số hồ sơ theo `StatusCheck` / `StatusQa`, `checkedPercent`, `totalFields`, `totalChargeableFields`, `totalFilledCells`, `totalChargeableFilledCellsOfChecked` |

- `field-values`: `keyword` tìm **trong giá trị** (không phải tên file); lọc liên hoàn — bỏ cặp lọc của chính trường đang lấy, vẫn qua
  **một** `ApplyFilter` (tham số `includeKeyword`, `excludedDocumentFieldId`). Trường không thuộc cấu hình → `311`.
- `tree`: một câu `GROUP BY (ProfileRange, Box)`, cây dựng trong bộ nhớ (Hộp cộng lên Hồ sơ, lên tổng) nên tổng mọi nút = `count.total`.
  Sắp **chuỗi** (`Hộp 10` trước `Hộp 2`); Hồ sơ / Hộp rỗng giữ `""`.
- `logs`: lọc `oldStatus` (`0` kiểm tra lần đầu, `1` tái kiểm tra, `2` kiểm tra lại hồ sơ bị trả lại) thay cho `newStatus` của spec — `NewStatus`
  luôn là `1`. `toDate` tính trọn ngày; `fromDate > toDate` → `400`. Tên file lấy `IgnoreQueryFilters` nên hồ sơ đã xoá vẫn thấy tên.
  Index `SubmissionLog (ProjectId, DocumentTypeId, CreatedDate)`, migration `Add_SubmissionLog_ProjectIndex`.
- `summary`: ô chỉ tính trường thuộc cấu hình, `Data` khác rỗng, hồ sơ chưa xoá; ô tính tiền = trường có cờ `IsChargeable` của dòng cấu hình dự án ([24](24-don-gia-tien-cong.md) K1) của hồ sơ `CHECKED`
  (hồ sơ trả lại không tính). Không tính tiền (cần đơn giá theo người — module phân công). `checkedPercent` làm tròn 2 số lẻ, chưa có hồ sơ → `0`.

## Đã kiểm thực tế

Ngày 2026-10-19, API thật bằng `admin` sau migration `Add_SubmissionLog` — 18/18 đạt: không token `401`; `paging` / `count` có / không lọc trả rỗng đúng,
EF dịch được `EXISTS` và câu đếm gộp; `pageSize` `0` / `-1` / `500` → `400`; `303`, `301`, `312`; id không tồn tại → `305`; neighbor → `317`; `direction` sai → `400`.

Cùng ngày, 6 hồ sơ + 3 trường chèn bằng SQL (gắn `ZZTEST`, đã xoá sạch), sau khi gộp import vào `SubmissionService` — 35/35 đạt:

- Đọc: trang 3; lọc `statusCheck`, một / hai cặp trường, keyword; cột theo `OrderTableView`; `count`; `position` / `totalItems` đúng, `null` khi hồ sơ
  ngoài lọc; `319`; neighbor có lọc đi hết 5 hồ sơ rồi `317`; thiếu `View` → `403`.
- Kiểm tra: sửa một ô, tái kiểm + xoá trắng, thêm ô, kiểm không sửa (`changedDataCount = 0` vẫn sinh log); `311`, `318`, `319`, `305`, ghi chú 1001 ký tự
  → `400`; thiếu `Check` → `403`; dự án `DONE`: người thường `316`, SuperAdmin sửa được.
- Rollback: gắn tạm `CHECK` constraint làm insert `SubmissionLog` lỗi → `500`, dữ liệu và `ModifiedBy` giữ nguyên, không log; lịch sử, `AuditLog` 5 dòng, Swagger 13 route đúng.

Sau khi tách `neighbor` thành `{id}/next`, `{id}/previous` — 20/20 đạt: đầu / cuối `317`; lọc; đi từ hồ sơ ngoài lọc / id không tồn tại; hai chiều; `303`, `301`, `312`; `403`; `neighbor` → `404`.

Tra cứu và thống kê, 2026-10-22 trên `test-data-ho-so.sql` — 37/37 đạt: `field-values` đủ giá trị, số đếm, sắp, keyword không phân biệt hoa thường, lọc liên hoàn,
`311` / `303` / `312`; `tree` tổng = `count.total`; `logs` lọc `userId`, `oldStatus`, trọn ngày, `400`, trang 2, hồ sơ đã xoá; `summary` khớp SQL tay; `401`, `403`.

Task 25, 2026-11-12 (25 hồ sơ × 4 trường + phiếu Data 20 văn bản, `ZZTEST25`, đã xoá) — đạt hết: 109 API đọc + xuất Excel giống hệt bản gốc; `assignmentTicketId` ra
20 / 25; Check, QA lưu đúng; `337` người ngoài và Leader `IsActive = 0`; thân tạm Resolve trả D1 → chỉ văn bản D1 giữ, lỗi phân việc rollback cả Check và log QA.

Đo trên 20.000 hồ sơ × 30 trường (600.000 ô, 13.334 log, gắn `ZZPERF`, đo xong đã xoá), API chạy build Debug, SQL Server 2022 Docker, trung vị 7 lần
gọi cả HTTP. Một request nhẹ (`count` 16 hồ sơ) đã tốn ~136 ms (≈ 5 lượt đi – về: `[Permission]`, kiểm dự án, query) nên mục tiêu < 50 ms không đạt được ở môi trường này:

| API | Đo | Mục tiêu | API | Đo | Mục tiêu |
|---|---|---|---|---|---|
| `field-values` không lọc (135 giá trị) | **1.235 ms** | < 300 | `tree` không lọc / lọc | 227 / 205 ms | < 200 |
| `field-values` lọc `statusCheck` + keyword | 319 ms | < 300 | `logs` trang 50 / lọc 7 ngày | 242 / 181 ms | < 50 |
| `field-values` 18.000 giá trị, lấy 200 | 344 ms | < 300 | `summary` | 382 ms | < 500 |

`summary` lúc đầu 4.528 ms (3,4 triệu logical reads); lọc `Submission` theo dự án trong join, `GROUP BY (DocumentFieldId, StatusCheck)` rồi cộng trong bộ nhớ → ~13.000 reads.

## Giới hạn

- Lưu ý: `SubmissionData.Data` là `nvarchar(4000)` (`SubmissionConst.FIELD_DATA_MAX_LENGTH`, migration `Limit_SubmissionData_Data_Add_Log_UserId_Index`):
  `field-values` gộp / sắp trên kiểu thường thay vì `nvarchar(max)` (đo tay trước đây ~1 s → 114 ms, cần đo lại trên DB thật sau `database update`).
  Không dùng `CAST` trong code. Giá trị dài quá 4000 ký tự bị chặn khi ghi (`355`, xem mục Dữ liệu); đừng thêm index / `INCLUDE` cột `Data` (xem dưới).
- Lưu ý: Số đo import lớn (Thêm mới 20.000 / 50.000 / 100.000 dòng, Ghi đè, Bổ sung) ở [36](36-tac-vu-nen.md#watchdog-và-dọn): Thêm mới 100.000 dòng Google hết 33,5 s.
- Lưu ý: Lọc theo giá trị trường phải đọc cột `SubmissionData.Data` (`nvarchar(4000)`, quá trần khoá index 1.700 byte nên không index được) cho từng hồ sơ trong phạm vi lọc.
  Đừng thêm index / `INCLUDE` cột này: nhân đôi dung lượng và làm chậm bulk import. Nếu đo thấy chậm thì tính cột băm có index.
- Lưu ý: Kiểm tra tốn 8 lượt đi – về DB (6 luồng chính + vai trò + `UserName`, token không có tên — đã chốt giữ), Task 25 thêm mở / commit transaction.
  Nạp hồ sơ (`305`, `319`) chạy **trước** nên lỗi sớm không tốn thêm; cộng chi phí `[Permission]` ([02-phan-quyen.md](02-phan-quyen.md)).
- Lưu ý: `Description` lưu `UserName` **lúc kiểm**; đổi tên đăng nhập sau đó mô tả cũ giữ nguyên, còn `userName` / `fullName` khi đọc là tên hiện tại.

> **Tiếp:** [13-ho-so-qa.md](13-ho-so-qa.md) — QA hồ sơ đã kiểm tra, trả lại hồ sơ không đạt, lịch sử QA.
