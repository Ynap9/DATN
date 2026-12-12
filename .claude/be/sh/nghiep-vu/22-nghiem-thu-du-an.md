# Nghiệm thu dự án (Construction)

> **Phần 22/22** · trước: [21-thanh-vien-du-an.md](21-thanh-vien-du-an.md) · mục lục: [README.md](README.md)

Task 23 (2026-11-11): dự án đi `DOING` (đang triển khai; `DEPLOYING` gộp vào từ Task 38) → `ACCEPTING` (đang nghiệm thu) → `DONE`. Tự vào nghiệm thu khi văn bản
cuối cùng QA đạt — dự án không QA (Task 28, `Project.IsQaEnabled`, [07](07-du-an.md#có--không-qa--isqaenabled)): khi văn bản cuối
được kiểm; Admin cho qua khi chưa đủ điều kiện (lý do tuỳ chọn). Đang nghiệm thu thì khoá import. Bằng chứng nằm trong `AuditLog`.

## Case đã chốt

| # | Case | Chốt |
|---|---|---|
| 23.1 | Ai chuyển sang `ACCEPTING` khi đủ | **Tự động** khi văn bản cuối cùng QA đạt (không QA: được kiểm) + người có quyền bấm tay |
| 23.2 | "Đủ điều kiện" — dự án có QA | Mọi văn bản chưa xoá của dự án đã `CHECKED` **và** `QA_PASSED`, dự án có ≥ 1 văn bản |
| 23.2 | "Đủ điều kiện" — dự án không QA | Mọi văn bản chưa xoá đã `CHECKED` (không xét `StatusQa`), dự án có ≥ 1 văn bản |
| — | Chưa đủ | Chỉ Admin / SuperAdmin cho qua (`isForced`). Bắt đầu và hoàn tất: lý do **tuỳ chọn** (có thì ≤ 1000 ký tự; Task 28 bỏ bắt buộc ở hoàn tất) |
| — | Ai bấm tay | Bắt đầu / hoàn tất: Admin / SuperAdmin mọi dự án, Leader chỉ dự án mình đang là Leader (≥ 1 loại văn bản, `ProjectMember` `IsActive`). Trả về: **chỉ Admin** |
| — | Dự án 0 văn bản | **Chặn hẳn** (`340`), kể cả Admin `isForced` |
| 23.3 | Khoá gì khi `ACCEPTING` | Khoá import (`341`); kiểm tra / QA vẫn làm (làm nốt, sửa lỗi nghiệm thu) |
| — | Văn bản của loại văn bản đã gỡ khỏi dự án | **Tính hết** — không lọc theo `ProjectDocumentType` |
| — | Chế độ QA `SAMPLE` | Vẫn đòi mọi văn bản `QA_PASSED`; để Task 18D quyết lại (lưu ý: dưới) |

## Chuyển trạng thái

| Thao tác | Từ | Sang | Điều kiện |
|---|---|---|---|
| Tự chuyển (trong `PUT submission/qa`) — dự án có QA | `DOING` | `ACCEPTING` | Kết quả QA là Đạt và dự án đủ điều kiện |
| Tự chuyển (trong `PUT submission/check`) — dự án không QA | `DOING` | `ACCEPTING` | Dự án đủ điều kiện sau lần kiểm |
| Tự chuyển (trong `DELETE submission`, Task 32) — mọi dự án | `DOING` | `ACCEPTING` | Xoá đúng văn bản cuối còn chặn; xoá hết văn bản thì không |
| `POST {id:int}/acceptance/start` | `DOING` | `ACCEPTING` | Đủ, hoặc Admin `isForced` (lý do tuỳ chọn) |
| `POST {id:int}/acceptance/finish` | `ACCEPTING` | `DONE` | Đủ, hoặc Admin `isForced` (lý do tuỳ chọn) |
| `POST {id:int}/acceptance/reopen` | `ACCEPTING` | `DOING` | Chỉ Admin, bắt buộc lý do; đồng bộ cấu hình trường dự án (Task 109, xem dưới) |
| `POST {id:int}/acceptance/expire` | `ACCEPTING` | `EXPIRED` | Chỉ Admin, `EndedAt` trước hôm nay giờ VN, bắt buộc lý do (Task 74.3); đồng bộ như reopen |

Không bao giờ tự sang `DONE`, không tự hạ `ACCEPTING` về `DOING`, job hạn dự án không chuyển `ACCEPTING` sang `EXPIRED` ([15](15-han-du-an.md)). Chỉ tự chuyển ở `ReviewQa` (có QA) hoặc `Check` (không QA), mỗi
loại dự án một chỗ: xoá văn bản cuối cùng chưa xong không tự chuyển — bấm "Bắt đầu" (lúc đó đã đủ, không cần lý do).

`PUT project/{id}` **không** được vào / ra `ACCEPTING`, vào / ra `DONE` (`342` "Dùng chức năng nghiệm thu", kiểm trong `Project.Update`; Task 70 chặn thêm đi ra khỏi `DONE`: dự án Xong gửi `status` khác `4` → `342`).
Giữ nguyên `status` (kể cả `ACCEPTING` / `DONE`) để sửa tên, ngày… vẫn được; `EXPIRED` → `DOING` vẫn như cũ.

## API

Gốc `api/v1/construction/project`.

| Endpoint | Quyền | Body |
|---|---|---|
| `GET {id:int}/acceptance` | `Function.Construction.Project.View` | — |
| `POST {id:int}/acceptance/start`, `.../finish` | `Function.Construction.Project.Accept` | `{ isForced, reason }` |
| `POST {id:int}/acceptance/reopen`, `.../expire` | `Function.Construction.Project.Accept` | `{ reason }` |
| `GET {id:int}/acceptance/report` | `Function.Construction.Project.View` | — (trả file PDF, [Biên bản](#biên-bản-nghiệm-thu-pdf--task-34)) |

`GET acceptance` từ Task 30: người không thuộc dự án (không phải Admin, không có `ProjectMember` chưa gỡ) → `303`; Leader / Data / QA
của dự án xem **đủ như nhau** (cùng số liệu, chỉ `canForce` khác Admin) vì nhân viên cũng cần biết tiến trình dự án
([07](07-du-an.md#phạm-vi-xem--task-30)). Ba API chuyển trả lại đúng dữ liệu `GET acceptance` sau khi chuyển; sau commit `start` / `finish` / `reopen` phát `ACCEPTANCE_STARTED` / `_DONE` / `_REOPENED` cho Leader dự án + Admin trừ người bấm (người có `Accept`, không riêng Admin), `expire` không phát. `GET` trả `ViewProjectAcceptanceDto`: `projectId`, `projectName`,
`status`, `isReady`, `canForce` (người gọi là Admin / SuperAdmin), `documentTypes` (mỗi loại văn bản một dòng), `total` (dòng tổng),
`lastTransition`. Mỗi dòng (`GetListProjectAcceptanceSummaryDto`): `documentTypeId`, `documentTypeName`, `isRemoved`,
`totalSubmissions`, `totalNotChecked`, `totalChecked`, `totalReturned`, `totalQaNotReviewed` / `totalQaPassed` (chỉ đếm trong
`CHECKED`), `totalQaFailed`, `qaPassedPercent` (= QA đạt / tổng, 1 chữ số thập phân). Loại đã gỡ mà còn văn bản vẫn hiện
(`isRemoved = true`, xếp cuối) để dòng tổng bằng tổng các dòng. Tỉ lệ lỗi theo trường: dùng API thống kê QA
([17-thong-ke-qa.md](17-thong-ke-qa.md)).

## Luật và mã lỗi

Thứ tự kiểm trong `ProjectService`: dự án không có `303` → người gọi (`EnsureCanAcceptAsync`: không phải Admin và không là Leader
đang hoạt động của dự án → `337`; reopen `EnsureCanReopen`: không phải Admin → `400` "Chỉ Admin được trả dự án về đang triển khai") → sai
trạng thái nguồn `342` (entity `StartAcceptance` / `FinishAcceptance` / `ReopenFromAcceptance`) → đếm rồi `EnsureAcceptanceAllowed`:

| Tình huống | Kết quả |
|---|---|
| Dự án 0 văn bản | `340` "Dự án chưa có văn bản nào" — kể cả Admin `isForced` |
| Đủ điều kiện | Qua; bỏ qua cờ `isForced`, không bắt lý do (gửi kèm thì lưu bản đã trim) |
| Chưa đủ, không `isForced` — có QA | `340` "Còn {a} văn bản chưa kiểm, {b} văn bản chưa QA đạt" |
| Chưa đủ, không `isForced` — không QA | `340` "Còn {a} văn bản chưa kiểm" |
| Chưa đủ, `isForced`, không phải Admin | `400` "Chỉ Admin được cho phép khi chưa đủ điều kiện" |
| `reopen` lý do sau trim ngoài 10–1000 ký tự | `400` "Lý do phải từ 10 đến 1000 ký tự" (chỉ còn reopen bắt buộc lý do) |
| `start` / `finish` gửi lý do dài quá 1000 ký tự | `400` "Lý do tối đa 1000 ký tự"; rỗng / toàn khoảng trắng → lưu `null` |

`a` = văn bản chưa `CHECKED` (gồm trả lại), `b` = đã `CHECKED` nhưng chưa `QA_PASSED` — tách rời, không đếm trùng
(`ProjectAcceptanceBlockers`, một câu `GROUP BY` ở `ProjectRepository.CountAcceptanceBlockersAsync`). Repository nhận thêm cờ
`isQaEnabled` của dự án đã nạp; `IsReady` bỏ `b` khi không QA — luật nằm trong record ở domain, mọi chỗ gọi cùng một kết quả.
`341` "Dự án đang nghiệm thu, không import được": `Project.EnsureImportable`, kiểm trước `313` / `323`.

## Tự chuyển trong `ReviewQa` / `Check` / `Delete`

`ReviewQa` (có QA): sau khối chốt phiếu FULL, chỉ khi kết quả là Đạt. `Check` (không QA, Task 28): sau `AssignCheckedToQaAsync` +
`SaveChanges`, trước commit, chỉ khi `!project.IsQaEnabled`. `Delete` (Task 32): sau lưu xoá + `ReleaseDeletedSubmissionsAsync`, không
điều kiện. Cả ba trong **cùng transaction**, gọi chung
`ProjectDomainService.TryStartAcceptanceAsync` (đếm theo cờ của `project`) — dự án `DOING` → khoá dòng `Project`
(`ProjectRepository.LockAsync`, `UPDLOCK, HOLDLOCK`) → đếm → đủ thì `TryStartAcceptanceAsync` (UPDATE có điều kiện trạng thái) trả `1`
mới gọi `project.StartAcceptance`, rồi ghi audit `IsAutomatic = true`, người ghi = người vừa QA / kiểm / xoá. Khối này là private
`SubmissionService.TryStartAcceptanceAutomaticallyAsync` (trả `bool`), mỗi chỗ gọi giữ điều kiện riêng. Cờ đã chuyển mang ra ngoài transaction: sau commit phát `ACCEPTANCE_STARTED` ([37](37-thong-bao.md)) cho Leader dự án + Admin, không gửi người thực hiện → câu "Tự động", Leader / Admin vừa bấm vẫn nhận.

Bẫy: DB bật `READ_COMMITTED_SNAPSHOT`, nên hai request QA đạt **song song** hai văn bản cuối cùng thấy văn bản kia "chưa đạt" và
**không ai** chuyển (đã tái hiện 1/3 vòng trên DB dev). Khoá dòng dự án trước khi đếm buộc request sau chờ request trước commit;
đừng bỏ khoá hay dời việc đếm lên trước khoá. UPDATE có điều kiện giữ đúng 1 request chuyển.

## Audit — bằng chứng nghiệm thu

Action `Bắt đầu nghiệm thu` / `Hoàn tất nghiệm thu` / `Trả dự án về đang triển khai` / `Chuyển hết hạn khi nghiệm thu` (`AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_*`), type
`Update`. `oldData { ProjectId, Status }`; `newData { ProjectId, Status, IsForced, IsAutomatic, Reason, Summary }` — `IsForced = !IsReady`
lúc chuyển, `Summary` = dòng tổng của `GET` lúc chuyển. `GET acceptance` đọc audit mới nhất để ra `lastTransition` (`action`,
`createdDate`, `userName`, `fullName`, `oldStatus`, `newStatus`, `isForced`, `isAutomatic`, `reason`).

Lưu ý: Lịch sử nghiệm thu (timeline + biên bản PDF) lọc audit theo **đúng chuỗi** `Action`. Task 38 đổi chữ reopen từ "Trả dự án về đang
làm" sang "đang triển khai" ⇒ dòng cũ biến khỏi lịch sử. DB nào còn dòng cũ thì chạy tay `UPDATE core.AuditLog SET Action = N'Trả dự án
về đang triển khai' WHERE Action = N'Trả dự án về đang làm'`; đừng thêm hằng chữ cũ vào code (chốt 2026-11-19).

Lưu ý: `AuditLog` không có cột `ProjectId`: lần chuyển gần nhất lọc `NewData LIKE '{"ProjectId":<id>,%'`. `ProjectId` **phải** là trường
**đầu tiên** của `newData` (serializer PascalCase của `AuditLogUtils`); thêm trường lên trước là `lastTransition` thành `null`.

## Chuyển Hết hạn khi nghiệm thu — Task 74

Job hạn dự án không còn đổi `ACCEPTING` sang `EXPIRED` ([15](15-han-du-an.md)). `POST {id}/acceptance/expire` (`ExpireAcceptance`) kiểm: dự án `303` → không phải Admin / SuperAdmin
`400` "Chỉ Admin được chuyển dự án sang Hết hạn" (Leader mặc định không có key `Accept` nên `403`) → `Project.ExpireAccepting`: không `ACCEPTING` `342` "Chỉ chuyển Hết hạn khi dự án
đang nghiệm thu", `EndedAt` chưa trước hôm nay giờ VN `342` "Dự án chưa quá ngày kết thúc" → lý do 10–1000 ký tự `400`. `PUT project` vẫn không chọn tay `EXPIRED`. Audit
`Chuyển hết hạn khi nghiệm thu`: `newData { ProjectId, Status, IsForced = false, IsAutomatic = false, Reason, RemovedFieldCount, ChangedFieldCount, AddedFieldCount }` (không `Summary`), có trong `AcceptanceActions` của `ProjectQuery` nên hiện ở
`lastTransition` và biên bản PDF (Cách chuyển "Admin chuyển Hết hạn"). Sau đó như `EXPIRED` do job: gia hạn (Task 68) → `DOING`, bắt đầu nghiệm thu lại; phiếu, văn bản không đổi.

Lưu ý: Reopen và Chuyển Hết hạn đồng bộ cấu hình trường dự án trong cùng transaction (`ProjectDomainService.SyncDocumentFields` rồi `AddMissingDocumentFieldsAsync`): dòng của
trường đã xoá bị xoá mềm, cờ Tính tiền dòng còn lại theo trường, bù trường thiếu; audit có `RemovedFieldCount`, `ChangedFieldCount`, `AddedFieldCount`. `DONE` không đồng bộ ([06](06-truong-van-ban.md)).

## Biên bản nghiệm thu (PDF) — Task 34

`GET {id:int}/acceptance/report` (2026-11-14) sinh PDF A4 dọc từ số liệu đang có, mỗi lần gọi dựng lại; **không** lưu MinIO, **không** audit,
**không** đổi trạng thái. Không có số trang, chấm mẫu bên nghiệm thu, ô chữ ký / con dấu, ký số biên bản.

- Thứ tự kiểm: dự án không có `303` → người ngoài dự án `303` (`EnsureViewableAsync`, cùng thông báo) → không phải Admin / Leader đang hoạt động
  của dự án `337` (`EnsureCanAcceptAsync`, cùng người được bấm nghiệm thu; Data / QA cũng `337`) → dự án không `ACCEPTING` / `DONE` → `400`
  "Chỉ xuất biên bản khi dự án đang nghiệm thu hoặc đã xong" (`Project.EnsureAcceptanceReportable`).
- Nội dung: tiêu đề "BIÊN BẢN NGHIỆM THU DỰ ÁN" + tên dự án; thời gian dự án (`dd/MM/yyyy`, trống "—"), trạng thái, có / không QA, thời điểm
  xuất, họ tên người xuất; bảng theo loại văn bản + dòng Tổng; bảng **mọi** lần chuyển nghiệm thu cũ → mới (`ProjectQuery.FindAcceptanceTransitions`,
  cùng điều kiện lọc audit với `lastTransition`).
- Bảng loại văn bản: Loại văn bản | Số hồ sơ | Đã kiểm | Số ô có dữ liệu | QA đạt | QA không đạt | Tỷ lệ QA đạt (%) — số lấy từ
  `FindAcceptanceSummary` nên khớp `GET acceptance`; dự án không QA bỏ 3 cột QA; loại đã gỡ còn văn bản thêm hậu tố " (đã gỡ)", xếp cuối.
- "Số ô có dữ liệu" (`FindAcceptanceFilledFieldCounts`): ô trim khác rỗng của trường `IsChargeable` chưa xoá, trên văn bản **đã kiểm** chưa xoá
  (cùng luật đếm ô của Task 30).
- Bảng chuyển: Thời điểm | Hành động | Người (họ tên, trống thì tài khoản; tự động "Hệ thống") | Cách chuyển ("Tự động" / "Admin trả về" cho
  reopen / "Admin cho phép khi chưa đủ" khi `IsForced` / "Đủ điều kiện") | Lý do (trống "—").
- Vẽ PDF qua `IPdfExternal` ([../architecture/05-infrastructure-external.md](../architecture/05-infrastructure-external.md)); service không gọi PDFsharp.

## Đã kiểm thực tế

Ngày 2026-11-11 trên DB dev (`ZZTEST23`, đã xoá): bấm tay **48/48** — `GET` đúng số từng loại và tổng, `canForce` theo Admin / Leader;
`340` (kèm số), `341`, `342`, `303`, `400`, `401`; force có lý do → audit `IsForced`; `ACCEPTING` vẫn kiểm / QA được; loại đã gỡ vẫn chặn.
Tự chuyển **15/15**: văn bản cuối → `ACCEPTING` + 1 audit, `EXPIRED` không chuyển; 6/6 vòng QA song song hai văn bản cuối → đúng 1 audit.
Sau khi siết quyền **55/55** + **15/15**: Leader chưa là Leader / tắt → `337`; Leader reopen → `400`; dự án rỗng force → `340`. Ngày 2026-11-12 lý do tuỳ chọn **10/10**: force không lý do → `Reason: null`; 1001 ký tự → `400`.
Ngày 2026-11-13 (Task 28, dự án tạm `ZZTEST28B` / `C`, xoá sạch) — điều kiện + lý do **18/18**: không QA kiểm 2/3 → `340` "Còn 1 văn
bản chưa kiểm", kiểm hết (kể cả QA chưa chấm / không đạt) → đủ; có QA giữ vế QA; hoàn tất force không lý do → `DONE`, audit `Reason`
`null`; `ok` → `ok`; 1001 ký tự → `400`; reopen không lý do vẫn `400`. Tự chuyển ở `Check` **12/12** + rollback **2/2**: văn bản cuối →
`ACCEPTING`, 1 audit, người ghi = người kiểm; kiểm lại khi `ACCEPTING` không thêm audit; có QA kiểm hết không chuyển, QA đạt cuối vẫn
chuyển; 3/3 vòng kiểm song song hai văn bản cuối → đúng 1 audit; ném lỗi tạm sau khối tự chuyển → không lưu gì.
Ngày 2026-11-14 (Task 32, `ZZTEST32` đã dọn): `Check` / `ReviewQa` sau khi gom khối vẫn chuyển đúng; `Delete` văn bản cuối còn chặn (có
và không QA) → `ACCEPTING` + audit, `lastTransition` đúng; đang `ACCEPTING`, còn chặn, xoá hết văn bản → không đổi; `325` → không lưu gì.
Ngày 2026-11-14 (Task 34, `ZZTEST34` đã dọn) — biên bản **36/36**: `DOING` / `EXPIRED` → `400`; force → reopen → tự chuyển → hoàn tất,
PDF `DONE` đúng 4 dòng chuyển; bảng loại văn bản + Tổng khớp `GET acceptance`, số ô khớp đếm tay; Leader tắt / Data / QA `337`, người ngoài
`303`; dự án không QA không có cột QA; 61 lần chuyển → 7 trang, lặp tiêu đề; 5 request song song đều trả PDF. 2026-12-11 (DB chung, `ZZTEST145`
đã xoá) đủ vòng trên màn: `340` kèm số, Leader `403`, cho qua có lý do, mở lại < 10 ký tự `400`, tự chuyển, Hoàn tất, tải PDF. Xen ký số lô: chờ token.
Task 74 (2026-11-28, API thật + SMTP giả, `ZZTEST74*` đã dọn): job với 74A `DOING` hết hôm qua / 74B, 74C `ACCEPTING` (hết hôm qua / còn 2 ngày) → 74A `EXPIRED`, 74B / 74C giữ `ACCEPTING`;
`expire`: Leader `403`, user gán `Accept` `400`, 74C / 74A `342`, lý do 5 ký tự `400`, Admin 74B → `EXPIRED` + audit + `lastTransition`, gia hạn → `DOING`, PDF có dòng mới; `PUT status = 5` `342`.
Task 104 (2026-12-04, LocalDB riêng bật RCSI, đã xoá; giữ khoá `core.AuditLog` 8 giây để hai lượt chen nhau): trước khi sửa, chấm Không đạt + Hoàn tất
không ép đều `200`, dự án `DONE` còn văn bản `2 / 2`. Sau khi sửa **9/9**: chấm trước → Hoàn tất `340`; Hoàn tất trước → Admin thường `316`, SuperAdmin
vẫn chấm được; 120 lượt Đạt / Không đạt song song 2 loại văn bản: không `500`, không deadlock (`320` là văn bản vừa bị trả chưa kiểm lại).
Task 109 (2026-12-05, DB dev chung `ZZTEST109` đã dọn): tắt cờ / xoá / thêm trường rồi reopen và expire → bỏ 1, đổi 1, bù 1, audit đúng, `DONE` giữ nguyên; `PUT project`
chen giữa lúc phiên SQL giữ khoá đổi sang `ACCEPTING` / `DONE`: chờ 5,2 s rồi `342`, trạng thái mới giữ ([24](24-don-gia-tien-cong.md)).

## Giới hạn

Lưu ý: Hai Admin bấm "Bắt đầu" cùng lúc: bấm tay không khoá như tự chuyển, có thể ra 2 audit (trạng thái vẫn đúng). Chấp nhận vì hiếm.
Lưu ý: QA chế độ `SAMPLE` không QA hết văn bản nên dự án không tự vào nghiệm thu, phải Admin force — Task 18D quyết định lại "đủ điều kiện".
Lưu ý: Khoá dòng dự án làm các lần QA đạt trên cùng dự án `DOING` xếp hàng ở bước cuối (khoá giữ tới commit, ngắn).
Từ Task 28 khoá này **cũng chạy ở mỗi lần Check** của dự án không QA đang `DOING`. Thứ tự khoá chung cặp dự án + loại văn bản → văn bản → dự án: `Check` / `ReviewQa` khoá cặp ở mọi dự án (Task 77.11), `Delete`
và import (Task 77.5) cặp rồi dự án. `ReviewQa` **Không đạt** (Task 104) khoá thêm dự án ngay sau văn bản, nạp lại rồi kiểm lại `EnsureEditable` trước khi ghi:
không khoá thì Hoàn tất đếm theo bản đã commit (RCSI), chốt `DONE` trong lúc lượt chấm chưa commit. Đạt không khoá thêm (tự chuyển đã khoá dự án). `Bắt đầu` / `Hoàn tất` / `Mở lại` / `Hết hạn` nghiệm thu, `PUT project` (Task 109) và `ProjectDeadlineJob` chỉ khoá dự án, mở
transaction rồi mới đọc trạng thái (Task 77.6): import đang chạy thì nút chờ import commit rồi mới đếm, không ngược chiều.

`Check` văn bản đang **QA đạt** (Task 106) cũng khoá dự án sau văn bản, nạp lại rồi kiểm lại `EnsureEditable`: sửa ô khi đọc thấy `DOING` đưa văn bản về Chờ QA (`keepsQaPassed`), không khoá thì dự án vừa tự vào nghiệm thu **và** được Hoàn tất trước khi Check commit sẽ `DONE` còn văn bản Chờ QA (tái hiện trên LocalDB 2026-12-04). Văn bản không ở QA đạt không khoá dự án, để các lượt kiểm cùng dự án không xếp hàng.
Đã kiểm 2026-12-04 (LocalDB riêng, giữ khoá `core.AuditLog` cho các lượt chen nhau): vào nghiệm thu chờ Check commit 5,5 s rồi Hoàn tất `340`; Hoàn tất trước thì Admin thường sửa văn bản QA đạt `316`; đang nghiệm thu Check trước giữ QA đạt rồi Hoàn tất `DONE`; 40 lượt Check + chấm QA song song cùng dự án không 500, không deadlock.
Lưu ý: SuperAdmin vẫn sửa được văn bản QA đạt sau Hoàn tất (`EnsureEditable` cho phép), dự án `DONE` khi đó có văn bản Chờ QA; spec giữ luật này, đừng chặn ở `Check`.

> **Tiếp:** [23-chia-phieu.md](23-chia-phieu.md) — cây Hộp → Hồ sơ, giao phiếu nhập liệu, QA phụ trách nút + đợt QA, phiếu của tôi.

Đã kiểm 2026-12-13 trên DB demo: Leader được cấp quyền Accept hoàn tất thường (hộp xác nhận, log IsForced false), Admin hoàn tất ép không lý do được (Reason null), bắt đầu / hoàn tất / trả về rồi huỷ hộp thoại thì không gọi API.
