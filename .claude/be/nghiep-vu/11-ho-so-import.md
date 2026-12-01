# Hồ sơ — import Google Sheet / Excel và xem file (Construction)

> **Phần 11/22** · trước: [10-lo-ky.md](10-lo-ky.md) · mục lục: [README.md](README.md)

Hồ sơ (`construction.Submission`) = một file tài liệu số hoá = một dòng trên Google Sheet, thuộc một dự án và một loại văn bản.
Giá trị từng trường của hồ sơ nằm ở `construction.SubmissionData` (một dòng cho mỗi cặp hồ sơ – trường). Nghiệp vụ lấy từ
`SubmissionService` của hệ thống cũ (ABP), viết lại theo kiến trúc ĐATN và sửa các lỗi của bản cũ.

## Các chức năng

| Nghiệp vụ | Endpoint | Quyền yêu cầu |
|---|---|---|
| Chạy thử / import thêm mới | `POST api/construction/submission/import/append/verify`, `.../import/append` | `Function.Construction.Submission.Import` |
| Chạy thử / import bổ sung ô trống | `POST api/construction/submission/import/blank/verify`, `.../import/blank` | `Function.Construction.Submission.Import` |
| Chạy thử / import ghi đè một trường | `POST api/construction/submission/import/overwrite/verify`, `.../import/overwrite` | `Function.Construction.Submission.Import` |
| Import từ file Excel: tải file, chạy thử, import chạy nền, trạng thái job | 8 API `.../import/excel/...` ([mục dưới](#import-từ-file-excel-chạy-nền)) | `Function.Construction.Submission.Import` |
| Xem file PDF của hồ sơ | `GET api/construction/submission/proxy-file?url=...` | `Function.Construction.Submission.View` |

Ngoài key quyền, 12 API verify / import / tạo job chỉ cho Admin hoặc Leader đang hoạt động của dự án, kiểm đầu tiên → `337` (Task 25; `upload` không kiểm).
Cả 3 kiểu Google đọc đúng `url` + `sheetName` người dùng gửi (Task 63A, [30](30-import-ghep-truong.md)): dự án không gắn Sheet vẫn import được, không còn `348`.

FE luôn gọi `verify` → hiện số liệu → người dùng xác nhận → gọi import. Verify và import dùng **chung** hàm dựng kế hoạch
(`SubmissionImportDomainService.Build...Plan`), nên số verify bằng đúng số import ghi (nếu sheet và DB không đổi giữa hai lần gọi).

Body chung (`ImportSubmissionDto`): `projectId`, `documentTypeId`, `fileColumnImport` (tên cột tên file, bắt buộc), `linkColumnImport`
(tên cột link file, bắt buộc với append), `profileRange` (tên cột Hồ sơ), `box` (tên cột Hộp), `pageCountColumn` (tên cột Số trang, chỉ append, tuỳ chọn), `startColumn` (bắt đầu đọc từ cột, mặc định 1). Append / blank Google
(`ImportSheetSubmissionDto`) và overwrite thêm `url`, `sheetName`; overwrite còn `columnImport` (cột lấy dữ liệu), `documentFieldId` (trường bị ghi đè), `overwriteChecked` (mặc định `false`).

## Khoá hồ sơ và cách đọc sheet

- Khoá = `FileName + ProfileRange (Hồ sơ) + Box (Hộp)` trong cùng dự án + loại văn bản; so bằng `SubmissionImportDomainService.BuildSubmissionKey`
  (trim, **không phân biệt hoa thường**) ở mọi nơi. DB lưu giá trị đã trim, giữ nguyên hoa thường; unique index có filter chặn trùng ở DB.
- Dòng `1` là header; mọi ô bỏ khoảng trắng và ký tự vô hình U+200B / U+FEFF ở hai đầu (chữ "null" / "undefined" là dữ liệu, [30](30-import-ghep-truong.md)). Dòng có tên file rỗng bị bỏ qua ở mọi API. `IndexGoogleSheet` (ví dụ `G5`) dùng **số dòng thật**.
- Tên cột so bằng `DocumentFieldDomainService.IsFieldImportMatch` (giống API `map-field-import`): không phân biệt hoa thường, gộp khoảng trắng.
- Hồ sơ đã xoá mềm (xem [14-ho-so-xoa-xuat.md](14-ho-so-xoa-xuat.md)) không tính vào khoá: import lại cùng khoá sẽ tạo hồ sơ mới.
- Cột trường lấy theo cấu hình `ProjectDocumentTypeDocumentField` của dự án + loại văn bản: bỏ `FieldImport` rỗng, xếp theo
  `OrderFieldImport` rồi `DocumentFieldId`, mỗi cấu hình lấy cột **đầu tiên** khớp mà chưa bị cấu hình khác dùng; trường không có cột → `307`, bắt ghép đủ (Task 63A).
  `IndexRow` = thứ tự trong danh sách đã khớp. Import **chỉ đọc** `OrderFieldImport`, không ghi.

## Kiểm tra trước khi ghi (cả verify)

| Lỗi | Mã |
|---|---|
| Dự án không tồn tại / đã xoá | `303` |
| Dự án đang nghiệm thu `Status = ACCEPTING` (`Project.EnsureImportable`, kiểm đầu tiên — [22-nghiem-thu-du-an.md](22-nghiem-thu-du-an.md)) | `341` |
| Dự án `Status = DONE` (`Project.EnsureImportable`) | `313` |
| Dự án hết hạn `Status = EXPIRED` ([15-han-du-an.md](15-han-du-an.md)) | `323` |
| Loại văn bản không tồn tại / chưa gắn vào dự án | `301` / `312` |
| Link sheet sai / không đọc được (chưa share cho service account) / không có sheet | `202` / `203` / `204` |
| Sheet không có dòng dữ liệu | `306` |
| Chưa nhập tên cột tên file / `columnImport` (ghi đè), cột nhập vào không có trên header (liệt kê tên cột), hoặc `columnImport` không phải cột đã ghép của trường | `307` |
| Hai dòng trùng khoá — liệt kê `Tên file, Hộp, Hồ sơ ... xuất hiện n lần (dòng r1, r2)` | `308` |
| Header X có N cột nhưng chỉ M < N cấu hình trỏ tới X (header không ai cấu hình thì bỏ qua) | `309` |
| Append: chưa nhập cột link / dòng có tên file mà link rỗng (liệt kê số dòng) | `307` / `314` |
| Overwrite: trường không thuộc cấu hình của dự án + loại văn bản | `311` |

## Ba kiểu import

| Kiểu | Đọc sheet | Làm gì | Audit |
|---|---|---|---|
| Append | `url` + `sheetName` trong body | Tạo hồ sơ có khoá **chưa** có + `SubmissionData` cho **mọi** trường đã map (ô rỗng vẫn tạo, để blank điền sau). Hồ sơ đã có: bỏ qua | `Import thêm mới hồ sơ từ Google Sheet`, `Create` |
| Blank | Như append | Hồ sơ **đã có**, ô sheet khác rỗng: data đang rỗng thì điền (`FillIfBlank`); chưa có data cho trường đó thì thêm. Không tạo hồ sơ, không ghi đè ô có dữ liệu; điền cả hồ sơ đã kiểm tra; dự án có QA: hồ sơ đã QA đạt bị điền ô thì về Chờ QA ([30](30-import-ghep-truong.md#văn-bản-đã-qa-bị-import-đổi-ô-task-77)) | `Import bổ sung dữ liệu trống từ Google Sheet`, `Update` |
| Overwrite | `url` + `sheetName` trong body | Cột đã ghép của trường `documentFieldId` (`columnImport` phải khớp header cột ấy, tên cột trùng vẫn đọc đúng cột) ghi đè trường đó của hồ sơ đã có. Ô rỗng: bỏ qua (không xoá). Giá trị giống cũ: không tính. Hồ sơ `CHECKED` bị bỏ qua khi `overwriteChecked = false`; hồ sơ trả lại (`RETURNED`) vẫn bị ghi đè; hồ sơ đã QA đạt bị đổi ô thì về Chờ QA như Bổ sung | `Import ghi đè trường dữ liệu từ Google Sheet`, `Update`, `OldData` / `NewData` = danh sách `SubmissionId, FileName, DocumentFieldId, Data` |

Append tạo hồ sơ với `Name = FileName`, `StatusCheck = 0`, **một** link gán cho cả `FileUrlS3Object`, `FileUrlGoogleDrive`,
`FileUrlGstore` (hiện link là S3/MinIO; Google Drive / Gstore làm sau). Có `pageCountColumn` thì hồ sơ mới nhận `PageCount` từ ô đó ([30](30-import-ghep-truong.md#số-trang-khi-import-thêm-mới)).

Kết quả verify: append `{ totalDataFields (ô có giá trị sẽ thêm), totalAppendRowCount (hồ sơ sẽ tạo), totalFieldCount (trường đã map),
totalSubmission (hồ sơ đang có), totalSubmissionGoogleSheet (số khoá trên sheet), totalPageCount (hồ sơ mới có số trang), fileNameOnlyMatchCount (dòng sẽ tạo mới nhưng trùng tên file hồ sơ đã có) }`; blank `{ totalBlankCount, totalFieldCount, reQaCount, unmatchedRowCount, sheetRowCount }`;
overwrite `{ totalOverWriteCount, totalSkippedChecked, reQaCount, unmatchedRowCount, sheetRowCount }` (Task 77). Kết quả import: `{ message, totalDataFields, reQaCount }` (blank / overwrite nối ", n hồ sơ về Chờ QA" vào `message`; server không đo thời gian; muốn đo thì đo từ phía client).

## Ghi dữ liệu — một transaction

1. Ngoài transaction: kiểm như bảng trên; đọc sheet rồi đọc cấu hình ghép (`ResolveImportMappingAsync`).
2. Mở transaction → khoá dòng `ProjectDocumentType (ProjectId, DocumentTypeId)` bằng `UPDLOCK, HOLDLOCK`, chờ tối đa 5 giây
   (`SubmissionConst.IMPORT_LOCK_TIMEOUT_MILLISECONDS`); hết giờ → `310`. Rồi khoá dòng `Project` và đọc lại trạng thái (Task 77.5): dự án vừa sang nghiệm thu / hết hạn → `341` / `313` / `323`.
3. Đọc lại hồ sơ / dữ liệu **và cấu hình ghép sau khi khoá** (Task 67, không đọc lại sheet) → dựng kế hoạch (sheet ≥ 5.000 dòng thì chạy song song, kết quả giống tuần tự).
4. Có thay đổi: bulk insert / update (`EFCore.BulkExtensions`, lô 100.000), hồ sơ đã QA bị đổi ô về Chờ QA + vào đợt QA (blank / overwrite, Task 77) + audit → `SaveChanges` → commit. Không có gì: commit
   rỗng, **không** ghi audit. Lỗi bất kỳ → rollback toàn bộ. Vi phạm unique index (import song song lọt khoá) → `310`.

## Hiệu năng — sheet 20.000 dòng × 30 trường (600.000 dữ liệu)

Đo ngày 2026-10-17 trên máy dev (SQL Server 2022 trong Docker, build Debug), `appsettings.json` đã **tắt MARS**, dự án mới tạo:

| API | Thời gian | API | Thời gian |
|---|---|---|---|
| verify append | 4,7 s | import append | **50,8 s** (mục tiêu < 60 s: đạt) |
| verify blank (20.000 ô) | 15,9 s | import blank | 27,2 s |
| verify overwrite (20.000 ô) | 3,9 s | import overwrite | 11,7 s |

Cùng code nhưng bật MARS: import append 383,7 s.

Lưu ý: **MARS + bulk**: bulk async trên kết nối MARS chết giữa chừng (`BeginExecuteNonQuery requires an open and available Connection`),
transaction phía SQL Server vẫn mở và giữ khoá → mọi import sau của loại văn bản đó nhận `310` tới khi `KILL` session. Bulk sync thì chạy
đúng nhưng chậm 8 lần. Vì vậy `SO_HOA_DB` để `MultipleActiveResultSets=False` (đổi 2026-10-17); môi trường deploy cũng phải tắt.

Lưu ý: `SubmissionRepository` đọc `SubmissionData` và chạy bulk bằng API **sync** (`ToList`, `BulkInsert`, `BulkUpdate`): SqlClient đọc / ghi cột
`nvarchar(max)` ở chế độ async chậm hàng chục lần (verify blank 101 s → 13,9 s khi đổi sang sync). Đừng "sửa" lại thành `ToListAsync`.

Lưu ý: Lô bulk 4.000 → 100.000: mỗi lô tốn vài lượt đi – về (~150 ms mỗi lượt ở môi trường Docker này), 150 lô chiếm gần hết thời gian
(insert 600.000 dữ liệu 88 s → ~35 s). Cả import trong một transaction nên lô lớn không đổi khả năng rollback.

## Import từ file Excel chạy nền

Task 24 (2026-11-12): cùng 3 kiểu, cùng mọi kiểm tra và cùng hàm dựng kế hoạch / ghi với Google Sheet (`SubmissionService` truyền nguồn đọc
vào `Load*SheetAsync`, `Import*Async`); chỉ khác nguồn là `IExcelReaderExternal`. Import Google Sheet ở trên giữ nguyên, vẫn đồng bộ.
Luồng FE: tải file → chọn **một** kiểu + sheet + cột → chạy thử đúng kiểu đó → xác nhận → import (nhận `jobId`) → hỏi trạng thái mỗi 2 giây.
Đổi kiểu phải chạy thử lại; luật này **chỉ FE giữ**, BE không lưu trạng thái chạy thử (job tự kiểm lại toàn bộ nên bỏ chạy thử cũng không ghi sai).

| Endpoint (`api/construction/submission/import/excel/...`) | Việc |
|---|---|
| `POST upload` (multipart `file`) | Kiểm `.xlsx`, 1 byte – 20 MB → lưu MinIO private → `{ fileKey, fileName, sheets: [{ sheetName, headers }] }`; không sheet nào có header → `343` |
| `POST append/verify`, `blank/verify`, `overwrite/verify` | Chạy thử, không ghi DB, trả đúng DTO verify Google. Body = body Google + `fileKey` + `sheetName`; overwrite **bỏ** `url` |
| `POST append`, `blank`, `overwrite` | Kiểm sớm dự án, loại văn bản, `fileKey`, có server queue `import` (`211`) → đẩy `SubmissionImportJob` → `{ jobId, status: 0, fileName }` |
| `GET job/{jobId}` | `status` 0 chờ / 1 chạy / 2 xong / 3 lỗi, `fileName`, `resultMessage` (khi 2, giống message import Google), `errorMessage` (khi 3) |

- `fileKey` = `construction/submission-import/{yyyyMMdd}/{userId}/{guid}/{tên file đã làm sạch}`. Key đi qua FE nên mọi API nhận key kiểm
  đúng prefix, đúng 4 phần và phần `userId` là người gọi (`EnsureExcelFileOwnedBy`); sai hoặc file đã bị dọn → `343` "File không tồn tại hoặc
  đã hết hạn". Tên file lấy từ cuối key cho job và audit, không nhận từ FE.
- Giới hạn → `343`: chỉ `.xlsx` mở được bằng ClosedXML, ≤ 20 MB, ≤ 100.000 dòng dữ liệu (đếm cả dòng trống giữa). `RequestSizeLimit` = 25 MB để
  file hơi quá cỡ vẫn vào tới service nhận `343`, không phải HTTP 413.
- Ô đọc bằng `GetFormattedString`: ngày, số, kết quả công thức đúng như hiển thị; dòng trống giữa vẫn giữ nên `IndexGoogleSheet` đúng dòng thật. Dự án **chưa gắn Google Sheet** vẫn import Excel được.
- Job (queue `import`, 1 worker vì import khoá theo cặp dự án + loại văn bản) chạy lại toàn bộ kiểm tra (gồm `337` theo `userId` của job, Task 77.10) — dự án có thể vừa sang `DONE` /
  `ACCEPTING`, người khác vừa import — rồi dựng kế hoạch trong transaction có `LockImportAsync`. `importedBy` và audit là người tải (`userId`
  truyền vào job, không có HttpContext); nội dung audit thêm "từ file Excel {tên file}, sheet {sheet}".
- **Không retry với mọi lỗi**: lỗi dữ liệu thử lại vẫn sai, lỗi hạ tầng tự retry dễ ghi 2 lần. Lỗi nghiệp vụ trả đúng câu của mã, lỗi khác →
  "Import thất bại, hãy thử lại"; người dùng xem lỗi rồi bấm import lại. Kết quả là chuỗi job trả về, Hangfire giữ ở trạng thái Succeeded.
- Chỉ người tạo xem được job; người khác, job không phải import, hoặc job đã bị Hangfire xoá (Succeeded sau 24 giờ) → `344`.
- File giữ 1 ngày theo thư mục ngày, dọn chung `SubmissionExportCleanupJob` ([14](14-ho-so-xoa-xuat.md)); không xoá ngay sau import để chạy
  kiểu khác trên cùng file trong ngày. File tải lên hỏng / không có header cũng nằm lại tới lượt dọn.

| # | Case đã chốt (2026-11-11) | Chốt |
|---|---|---|
| 24.1 | Kiểu import | Cả 3 kiểu như Google Sheet; mỗi lần chọn 1 kiểu, chạy thử và import đúng kiểu đó |
| 24.2 | Cái gì chạy nền | Chạy thử trả ngay; import thật đẩy job Hangfire, FE hỏi trạng thái |
| 24.3 | Giới hạn file | `.xlsx`, ≤ 20 MB, ≤ 100.000 dòng dữ liệu |
| 24.4 | Giữ file trên MinIO | 1 ngày rồi xoá (như file export) |

Lưu ý: `S3FileStorageExternal` không tách "không có object" khỏi lỗi khác, nên MinIO sập cũng báo `343` "đã hết hạn". Lưu ý: Chuỗi số theo culture của
server (`1,234,567.50` hay `1.234.567,50`), có thể khác Google Sheet (theo cài đặt file sheet). Lưu ý: Job đụng import / xoá đồng bộ cùng cặp
dự án + loại văn bản thì chờ khoá 5 giây rồi Failed `310`, không tự thử lại.

Đã kiểm 2026-11-12 gọi API thật trên DB dev (ZZTEST24, đã xoá; MinIO chung đầy ổ nên dùng S3 giả lập cục bộ qua `S3__*`): verify Excel = Google 3 kiểu; 1.000 hồ sơ / 6.000 ô khớp từng ô bản Google; import lại → 0, không audit; overwrite `false` / `true`, blank; `306`–`344`, `211`; job lỗi Failed không retry; dự án sang `DONE` / `ACCEPTING` khi job chờ → Failed; 2 job tuần tự. **Chưa đo** hiệu năng.
Lưu ý: Server import chết đột ngột vẫn coi là sống tới 90 giây (`SERVER_ALIVE_SECONDS`): job tạo lúc đó nằm chờ tới khi server lên lại. Lưu ý: Excel dùng chung câu `306` "Google Sheet không có dữ liệu" và `Action` audit "…từ Google Sheet" (chỉ `Content` ghi "từ file Excel").

## Xem file — proxy

`GET proxy-file?url=`: `url` phải là `FileUrlS3Object` của ít nhất một hồ sơ (không thì `305`; `url` rỗng bị model binding chặn `400`), và người gọi
phải xem được **ít nhất một** hồ sơ đó theo luật xem chi tiết `EnsureCanViewAsync` (Admin, Leader có `ViewAllSubmission` của cặp, Data / QA
đang giữ) — không thì `820` của hồ sơ đầu tiên (Task 54A). BE tải bằng `HttpClient`
(`IFileDownloadExternal` → `HttpFileDownloadExternal`) và trả **stream** `application/pdf`, `Content-Disposition: inline`,
`Cache-Control: private, max-age=300`. Link không phải http(s), lỗi mạng, HTTP lỗi hoặc `Content-Type` khác `application/pdf` /
`application/octet-stream` → `315` (vẫn `ApiResponse` JSON, HTTP 200). FE kiểm `Content-Type` của response: JSON là lỗi.
FE phải gọi bằng `HttpClient` kèm Bearer token rồi tạo blob URL (iframe không gửi được header token).

## Đã kiểm thực tế

Ngày 2026-10-17, gọi API thật bằng `admin` trên dự án test (sheet tạo qua API dự án, ghi dữ liệu bằng tài khoản OAuth) — 33/33 đạt:
verify append = import append; append lần 2 → 0; `ABC.pdf` trong DB, sheet `abc.pdf` → không tạo mới, blank điền đúng hồ sơ đó;
dòng trống ở giữa → `IndexGoogleSheet` đúng dòng thật; blank thêm data cho trường chưa có data; overwrite: giá trị giống cũ không
đếm, `CHECKED` bị bỏ qua / ghi được khi `overwriteChecked = true`, audit có giá trị cũ / mới, 0 thay đổi không ghi audit; lỗi `306`,
`307` (sai tên cột, sai `columnImport`), `308` (kèm số dòng), `309`, `311`, `312`, `313` (cả verify), `314`; 2 append đồng thời
200 dòng → một tạo 200, một chờ khoá rồi tạo 0, không trùng; proxy PDF → `%PDF` inline, link HTML → `315`, url ngoài hồ sơ → `305`;
không token → `401`; Swagger nhóm `construction` đủ 7 API. 2026-11-24 (Task 54A, `ZZTEST54A` đã dọn; `348` đã gỡ khỏi import ở 63A):
proxy: Data giữ → PDF, Data khác → `820`, Leader của cặp / Admin → PDF, file gắn 2 hồ sơ của 2 Data → cả hai PDF. Chưa kiểm import Excel (MinIO đầy, `209`).

## Giới hạn

Lưu ý: Chưa kiểm: thiếu quyền → `403`. Rollback đã kiểm bằng cách dừng API giữa lúc bulk insert (đã chèn 20.000 hồ sơ + 396.000 dữ liệu
trong transaction): DB không còn hồ sơ, dữ liệu, audit nào của lần import đó. Lỗi `308` / `314` liệt kê **mọi** dòng lỗi (message rất dài).

Lưu ý: Sheet dự án do tài khoản OAuth tạo trong thư mục `GoogleFolderId`; reader dùng **service account**, nên thư mục / sheet phải share cho
`client_email` của service account (người dùng tự share) — không thì `203`.
Lưu ý: Trường thêm vào loại văn bản **sau** khi gắn vào dự án không tự vào cấu hình `ProjectDocumentTypeDocumentField` (hành vi của
[07-du-an.md](07-du-an.md)), nên import không thấy trường đó cho tới khi cấu hình dự án được cập nhật.
Lưu ý: `proxy-file` tìm `FileUrlS3Object` không có index (cột `nvarchar(1000)` vượt giới hạn khoá index) → quét bảng `Submission` mỗi lần
xem file. Bảng lớn thì nên đổi sang tìm theo `Id` hồ sơ — đổi contract FE, hỏi trước. Chấp nhận `application/octet-stream` vì MinIO
thường lưu PDF với kiểu này, nên file không phải PDF mà có kiểu đó vẫn lọt.

> **Tiếp:** [12-ho-so-kiem-tra.md](12-ho-so-kiem-tra.md) — xem, lọc và kiểm tra hồ sơ sau khi import.
