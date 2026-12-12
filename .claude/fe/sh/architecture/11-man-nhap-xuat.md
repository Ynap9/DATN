# Màn Nhập / Xuất dữ liệu

> **Phần 11/13** · trước: [10-man-operation.md](10-man-operation.md) · mục lục: [README.md](README.md)

Task 48 (cập nhật 2026-11-27, đổi theo Task 63). Admin / Leader của dự án nhập văn bản từ link Google Sheet bất kỳ hoặc file Excel
(wizard 4 bước: Nguồn dữ liệu → Ghép trường → Kiểu import → Chạy thử & import, theo 5sdb), và xuất theo bộ lọc + cột thêm ra file Excel
hoặc ghi vào một Google Sheet (Task 56, job chạy nền). Nhập Google đã kiểm trên trình duyệt (Task 63); xuất Google Sheet đã kiểm (xem cuối file).

## Route và file

| Thứ | Chỗ |
|---|---|
| Route | `/sohoa/construction/data-transfer`, `permissionGuard` = có `Function.Construction.Submission.Import` **hoặc** `.Export`; không còn `canDeactivate` (Task 96: import chạy nền, rời màn được) |
| Menu | "Nhập / Xuất dữ liệu" dưới "Metadata"; `permission` là **mảng key** (`AppMenu.canView`: có một là hiện) |
| Màn | `data-transfer/data-transfer.component.*`: picker cặp trong `app-page-header`, "Dự án … · N văn bản" là `description` của header (dưới tiêu đề), tab theo quyền |
| Wizard Nhập | `import-wizard/` giữ trạng thái + gọi API; bước con `import-source-step/` (link + sheet + cột bắt đầu, upload), `import-field-step/` (ghép trường), `import-kind-step/` (kiểu + cột cố định), `import-verify-step/` (chỉ hiển thị), `import-running-step/` (bước 4 đang chạy: "Tác vụ #id", thanh tiến độ, mốc) |
| Tab Xuất dữ liệu | `export-panel/`: thẻ chọn đích (Excel / Google Sheet), khối đích Sheet, danh sách "Đã xuất" chung cho cả hai đích |
| Hằng của màn | `data-transfer.constants.ts`: tên bước, thẻ nguồn / kiểu, `IImportColumnMapping`, `IImportFieldRow`, `toHeaderKey`, `IMPORT_FIXED_COLUMN_KEYS`, `isColumnMappingComplete`, `getVerifyView`, `TOAST_ERROR_CODES`, `EXPORT_TARGET` / `EXPORT_TARGET_OPTIONS`, `IExportJobRow`, `formatNumber` |
| Hằng chung | `IMPORT_KIND`, `IMPORT_SOURCE`, `BACKGROUND_JOB_STATUS`, `EXPORT_COLUMNS`, `IMPORT_EXCEL_MAX_BYTES`, `JOB_POLL_MS`, `EXPORT_DOWNLOAD_URL_MS` ở `submission.constants.ts` |
| API | `SubmissionService`: `getImportSheetHeaders` / `matchImportFieldMapping` / `saveImportFieldMapping`, `verifyImport` / `createImportJob`, `uploadImportExcel`, `verifyImportExcel` / `createImportExcelJob` / `findImportJob`, `createExportJob` / `findExportJob`, `getExportSheetNames` / `createExportSheetJob` / `findExportSheetJob`. Wizard không còn gọi `DocumentFieldService.getSheetHeaders` (cần quyền `DocumentField.Create`; màn kiểm tra sheet của loại văn bản vẫn dùng) |

## Quyết định

- Picker dùng chung với `viewerRoles = ['Admin', 'Leader']`, **không khoá picker** khi đang import (người dùng chốt, lệch 48.4; nhắc lại 24/11: import chạy nền nên không cần khoá).
  Đổi cặp giữa chừng → wizard huỷ subscription (lượt tải file, chạy thử, import, hỏi job) và về bước 1; import Google có thể vẫn chạy xong ở BE nhưng màn không hiện kết quả. Tab không khoá khi đang import (Task 96).
