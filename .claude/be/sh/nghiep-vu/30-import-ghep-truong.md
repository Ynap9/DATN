# Import: link Sheet gửi lên, ghép trường, đếm chạy thử

> **Phần 30/31** · trước: [29-xuat-google-sheet.md](29-xuat-google-sheet.md) · mục lục: [README.md](README.md)

Task 63A (2026-11-27, kèm [số trang](#số-trang-khi-import-thêm-mới) của Task 62) sửa [import hồ sơ](11-ho-so-import.md) cho giống 5sdb + soHoaSaoMai: đọc **đúng link người dùng dán**, lưu cách ghép
trường ↔ cột sheet theo dự án + loại văn bản, mọi import đều phải ghép đủ trường, số chạy thử đếm đúng số ô có dữ liệu sẽ ghi. Không migration,
không key quyền mới, không mã lỗi mới; 3 API mới và body import đổi (FE cũ gọi append / blank Google sẽ nhận `400` tới khi Task 63 FE xong).
Task 67 (2026-11-27, sau rà import) sửa tiếp: chữ "null" / "undefined" là dữ liệu, ô chỉ có ký tự vô hình là trống, ghi đè đọc đúng cột đã ghép, import đọc lại ghép sau khoá; không đổi API, DB, mã lỗi.

## Đọc link gửi lên

- 4 API append / blank (chạy thử + import) đổi body sang `ImportSheetSubmissionDto` = body cũ + `url`, `sheetName` (overwrite đã có). Cả 3 kiểu
  đọc đúng `url` + `sheetName`, không còn đọc `Project.UrlGoogleSheetSync`. Dán lại Sheet của chính dự án vẫn được; dự án không gắn Sheet vẫn import
  Google được (không còn `348`, mã vẫn nằm trong `ErrorCodes` nhưng không nơi nào ném).
- `url` trống → `400` "Chưa nhập link Google Sheet"; `sheetName` trống → `400` "Chưa chọn sheet" (kiểm trước khi đọc). Link không đọc được →
  `202` / `203` / `204` như trước.
- **Chặn Sheet đồng bộ của dự án khác → `202`** "Google Sheet đang là Sheet đồng bộ của dự án khác, không dùng để nhập" (ở 3 kiểu + `sheet-headers`):
  Người dùng chốt 27/11: chặn Sheet đồng bộ của dự án khác (dự án chưa xoá) → `202`, để Leader dự án này không đọc dữ liệu dự án khác qua tài khoản dịch vụ; Sheet của chính dự án không bị chặn.
  Kiểm chạy tuần tự ngay sau `337`, **trước** lúc đọc sheet (kết nối DB tắt MARS, hai query không chạy cùng lúc).
- Audit 3 kiểu ghi `SheetUrl`, `SheetName` (append / blank: trong `NewValues`) và mô tả " từ Google Sheet {tên sheet}" (overwrite trước đây ghi null).
- Append: message "Dữ liệu thêm mới" = số ô **có dữ liệu** (`NonEmptyCellCount`), không còn kèm số dòng ghi DB; audit giữ `NewDataCount` và thêm `NonEmptyCellCount`.

## Bắt đầu đọc từ cột (`startColumn`)

`ImportSubmissionDto.StartColumn` (tính từ 1, mặc định 1) có ở cả 3 kiểu, Google lẫn Excel (job mang theo trong body), và ở body `match` / lưu ghép.
Tiêu đề luôn ở dòng 1; `ApplyStartColumn` đổi header các cột **trước** cột bắt đầu thành rỗng nhưng giữ nguyên vị trí cột, nên cột cố định (Tên file,
Link, Hộp, Hồ sơ) và trường ghép chỉ tìm được từ cột bắt đầu. `< 1` → `400` "Cột bắt đầu phải từ 1"; lớn hơn số cột → `400` "Sheet chỉ có n cột".
Không lưu vào DB (mỗi lượt nhập lại). 5sdb dùng số này làm **dòng** tiêu đề và chỉ áp ở bước ghép: ĐATN không chép lỗi đó.

## Ba API mới (`api/construction/submission/import/...`)

Cùng quyền `Function.Construction.Submission.Import` + Admin / Leader của dự án (`337`) + dự án importable + loại văn bản thuộc dự án như import.

| API | Việc |
|---|---|
| `GET sheet-headers?projectId&documentTypeId&url` | Trả `[{ sheetName, headers }]` (header dòng 1) qua `GetSheetHeadersAsync`; thay `document-field/sheet-header` (cần quyền `DocumentField.Create`) |
| `POST field-mapping/match` | Body `{ projectId, documentTypeId, headers, startColumn }`. Trả **mọi** trường cấu hình của cặp theo `OrderTableView`, `Id`: `{ documentFieldId, name, fieldImport, matchedHeader, matchedColumnIndex }`. Không ghi DB |
| `PUT field-mapping` | Body `{ projectId, documentTypeId, headers, startColumn, fields: [{ documentFieldId, fieldImport, columnIndex }] }`; trả cùng DTO với `matchedHeader = ""` |

- **Luật khớp** (`SubmissionImportDomainService.MatchFieldHeaders`): duyệt theo `OrderFieldImport` rồi `DocumentFieldId` như import, mỗi header dùng tối đa
  một lần: (1) header khớp `fieldImport` đang lưu (`IsFieldImportMatch`: không phân biệt hoa thường, gộp khoảng trắng); (2) không có → header khớp **tên trường**;
  (3) không có → `""`, `matchedColumnIndex = null`. Trả đúng chữ header trên sheet; `matchedColumnIndex` là vị trí trong mảng `headers` FE gửi để chọn đúng một
  trong các cột trùng tên. Hai trường cùng tên cột: cột chỉ gán cho trường đứng trước.
- **Luật lưu** (một transaction, khoá `LockImportAsync` như import — import đang chạy thì chờ ≤ 5 giây, hết giờ `310`): body phải có **đủ mọi trường** của cặp, mỗi trường có
  `fieldImport` + `columnIndex` (không có "Không import"). Thứ tự kiểm: `documentFieldId` lặp → `400` "Trường gửi trùng"; trường không thuộc cặp → `311`; thiếu trường /
  `fieldImport` rỗng / `columnIndex` null hoặc âm → `400` "Chưa chọn cột cho trường: {tên}, …"; `columnIndex` trước cột bắt đầu → `400`; hai trường cùng `columnIndex` →
  `400` "Cột {x} được ghép cho nhiều trường: {tên 1}, {tên 2}" (cùng chữ nhưng khác cột thì được); tên cột trùng k lần trên `headers` mà ghép ít hơn k trường → `309` như import.
- Lưu `FieldImport` (Trim) + `OrderFieldImport = columnIndex + 1` vào `ProjectDocumentTypeDocumentField` của **dự án này**, không đụng `DocumentField.FieldImport` gốc
  hay dự án khác cùng loại. Vị trí cột đổi theo sheet dù tên giữ nguyên nên FE gửi đủ mọi trường mỗi lần qua bước ghép. Header trùng tên gán đúng theo thứ tự cột
  nhờ `OrderFieldImport` (`ResolveMappedColumns` lấy cột khớp đầu tiên chưa dùng).
- Audit `Ghép cột import cho dự án` (`Update`), Old / New = `{ DocumentFieldId, FieldImport, OrderFieldImport }` **chỉ trường có đổi** (`UpdateFieldImport` trả `false` khi
  tên cột và thứ tự đều giữ nguyên, so đúng chữ). Không trường nào đổi → không audit, không `SaveChanges`, vẫn `200`.

## Ghép đủ trường và đếm chạy thử

Lưu ý: cách ghép lưu chung cho cặp (dự án, loại văn bản), không theo người hay sheet. Hai người chạy wizard cùng cặp với hai sheet khác
cột thì lượt import dùng ghép **lưu sau cùng** (đọc lại sau khi khoá cặp), có thể không khớp sheet của người lưu trước. Đã chốt 2026-12-04
không sửa code vì ít xảy ra; gặp thì chạy thử lại để thấy `307` / số ô lệch trước khi import.

- **Mọi import** (3 kiểu, Google + Excel, chạy thử + job) kiểm trong `ResolveImportMappingAsync` (gọi từ `LoadProjectSheetAsync` / `LoadOverwriteSheetAsync`): mọi trường của cặp phải có `FieldImport` khác rỗng và
  tìm được cột trên sheet; thiếu → `307` "Chưa ghép đủ cột cho trường: {tên}, …. Hãy ghép ở bước Ghép trường." (trước đây trường thiếu cột bị bỏ qua êm). Cặp không có trường
  nào → `400` "Loại văn bản chưa có trường nào". Overwrite cũng chạy `309` và kiểm này (trước chỉ kiểm cột ghi đè).
- **Ô không có dữ liệu** (`SubmissionImportDomainService.NormalizeImportValue`, một hàm duy nhất, Task 67): bỏ ở hai đầu mọi ký tự `char.IsWhiteSpace` (kể cả NBSP) và U+200B / U+FEFF
  (`string.Trim` của .NET không bỏ hai ký tự này); còn rỗng → `""`; ký tự nằm giữa chữ giữ nguyên. **Không so chữ nào**: "null", "NULL", "undefined" người dùng gõ là dữ liệu thật (chốt 27/11),
  lưu nguyên văn, vẫn đếm và tính tiền. Mọi chỗ đọc ô (trường, Tên file, Link, Hộp, Hồ sơ, Số trang) qua `GetImportCell`; ô rỗng vẫn lưu `Data = ""` (giữ dòng cho blank điền sau).
  `SubmissionData.FillIfBlank` / `Overwrite` dùng cùng luật: ô DB đang "null" là có dữ liệu nên blank không điền, ô sheet "null" điền / ghi đè như chữ thường, ô chỉ U+200B không ghi đè.
  Tên file "null" là tên thật (tạo văn bản tên "null"), tên file chỉ U+200B bị bỏ như dòng trống; link "null" đi kiểm link như mọi chữ khác; ô Số trang "null" vẫn là ô sai → `PageCount = null`.
- **Ghi đè lấy cột theo ghép** (Task 67): cột đọc dữ liệu là cột đã ghép của chính trường `documentFieldId` (`ResolveOverwriteColumn`), không dò lại theo tên, nên sheet có 2 cột "Ghi chu" ghép
  cho 2 trường vẫn đọc đúng cột của từng trường. `columnImport` giữ trong body để kiểm: trống → `307` "Chưa nhập tên cột dữ liệu"; không khớp header của cột đã ghép → `307`
  "Cột ghi đè {x} không phải cột đã ghép của trường {tên}. Hãy ghép ở bước Ghép trường." (không âm thầm đọc cột khác với cột người dùng chọn).
- **Đọc lại ghép sau khoá** (Task 67): import thật (3 kiểu, Google + job Excel) gọi lại `ResolveImportMappingAsync` trong `ImportInTransactionAsync` sau `LockImportAsync`, trên cùng bảng sheet đã đọc
  (không đọc lại sheet), nên lưu ghép xong giữa lúc import chờ khoá thì import dùng ghép mới. Chạy thử không khoá nên giữ lần đọc lúc load.
- **Ô ngoài danh mục** (Task 75): 6 API chạy thử trả thêm `outOfEnum` (trường kiểu danh mục, số ô lạ + tối đa 5 mẫu); chỉ báo, không chặn, không đổi số ô ghi ([34](34-danh-muc-truong.md)).
- **Số chạy thử = số import ghi** (cùng kế hoạch, chỉ đếm ô có dữ liệu — số này dùng để tính tiền): append = ô trường đã ghép có giá trị ở hồ sơ sẽ tạo; blank = ô sheet có dữ liệu
  sẽ điền vào trường đang trống **hoặc chưa có dòng `SubmissionData`** (5sdb quên trường hợp sau); overwrite = ô có giá trị **khác** giá trị đang có (5sdb đếm cả ô bằng giá trị cũ).

## Số trang khi import Thêm mới

Task 62 (2026-11-27): số trang chỉ lấy từ cột "Số trang" trong sheet, **không** tải PDF, không job, không migration (cột `Submission.PageCount` đã có từ `8f012a9`).

- `pageCountColumn` (tuỳ chọn) chỉ ở **append**, cả Google lẫn Excel. Rỗng = hồ sơ mới `PageCount = null`. Tên cột nhập mà sheet không có → `307`; blank / overwrite gửi lên thì BE bỏ qua (không đọc, không `307`).
- Đọc ô (`SubmissionImportColumns.GetPageCount`): chỉ nhận toàn chữ số hoặc dấu nghìn đúng nhóm 3 chữ số (`1.234`, `1,234`); `12,5` / `12.5` là số lẻ nên sai. Kết quả phải từ 1 đến `PAGE_COUNT_MAX` (100000). Ô trống hoặc sai → `null`, hồ sơ vẫn tạo, **không** báo lỗi.
- Hồ sơ đã có (trùng khoá) bị bỏ qua như cũ nên không đổi số trang. Verify trả thêm `totalPageCount` (0 khi không ghép cột); message import nối ", Có số trang: N văn bản" khi N > 0; audit append thêm `PageCountRowCount` (audit ghi trước 2026-12-02 dùng tên cũ `PageCountCount`).
- Danh sách dự án có `totalPages` ([25](25-xoa-du-an-danh-sach-cap.md)). Để sau: xuất Excel / Google Sheet chưa có cột Số trang; Task 22B (OCR) và màn tải PDF sẽ ghi số trang thật qua `SetPageCount`.
- Đã kiểm 2026-11-27, API thật trên DB dev (`ZZTEST62`, Sheet qua API dự án, đã dọn): 13/13 đạt. 14 dòng mẫu (`1234`, `1.234`, `1,234`, `5`, `100000` nhận; `abc`, `0`, `-3`, `12,5`, `12,5 trang`, `100001`, `12.5`, `null`, ô trống → null); tên cột sai `307`; import lại với số khác giữ số cũ; blank / overwrite không đổi; `totalPages` Admin 103.707, Data chỉ văn bản được giao, xoá mềm không cộng; 5.000 dòng import 7,5 s (có cột) / 7,6 s (không cột), verify 2,2–3,1 s mỗi kiểu. Chưa kiểm import Excel (MinIO đầy, `209`) và 100.000 dòng (đo 5.000 để khỏi ghi nặng DB dùng chung).

## Khác 5sdb

| | 5sdb | ĐATN |
|---|---|---|
| Append / blank đọc | `project.UrlGoogleSheetSync` dù FE dán link khác | Đúng link người dùng gửi, cả 3 kiểu |
| Ô "null" / "undefined" | Đếm là có dữ liệu | Là dữ liệu (chốt 27/11) |
| So header | Đúng chữ | Khớp lỏng, thử tên cột đã lưu rồi tên trường |
| "Bắt đầu đọc từ cột" | BE dùng làm dòng tiêu đề, chỉ ở bước ghép | Đúng nghĩa cột, áp ở ghép, chạy thử và import |
| Ghi đè | FE không gửi cột Tên file / Hồ sơ / Hộp nên BE không tìm được văn bản | Vẫn bắt chọn Tên file; cột đọc lấy theo cột đã ghép của trường (Task 67) |

Giữ khác chủ đích: Hộp / Hồ sơ / Link (khi bổ sung) không bắt buộc; có thêm nguồn Excel.

## Văn bản đã QA bị import đổi ô (Task 77)

Sự cố 30/11: import Bổ sung / Ghi đè đổi dữ liệu văn bản QA đạt mà văn bản vẫn đạt, dự án nghiệm thu được với dữ liệu chưa ai QA.
Quyết định mới 10/12 (Task 128, thay chốt trên): import do Admin / Leader tự kiểm chất lượng dữ liệu trước khi chạy nên **không đổi trạng thái văn bản**; vết còn lại ở audit `ChangedChecked`.

| Case | Luật |
|---|---|
| 77.1 | **Đã bỏ (Task 128, 2026-12-11).** Trước đó import đổi ô văn bản `CHECKED` + QA đạt thì về Chờ QA (`ResetQaAfterImport`). Nay import chỉ đổi dữ liệu ô, **không đổi trạng thái** văn bản ở mọi dự án (chấm toàn bộ, chấm mẫu, không QA): đã kiểm vẫn đã kiểm, đã QA giữ kết quả, không vào đợt QA lại |
| 77.2 | **Đã bỏ (Task 128).** `AssignReimportedToQaAsync` đã xoá. `ResolveQaOwnersForCheckedAsync` vẫn còn, chỉ dùng cho luồng bật lại QA ([21](21-thanh-vien-du-an.md)) |
| 77.3 | Không ghi `SubmissionLog` (đó là nguồn "người kiểm gần nhất", năng suất, tiền công Data, đếm đã kiểm của phiếu); dialog Lịch sử không hiện lượt import. Audit import thêm `ChangedCheckedTotal`, `ChangedChecked [{ Id, FileName, ChangedCount, OldStatusQa }]` (500 phần tử đầu) làm vết tra văn bản đã kiểm bị đổi ô; audit Ghi đè bọc `{ Changes, ... }` |
| 77.4 | **Đã bỏ phần `reQaCount` (Task 128).** Kết quả import và chạy thử không còn `reQaCount`, `message` không còn ", n hồ sơ về Chờ QA" |
| 77.5 | `ImportInTransactionAsync`: sau khoá cặp, khoá dòng `Project` và đọc lại trạng thái (`EnsureImportableProjectLockedAsync`, áp cả Google và job Excel) |
| 77.6 | `Start` / `Finish` / `Reopen` / `ExpireAcceptance` và `ProjectDeadlineJob` mở transaction, khoá dòng `Project` rồi mới đọc / đổi trạng thái; chỉ khoá dự án |
| 77.7 | Chạy thử Thêm mới: `fileNameOnlyMatchCount` = dòng sẽ tạo mới nhưng trùng tên file (trim, không phân biệt hoa thường) với hồ sơ đã có ở khác Hộp / Hồ sơ. FE banner vàng, không chặn |
| 77.8 | Chạy thử Bổ sung / Ghi đè: `unmatchedRowCount` (dòng có tên file không khớp khoá nào) + `sheetRowCount` (dòng có tên file). FE: dòng xám; bằng `sheetRowCount` thì banner vàng "kiểm lại Cột Hồ sơ / Cột Hộp" |
| 77.9 | `SubmissionData.ChangeData` và `BuildCheckPlan` dùng `NormalizeImportValue` thay `Trim()` (xem [12](12-ho-so-kiem-tra.md)) |
| 77.10 | `ImportExcel{Append,Blank,Overwrite}FromJob` gọi `EnsureAdminOrProjectLeaderAsync(projectId, userId)` đầu hàm: người bấm bị gỡ trước khi job chạy → job lỗi `337`, không ghi |
| 77.11 | `LockPairBeforeSubmissionAsync` khoá cặp mọi dự án: Check của dự án không QA xếp hàng với import, ô vừa lưu không bị ghi đè (thứ tự khoá ở [22](22-nghiem-thu-du-an.md)) |

Bẫy: `Project` đã được nạp vào context lúc đọc sheet, nên `FindByIdAsync` sau khoá trả bản cũ. Sau `LockAsync` phải đọc bằng `FindByIdAsNoTrackingAsync`
(import) hoặc `ReloadAsync` (job hạn); đừng "gọn lại" thành `FindByIdAsync` — dự án vừa sang nghiệm thu vẫn bị ghi.

Lưu ý: Hệ quả chấp nhận của 77.11: các lượt Check cùng cặp chạy lần lượt như dự án có QA (transaction ngắn); import đang chạy thì Check chờ tối đa 5 giây rồi `812`,
còn import chờ khoá cặp quá 5 giây thì `310`. Import 5.000 dòng qua tunnel mất khoảng 10 giây nên Check giữa chừng có thể nhận `812`.

SQL dọn dữ liệu cũ (ô chỉ có khoảng trắng / U+200B / U+FEFF đã lưu trước 77.9) — **PM chạy tay khi merge**, đếm trước bằng `SELECT COUNT(*)`:

```sql
UPDATE construction.SubmissionData SET Data = N''
WHERE Deleted = 0 AND Data <> N''
  AND REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(Data, NCHAR(8203), N''), NCHAR(65279), N''), NCHAR(160), N''), NCHAR(9), N''), NCHAR(10), N''), NCHAR(13), N''), N' ', N'') = N'';
```

## Đã kiểm thực tế

Ngày 2026-11-27, gọi API thật trên DB dev (`ZZTEST63A`, 5 dự án + 2 user Leader / Data, Sheet tạo qua API dự án; file Sheet đã xoá khỏi Drive, dữ liệu đã dọn) — **39/39 đạt** (Google Sheet):
dự án không gắn Sheet import append từ link khác (3 hồ sơ, 5 ô, DB không có "null" / "undefined"); dán link khác với dự án có Sheet và dán lại Sheet của chính nó; blank = 4 (ô "null" trong DB coi là
trống, trường chưa có dòng được thêm); overwrite = 1; audit 3 kiểu; `400` url / sheetName trống ở 6 API; `203`; `sheet-headers` Admin / Leader / Data `403`; `202` ở `sheet-headers` và 3 kiểu;
`match` (gộp khoảng trắng, hai trường cùng tên cột, thử tên trường); lưu ghép (audit đúng 2 dòng, gửi lại không audit, `311`, trùng, thiếu, cùng cột, `309`, hai cột "Ghi chu" import đúng F→trường 1, H→trường 2);
`307` thiếu cột ở 3 kiểu; `startColumn` (bỏ cột trước, `309` biến mất, `307` cột cố định, `400` hai đầu, `match` / lưu ghép).

Task 67, 2026-11-27, API thật trên DB dev (`ZZTEST67`, Sheet qua API dự án, đã dọn, file Sheet đã xoá khỏi Drive) — **14/14 đạt**: 9 giá trị (`abc`, rỗng, 2 dấu cách, NBSP, U+200B, U+FEFF, `null`, `undefined`, ` NULL `)
đếm đúng 4 ô, DB lưu `null` / `undefined` / `NULL` nguyên văn; `a<U+200B>b` giữ nguyên; tên file `null` tạo văn bản, tên file chỉ U+200B bỏ dòng; blank = 3, overwrite = 1, số chạy thử bằng số ghi ở cả 3 kiểu;
sheet có 2 cột "Ghi chu" (F, H): ghi đè trường B đọc cột H, trường A đọc cột F; `columnImport` khác cột đã ghép / trống → `307` đúng câu, DB không đổi; giữ khoá bằng phiên SQL, đổi cột ghép của 1 trường
rồi nhả khoá → import chờ 8 giây và dùng ghép mới, lưu ghép khi cặp đang bị giữ khoá thì chờ (4,9 giây) rồi lưu; Sheet của dự án khác `202`, Sheet của chính dự án vẫn được.

Task 77, 2026-12-01 (các ca "về Chờ QA" / `reQaCount` trong đoạn này đã hết hiệu lực từ Task 128), API thật trên DB dev (`ZZTEST77`, Google Sheet qua API dự án, đã dọn, file Sheet đã bỏ vào thùng rác Drive) — **25/25 đạt**: Bổ sung dự án QA (d1, d2 QA đạt có ô trống
được điền → Chờ QA, vào 1 đợt QA mới `DocumentCount = 2`, d3 giữ đạt, d4 trả lại và d5 chưa kiểm không đổi, `SubmissionLog` không thêm, audit đủ), Ghi đè tick "cả văn bản đã kiểm" (chỉ văn bản có ô khác cũ),
dự án không QA `reQaCount = 0`, chạy thử khớp số thật, `fileNameOnlyMatchCount` / `unmatchedRowCount` / `sheetRowCount`, Nhập liệu U+200B → rỗng; import 5.000 dòng (11 giây) đang chạy thì
Bắt đầu nghiệm thu chờ 11 giây rồi đếm đủ 5.000 hồ sơ, import sau đó `341`; 5 lượt import + Check + chấm QA song song (dự án QA) và import + Check (không QA) không `1205` / `500` / `423`
(chỉ `812` / `310` do chờ khoá), văn bản cuối vẫn tự vào nghiệm thu; Check giữa lúc import Bổ sung 5.000 dòng chờ 9 giây rồi lưu, ô 'USER' không bị ghi đè.
Giao diện Task 77 đã kiểm ở Task 99 (2026-12-04, Chrome thật, 16/16), biên bản ở FE [11](../../../fe/sh/architecture/11-man-nhap-xuat.md#đã-kiểm-thực-tế-task-72-task-99).

Đã kiểm sống `337` ở job Excel (Task 98, MinIO thật: Leader bị gỡ trước khi job chạy → tác vụ Lỗi `337`) và khi Leader dự án khác gọi thẳng `import/excel/append` (Task 148, DB demo: `337`, không tạo tác vụ, DB không đổi).
Lưu ý: Test tự viết phải xoá **cả cột** `A:Z` của tab trước khi ghi lại sheet; xoá theo dải dòng cũ để sót hàng của lần ghi 5.000 dòng trước, import ra thêm hàng nghìn văn bản lạ.

Import Excel đã chạy thật ở Task 98 / 102 (MinIO thật); Excel dùng chung `Load*SheetAsync` / `ResolveImportMappingAsync` nên cùng luật với Google Sheet.
Lưu ý: Chạy thử Excel / Google bằng body cũ (thiếu `startColumn`) vẫn đúng vì mặc định 1; `PUT field-mapping` không gửi `headers` bị `400` "Sheet chỉ có 0 cột".
Lưu ý: `GET sheet-headers` với `url` rỗng bị model binding chặn `400` (HTTP) trước khi tới kiểm của service; kiểm `400` "Chưa nhập link Google Sheet" chỉ chạy với body POST.

> **Tiếp:** [31-nang-suat-theo-nguoi.md](31-nang-suat-theo-nguoi.md) — năng suất theo người nhập, không phụ thuộc QA (Task 70).