- Bố cục (sửa 24/11 sau khi xem trên trình duyệt): giữ thanh bước dọc và tiêu đề khung "Tên bước · Bước x / 4"; nội dung bước
  lấp hết bề ngang cột phải (bỏ giới hạn 720 px), khung **không** đặt chiều cao tối thiểu (cao theo nội dung / thanh bước).
  "Không đọc được tên cột" ở bước 3 là hộp cảnh báo vàng. Tab Xuất: các nhóm cột thêm chia đều một hàng (`repeat(auto-fit, minmax(180px, 1fr))`), nút "Chọn hết" cạnh tiêu đề "Cột thêm".
- Hai tab ẩn bằng `[class.hidden]` chứ không `@if`, để đổi tab không mất tiến độ wizard / danh sách file đã xuất.
- Dự án `ACCEPTING` / `DONE` / `EXPIRED`, hoặc Lưu trữ với người không phải Admin (BE `371`) → khung xám thay wizard; tab Xuất vẫn dùng được.
- Upload: FE chặn đuôi khác `.xlsx` và > 20 MB trước khi gửi; `observe: 'events'` để hiện %.
- Bước 1 (63.2, 63.3): thẻ Google không bao giờ khoá, mặc định chọn Google, ô link điền sẵn `urlGoogleSheetSync` của dự án (rỗng nếu chưa gắn). Mở bước 1 / đổi cặp / dán link **không tự gọi API**:
  chỉ bấm "Lấy danh sách sheet" mới gọi `getImportSheetHeaders` (xong chọn sẵn sheet của dự án nếu link là link dự án); lỗi báo toast, không có dòng đỏ dưới ô; sửa link xoá danh sách + sheet và huỷ lượt gọi dở.
  "Bắt đầu đọc từ cột" (Google và Excel, 1 … số cột của sheet) co lại khi đổi sheet; "Tải file mẫu" ẩn khi thiếu `DocumentType.View`.
- Bước 2 (63.4, 63.5): `matchImportFieldMapping` → bảng trường ↔ cột (giá trị đầu = `matchedColumnIndex`, lựa chọn là vị trí cột nên header trùng tên hiện "Ghi chú (cột thứ 6)"). Thiếu cột: không khoá nút, bấm Tiếp tục mới viền đỏ + cuộn tới dòng;
  một cột cho hai trường / tên cột lặp k lần mà ghép < k trường (BE `309`) thì khoá. "Tiếp tục" luôn `saveImportFieldMapping` đủ mọi trường. Ghép giữ trong wizard; đổi link / sheet / file / cột bắt đầu ở bước 1 → tải lại và xoá ô cột cố định không còn trong header (63.10).
- Bước 3 (63.6, 63.7): thẻ kiểu + ô cột cố định theo kiểu (Thêm mới có link bắt buộc + Số trang; Bổ sung link tuỳ chọn; Ghi đè chọn trường trong các trường đã ghép, `columnImport` = cột đã ghép của trường). Gợi ý chỉ từ cột bắt đầu; cột cố định trùng cột trường → dòng vàng, không chặn.
- Bước 3 → 4 **luôn** qua chạy thử; Quay lại từ bước 4 xoá kết quả (BE không lưu chạy thử). Lỗi chạy thử → ở bước 3, khung
  đỏ `whitespace-pre-line`, cao tối đa 240 px. Lỗi import / job → bước 4, nút chính thành "Thử lại" (= chạy thử lại). Chạy thử có `outOfEnum` (Task 75) thì mỗi trường hiện một banner info (`--app-blue-soft`) "{tên trường}: {n} ô ngoài danh mục (vd. …). Vẫn import được." — nút import không đổi. Cảnh báo Task 77 ở `IVerifyView.warnings` (banner vàng `--app-amber-soft`): Thêm mới `fileNameOnlyMatchCount` > 0 (quên Cột Hồ sơ / Cột Hộp), Bổ sung / Ghi đè không khớp hết `sheetRowCount`; không khớp một phần ở `notes` (dòng xám). Không chặn nút; toast xong import nhận câu kết quả của BE. Số chạy thử là số ô có dữ liệu BE đếm, FE không tự đếm: ô trống / chỉ có khoảng trắng không tính, chữ "null" / "undefined" là dữ liệu nên vẫn tính (chốt 27/11).
- Import (Task 96): Google và Excel đều tạo tác vụ nền kèm `requestId`, wizard theo `taskId` qua `PairImportStore` + `BackgroundTaskUpdated`,
  hết chạy thì `findImportJob` lấy kết quả; hub không connected thì hỏi lại 30 s một lần, không hỏi khi rời. Xong → khối "Import xong", màn cha tải lại số văn bản. Chi tiết: [19](19-man-tien-do-xu-ly.md).
- Body (63.9): ô trống gửi `''`; ghi đè gửi `linkColumnImport = ''`; Google cả 3 kiểu gửi `url` + `sheetName` của bước 1; Excel gửi `fileKey` + `sheetName` (không `url`); cả hai nguồn gửi `startColumn`.
- Ô "Cột Số trang" (Task 62, tuỳ chọn) chỉ hiện ở kiểu Thêm mới, header "Số trang" điền sẵn; kiểu khác body gửi `pageCountColumn = ''`. Chạy thử Thêm mới có thêm ô số phụ "Văn bản có số trang" chỉ khi đã nhập cột.

Bẫy: ghi đè gửi `columnImport` = tên header của cột đã ghép cho trường; từ Task 67 BE đọc đúng cột đã ghép của trường (không dò lại theo tên) nên sheet có nhiều cột trùng tên vẫn không ghi đè nhầm, và FE không còn dòng vàng cảnh báo trùng tên. `columnImport` không khớp cột đã ghép → BE `307`. Đừng thêm lại cảnh báo hay gửi vị trí cột.
Bẫy: `toHeaderKey` (hoa thường + gộp khoảng trắng) phải khớp `IsFieldImportMatch` của BE, nếu không FE báo "đủ" còn BE trả `309` / `307`.
- Tab Xuất: lọc trạng thái dùng `app-select` để trống = "Tất cả" (có nút xoá); ô QA và nhóm cột QA ẩn khi dự án không QA (cột QA đã tick không gửi). "Sẽ xuất" = `count.total` — BE `count` đã lọc theo `statusCheck` / `statusQa` / `keyword`. Cặp đang chọn chuyển từ đang import sang hết import (của mình hay người khác, kể cả import lỗi) thì đếm lại, theo `PairImportStore.watch` (Task 140); người có quyền Xuất mà thiếu `Submission.View` không nhận tín hiệu này (vai trò mặc định không ai như vậy).
- Danh sách "File đã xuất" chỉ trong phiên trang (BE không có API liệt kê job; xem mọi tác vụ ở màn Tiến độ xử lý). "Tải về" quá 15 phút → gọi lại job lấy link mới;
  `352` (file đã dọn) → "File đã hết hạn" + "Xuất lại". Tạo job gửi `requestId`, trạng thái dòng đổi theo `BackgroundTaskUpdated` (nối lại thì hỏi lại dòng chưa xong, hub không connected thì 30 s một lần).
- Lỗi chung (48.18): `211` / `337` toast câu BE thay vì khung đỏ, `337` thêm `reload()` picker; HTTP 400 toast "Dữ liệu gửi lên không hợp lệ" ở `httpErrorInterceptor` (áp cho cả app).

- Xuất Google Sheet (Task 56, tab đổi tên "Xuất dữ liệu"): người dùng chốt **không điền sẵn** link Sheet của dự án (lệch 56.3 / 56.6) vì đó là nguồn import mà job xoá từ dòng bắt đầu trở xuống; BE cũng chặn Sheet chính của dự án (202), nên người dùng dán link Sheet khác.
  Link, tên sheet, dòng bắt đầu **giữ khi đổi đích** Excel ↔ Sheet; **đổi cặp dự án / loại** (khoá `projectId-documentTypeId`, tải lại cùng cặp thì không đổi) → link rỗng, xoá danh sách sheet, dòng bắt đầu về 1.
- "Lấy danh sách sheet" (tab Nhập và Xuất đều `severity="info"` xanh dương, khác nút chính xanh lá): khoá khi ô link rỗng, lỗi báo toast (không dòng đỏ dưới ô), sửa link thì danh sách + tên sheet bị xoá và lượt gọi dở bị huỷ; thành công tự chọn sheet đầu.
- Checkbox "Kèm bảng gộp theo hồ sơ" (Task 76, dưới nhóm cột thêm): mặc định tắt, áp cho cả hai đích, giữ khi đổi đích (`selectTarget` không đụng), không ghi URL; chỉ gửi `includeProfileSummary=true` khi bật (tắt thì không có tham số). Dòng "Đã xuất" lưu cờ lúc tạo job (`IExportJobRow.includeProfileSummary`) và hiện chip "Kèm gom hồ sơ" (BE không trả cờ). Hộp xác nhận Sheet thêm câu "Tab "Gom hồ sơ" của file cũng bị xoá hết rồi ghi lại." khi bật; chọn đúng tab "Gom hồ sơ" làm tab chính khi bật thì BE trả 400, toast câu BE. Luật gộp: [../../be/nghiep-vu/35-bang-gop-theo-ho-so.md](../../../be/sh/nghiep-vu/35-bang-gop-theo-ho-so.md). Đã kiểm trình duyệt Excel 2026-11-28; tab "Gom hồ sơ" trên Google đã kiểm bằng API + Google thật (Task 72.3), chưa bấm hộp xác nhận Sheet trên trình duyệt.
- Nút "Xuất Google Sheet" khoá khi: chưa có văn bản, đang tạo job, thiếu link / tên sheet / dòng bắt đầu, hoặc (người dùng chốt, thêm vào 56.8) **còn dòng "Đang ghi…" cùng link + tên sheet** trong danh sách. Bấm → hộp xác nhận xoá-rồi-ghi (không hoàn tác) → tạo job; dòng Sheet lên đầu "Đã xuất" kèm số văn bản lúc bấm. Nút Excel và Sheet dùng chung cờ `isCreating`.

Bẫy: `[class]` binding đi kèm `class` tĩnh trên cùng thẻ thì Angular gộp hai bên; đừng lặp class trạng thái ở cả hai.

Bẫy: khung lỗi dùng `whitespace-pre-line` phải đặt `{{ }}` sát thẻ mở / đóng, xuống dòng trong template sẽ thành dòng trống.

Bẫy: "Tải về" sau 15 phút mở link **sau** khi API trả, trình duyệt có thể chặn popup — bấm lại là mở (chưa tái hiện: Chrome không giao diện không chặn popup).
Lưu ý: link đã tải một lần vẫn tải được sau hạn vì Cloudflare trước MinIO lưu đệm (bẫy hạ tầng ở BE [14](../../../be/sh/nghiep-vu/14-ho-so-xoa-xuat.md#xuất-excel-chạy-nền)).

## Đã kiểm thực tế (Task 72, Task 98, Task 99)

Ngày 2026-11-28, Chrome thật + API thật, dự án tạm ZZTEST72B (không QA) và ZZTEST72G (chỉ để lấy Sheet), Sheet Google thật tạo qua hệ thống.
- Task 77 qua giao diện (Task 99, 2026-12-04, Chrome thật + DB dev, `ZZTEST99` đã dọn, file Sheet đã xoá khỏi Drive) **16/16**: Thêm mới có dòng trùng tên file khác Hộp / Hồ sơ → banner vàng, nút Import vẫn bấm được; Bổ sung / Ghi đè 2 dòng không khớp → banner vàng "kiểm lại Cột Hồ sơ / Cột Hộp"; Bổ sung / Ghi đè đổi ô văn bản đã QA → (từ Task 128 không còn cảnh báo, văn bản giữ trạng thái); Nhập liệu thay chữ bằng U+200B + NBSP → lưu rỗng, mở lại ô trống.
- "Tải file mẫu" đạt: bấm link ở bước 1 tab Nhập, tải `ZZTEST72 Metadata_template.xlsx` (6.458 byte), mở được, một sheet tên metadata, 5 tiêu đề đúng 5 trường. File mẫu chỉ có cột trường, không có "Tên file", "Hồ sơ", "Hộp", "Link" (đúng thiết kế ở BE 05, các cột này
  chọn ở bước 3).
- Đổi cặp ở bước 3 đạt: dán Sheet, lấy sheet, ghép 5 / 5 trường, sang bước 3, đổi dự án ở ô chọn cặp rồi quay lại thì về bước 1, ô link
  trống, danh sách bước sạch.
- Kiểm bù Excel (72.3) ngày 2026-11-28 trên môi trường riêng: DB LocalDB `ZZTEST72` + s3rver giả MinIO (MinIO dev vẫn đầy, không đụng), BE / FE thật, Google thật qua tài khoản đã kết nối;
  dự án tạm ZZTEST72 (có QA, có Sheet) / ZZTEST72B / ZZTEST72C, user tạm, 2 file Sheet đã xoá khỏi Drive, DB đã drop. Upload tiêm file vào ô upload bằng JS (không mở được hộp chọn file thật).
  Thêm mới: chạy thử 5 văn bản / 25 ô / 8 đang có / 6 dòng / 5 có số trang, import ghi đúng, số văn bản 8 → 13. Bổ sung: chạy thử 14 ô, import ghi 14. Ghi đè (Trích yếu): chạy thử 3 ô, 0 bị bỏ qua,
  import ghi 3 (DB đúng). Xuất Excel: "Sẽ xuất 13", file 14 dòng gồm tiêu đề, 20 cột, mở được, "Tải về" mở tab tải. File sai (thiếu cột Tên file): khung đỏ "Không tìm thấy cột: Tên file" ở bước 3, không tới bước job.
  Dòng job "Lỗi" thật đã kiểm 2026-12-13 (Task 146, gọi API bỏ qua chạy thử): file thiếu cột Tên file → Tiến độ xử lý "Lỗi", Chi tiết có lý do,
  không thử lại; Leader và Admin nhận tin "Import không thành công"; Data gọi API upload → `403`. Hộp chọn file thật + MinIO thật: Task 98 bên dưới.
- Task 98 (2026-12-04, LocalDB `ZZTEST98` + MinIO thật, Chrome thật, hộp chọn file thật qua CDP; Google trên DB dev chung): A1 3 kiểu chạy thử = DB
  (Bổ sung không ghi ô có sẵn); A2 rời màn quay lại thấy "Tác vụ #id", xong về bước 1 + thông báo; Leader thứ hai tự theo tác vụ đang chạy (nút "Đang chạy…"
  khoá), `212` chỉ qua API; A3 Leader bị gỡ khi tác vụ chờ → khung đỏ `337`, Tiến độ xử lý "Lỗi" + Chi tiết; A4 banner ngoài danh mục 3 kiểu trùng API
  (Excel 11/11, Google 6/6); A5 xuất Excel → Sẵn sàng (sau khi sửa `210` lượt hỏi đầu, BE 14), quá 15 phút (lệch `Date.now`) "Tải về" lấy link mới, xoá
  object → "File đã hết hạn" + "Xuất lại"; A6 kèm gom hồ sơ 2 sheet đúng; A7 Sheet kèm gom hồ sơ: hộp xác nhận đủ câu tab "Gom hồ sơ", ghi đúng 2 tab.
- Lưu ý: muốn có Sheet Google có tiêu đề cột để test mà không có quyền ghi Sheet: tạo dự án tạm có Google Sheet, xoá mềm dự án (Sheet hết là
  Sheet của dự án nên đọc / ghi được), rồi dùng "Xuất ra Google Sheet" đổ dữ liệu vào. File Sheet nằm lại trên Drive, phải xoá tay.

## Chưa làm / chưa kiểm

- Task 63 đã kiểm trình duyệt 2026-11-27 (API thật + Sheet thật, dự án tạm ZZTEST63 đã dọn): link dự án điền sẵn + tự lấy sheet; dự án không Sheet vẫn chọn được Google, link sai → chữ đỏ không toast; dán Sheet tự do lấy được sheet; ghép (lệch tên → "Chưa chọn cột", "Ghi chú (cột thứ 9 / 10)", bấm Tiếp tục thiếu cột → dòng đỏ, một cột hai trường → hai dòng đỏ + khoá, tên cột lặp ghép thiếu → dòng đỏ); ghép đã lưu điền sẵn khi vào lại; cột bắt đầu = 3 bỏ cột A, B và xoá ô cột cố định; ghi đè chỉ chọn trường đã ghép; chạy thử Thêm mới 4 văn bản / 20 ô (dòng tên "null" bỏ — luật trước Task 67, nay tên file "null" là tên thật) + import thật 4 hồ sơ, 100 trang, ghép lưu DB.
  Excel (upload / job) kiểm ở Task 98 (Đã kiểm thực tế).
  Kiểm thêm 2026-11-27 sau Task 67 (API thật + Sheet thật, dự án tạm ZZTEST63 đã dọn): Thêm mới với ô rỗng / dấu cách / NBSP / U+200B, `abc`, `null`, `undefined`, ` NULL ` → chạy thử 4 ô = import ghi 4, DB lưu `null` / `undefined` / `NULL` nguyên văn, dòng xám mới hiện đúng; Ghi đè: không còn dòng vàng cảnh báo trùng tên, chạy thử 2 ô = ghi 2 (ô `null` ghi đè được, ô chỉ U+200B và ô bằng giá trị cũ không tính); Import tiếp giữ link + sheet.
- Kiểm bù Task 63 ngày 2026-11-27 (Task 69.4, API thật + Sheet thật, dự án tạm ZZTEST69 đã dọn, 2 file Sheet đã xoá khỏi Drive): Bổ sung chạy thử 5 ô = import ghi 5 ô (1 điền chỗ trống + 4 thêm), ô đã có dữ liệu không bị ghi đè; đổi cặp ở bước 2 → về bước 1, link = Sheet của dự án mới; "Import tiếp" giữ link + sheet, ghép đọc lại ("Đã ghép 2 / 2"); đổi sang sheet khác thì ghép cũ bỏ ("Đã ghép 0 / 2"); ghi đè sheet có 2 cột trùng tên: lựa chọn "Cot F (cột thứ 5)" / "(cột thứ 6)", ghép thiếu → dòng đỏ "Cột Cot F xuất hiện 2 lần…", ghi đè trường F2 chạy thử 2 ô và ghi đúng giá trị cột thứ 6, không đụng F1 (sau Task 67); tài khoản Leader thật chỉ thấy cặp mình là Leader, import Bổ sung chạy thử 2 ô + ghi 2 ô; "Tải file mẫu" ẩn với tài khoản thiếu `DocumentType.View`, có quyền thì hiện (API trả xlsx 200, chưa bấm tải trên trình duyệt). Đổi cặp ở bước 3 kiểm ở Task 72, Excel ở Task 98.
  Lưu ý: cách ghép lưu theo cặp (dự án, loại văn bản), không theo sheet: lưu ghép trên sheet này rồi chuyển sang sheet có tên cột khác thì phải chọn lại cột ("Đã ghép 0 / 2"). Đúng thiết kế "lần sau tự điền", không phải lỗi.
- Upload / job xuất / tải về: kiểm với MinIO giả 2026-11-28 (Task 72.3) và MinIO thật 2026-12-04 (Task 98); bẫy chặn popup vẫn chưa tái hiện.
  Task 54 (2026-11-24) đã kiểm trên trình duyệt: khoá / mở tab và nguồn Google khoá khi dự án không Sheet, nhưng
  upload / chạy thử / job là response giả lập (MinIO đầy, `209`).
- Xuất Google Sheet đã kiểm trên trình duyệt 2026-11-25 (API thật + Gmail thật, dự án tạm ZZTEST56F đã dọn): chọn đích; link Sheet chính của dự án → lỗi đỏ dưới ô; sửa link xoá lỗi; lấy tên sheet tự chọn tab đầu; "Ghi vào" theo dòng bắt đầu; Huỷ hộp xác nhận không tạo job; Xuất → "Đang ghi…" → "Đã ghi" + link mở Sheet, nút khoá rồi mở lại; Sheet thật đúng (dòng phía trên giữ, dòng cũ phía dưới xoá); đổi đích qua lại giữ giá trị; đổi cặp làm lại khối đích; nút khoá khi link rỗng.
  Kiểm bù Task 99 (2026-12-04, Chrome thật + DB dev, `ZZTEST99` đã dọn, file Sheet đã xoá khỏi Drive): xoá Sheet đích sau khi lấy tên sheet rồi Xuất → dòng chip "Lỗi" + câu BE "Không cập nhật được nguồn dữ liệu…" không tải lại; `326` (tác vụ đã dọn, hỏi lại trạng thái) → dòng Lỗi + câu dưới dòng, không toast; `211` (server queue `export` mất nhịp sống) và `337` (Leader bị tắt khi đang mở màn) → toast câu BE, không thêm dòng, `337` gọi lại `project/paging`; 1280 / 1024 px tab Nhập và Xuất không tràn ngang. Chưa kiểm: xuất Excel sau khi sửa (code Excel không đổi ngoài cờ `target`).

> **Tiếp:** [12-man-cau-hinh.md](12-man-cau-hinh.md) — màn Cấu hình.
