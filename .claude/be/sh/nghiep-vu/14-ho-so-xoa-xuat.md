# Hồ sơ — xoá và xuất Excel (Construction)

> **Phần 14/22** · trước: [13-ho-so-qa.md](13-ho-so-qa.md) · mục lục: [README.md](README.md)

Hai thao tác trên màn danh sách hồ sơ của một dự án + loại văn bản: chọn hồ sơ để xoá, hoặc tải danh sách theo bộ lọc
hiện tại về Excel. Cùng `SubmissionController` và cùng bộ lọc với [12-ho-so-kiem-tra.md](12-ho-so-kiem-tra.md#bộ-lọc-chung).

## Các chức năng

| Endpoint (`api/v1/construction/submission/...`) | Quyền | Việc |
|---|---|---|
| `DELETE` (gốc, `ids` trong body) | `Function.Construction.Submission.Delete`, chỉ Admin / SuperAdmin | Xoá mềm nhiều hồ sơ, tối đa 500 mỗi lần |
| `GET export-excel` + bộ lọc chung | `Function.Construction.Submission.Export` | Tải `.xlsx` theo bộ lọc |
| `POST export-excel/job` + bộ lọc chung + `requestId` | `Function.Construction.Submission.Export` | Tạo tác vụ nền xuất Excel, trả `jobId` (id tác vụ) |
| `GET export-excel/job/{jobId}` | `Function.Construction.Submission.Export` | Trạng thái tác vụ + link tải mới mỗi lần gọi khi xong |

## Xoá hồ sơ

Body `DeleteSubmissionDto`: `{ projectId, documentTypeId, ids: [] }`. Mọi hồ sơ trong `ids` phải thuộc đúng dự án và loại văn bản đó.

| Lỗi | Mã |
|---|---|
| Không phải Admin / SuperAdmin, kể cả có quyền `Delete` (Task 32); kiểm trước mọi lỗi dưới | `400` "Chỉ Admin được xoá hồ sơ" |
| Dự án không tồn tại / đã xoá | `303` |
| Dự án `DONE` (trừ SuperAdmin) | `316` |
| Dự án hết hạn `EXPIRED` (trừ SuperAdmin) | `323` |
| Không chọn hồ sơ, hoặc trên 500 Id (Id trùng được bỏ trước khi đếm) | `400` |
| Id không tồn tại hoặc đã xoá; liệt kê các Id thiếu | `305` |
| Hồ sơ thuộc dự án / loại văn bản khác | `319` |
| Hồ sơ đang sửa (`StatusCheck = 2`) hoặc đang QA (phiếu `ACTIVE` / `REJECTED`), **kể cả** SuperAdmin; liệt kê Id; kiểm trước `325` | `336` |
| Hồ sơ đã kiểm tra (`StatusCheck = 1`), trừ SuperAdmin; liệt kê Id | `325` |
| Import cùng loại văn bản đang giữ khoá quá 5 giây | `310` |

Luật:

- Hồ sơ **chưa kiểm tra** (`0`) xoá được. Hồ sơ **đã kiểm tra** (`1`), kể cả đã QA Đạt, chỉ SuperAdmin xoá được. Từ 18C
  ([18-qa-cham-mau.md](18-qa-cham-mau.md#18c--phiếu-qa), R8) hồ sơ **trả lại** (`2`) và hồ sơ trong phiếu QA chưa chốt không ai xoá được.
- Một lần xoá là một transaction. Trước khi đọc hồ sơ, lệnh khoá dòng `ProjectDocumentType` như import
  ([11-ho-so-import.md](11-ho-so-import.md#ghi-dữ-liệu--một-transaction)), nên xoá và import cùng loại văn bản không chạy song song.
  Task 40: đọc văn bản `WITH (UPDLOCK, ROWLOCK)` (`GetByIdsForUpdateAsync`), nên Check / QA đang ghi dở thì chờ nó commit rồi mới xét
  `325` / `336` trên trạng thái mới — hết hở xoá nhầm văn bản vừa kiểm. Thứ tự khoá cặp → văn bản; Check / QA cũng theo thứ tự này để không deadlock ([12](12-ho-so-kiem-tra.md)).
- Xoá mềm hồ sơ (`Deleted`, `DeletedBy`, `DeletedDate`) và toàn bộ `SubmissionData` của chúng. `SubmissionLog` và `SubmissionQaLog` giữ nguyên.
- Ghi `AuditLog` action `Xóa văn bản`, type `Delete`, mô tả `Xóa N văn bản của dự án …, loại văn bản Id = …`. Giá trị cũ là danh sách
  `Id, FileName, ProfileRange, Box, StatusCheck, StatusQa` của từng hồ sơ.
- Cùng transaction, sau khi lưu xoá (Task 32): gỡ người giữ, trừ phiếu nhập liệu, xét `DONE` qua `ReleaseDeletedSubmissionsAsync`
  ([23](23-chia-phieu.md#nối-vào-luồng-kiểm-tra--qa)); rồi dự án đủ điều kiện thì tự vào nghiệm thu ([22](22-nghiem-thu-du-an.md#tự-chuyển-trong-reviewqa--check--delete)).
- Trả `{ deletedSubmissionCount, deletedDataCount }`.

Sau khi xoá, import lại cùng khoá sẽ tạo hồ sơ mới: snapshot lúc import và unique index (`[Deleted] = 0`) đều bỏ qua bản đã xoá.

Lưu ý: Xoá **không** xoá file trên MinIO (`FileUrlS3Object`): object vẫn nằm trong kho. Muốn dọn kho thì thêm bước xoá object riêng, và
hỏi trước vì không khôi phục được. Đừng gắn việc này vào `Delete` khi chưa được duyệt.

Lưu ý: Lịch sử kiểm tra và QA của hồ sơ đã xoá vẫn nằm trong DB. Lịch sử toàn dự án (`logs`) vẫn hiện tên file nhờ `IgnoreQueryFilters`,
còn các API theo `{id}` của hồ sơ đã xoá trả `305`.

## Xuất Excel

`GET export-excel` nhận bộ lọc chung (`projectId`, `documentTypeId`, `statusCheck`, `statusQa`, `keyword`, hai cặp trường), cột tuỳ chọn
`columns` (Task 27) và **không** phân trang: xuất mọi hồ sơ khớp bộ lọc, sắp theo `Id` (thứ tự import). Dùng chung `SubmissionQuery.ApplyFilter` với danh sách, nên số dòng bằng `count.total` cùng bộ lọc.

- Tên file `{Tên dự án}_{Tên loại văn bản}_{yyyyMMddHHmm}.xlsx`. Sheet mang tên loại văn bản.
- Hàng 1 là tiêu đề, in đậm và cố định. Độ rộng cột tự chỉnh theo 200 dòng đầu, kẹp trong khoảng 8–60.
- Luôn có 4 cột gốc `STT`, `Tên file`, `Hồ sơ`, `Hộp`; sau đó là các cột tuỳ chọn đã chọn (bảng dưới), mặc định không chọn cột nào như 5sdb.
- Sau đó là các trường có `IsShowTableView = true` của cấu hình dự án + loại văn bản, theo `OrderTableView`. Ô chưa có dữ liệu để trống.
- Trạng thái ghi bằng chữ: `Chưa kiểm tra` / `Đã kiểm tra` / `Trả lại`; `Chưa QA` / `Đạt` / `Không đạt`. Ngày theo `dd/MM/yyyy HH:mm:ss`.
  Cột người ghi họ tên (`FullName`, trống thì tên đăng nhập); user đã xoá cứng thì để trống.
- Xuất được cả khi dự án `DONE`. Không đổi trạng thái, không ghi audit.
- Xuất chỉ cho Admin / SuperAdmin hoặc Leader đang hoạt động của dự án để làm báo cáo (Task 25, cả `export-excel/job`); nhân viên
  không xuất được (`337`). **Lọc theo người giữ** như số "Sẽ xuất" của `count` (Task 93, lật luật Task 25): Leader thiếu
  `Assignment.ViewAllSubmission` chỉ xuất văn bản mình đang giữ (`SubmissionUser`), Admin / Leader có quyền đó xuất đủ. Áp cả sheet "Gom hồ sơ" và xuất Google Sheet.

### Cột tuỳ chọn

FE gửi lặp `?columns=checkStatus&columns=checkedBy` (hộp tick, mặc định không tick). Mã nằm ở `SubmissionConst.EXPORT_COLUMNS`.

| Mã | Tiêu đề | Nguồn |
|---|---|---|
| `fileUrl` | Đường dẫn | `FileUrlS3Object` (link S3) |
| `checkStatus` | Trạng thái kiểm tra | `StatusCheck` |
| `checkedBy` / `checkedDate` | Người kiểm tra / Thời gian kiểm tra | `SubmissionLog` mới nhất: người kiểm thật (Admin / Leader kiểm hộ thì là họ) |
| `qaStatus` | Trạng thái QA | `StatusQa` |
| `qaBy` / `qaDate` | Người QA / Thời gian QA | `Submission.QaBy` / `QaDate` — lần chấm gần nhất |
| `qaReason` | Lý do QA | `QaReason` |
| `modifiedBy` / `modifiedDate` | Người sửa cuối / Ngày sửa cuối | `ModifiedBy` / `ModifiedDate` |

- Thứ tự cột luôn theo bảng, không theo thứ tự FE gửi; mã trùng bỏ trùng, so khớp không phân biệt hoa thường
  (`SubmissionDomainService.NormalizeExportColumns`). Mã lạ → `400` "Cột xuất không hợp lệ: {mã}", kiểm sau `337`, trước khi tạo job.
- `SubmissionLog` chỉ được đọc khi chọn `checkedBy` / `checkedDate`.
- Sửa sau QA đưa `StatusQa` về `Chưa QA` nhưng giữ `QaBy` / `QaDate` ([13](13-ho-so-qa.md)): cột Người QA vẫn là người chấm gần nhất. Đúng dữ liệu.
- Lưu ý: Không gửi `columns` thì file không còn 8 cột trạng thái / người như trước Task 27; FE phải thêm hộp tick.

| Lỗi | Mã |
|---|---|
| Dự án / loại văn bản không tồn tại, hoặc loại văn bản chưa gắn dự án | `303` / `301` / `312` |
| Không phải Admin và không là Leader đang hoạt động của dự án (kiểm sau ba mã trên) | `337` |
| Mã trong `columns` không có trong bảng cột tuỳ chọn | `400` |
| Số hồ sơ vượt `EXPORT_EXCEL_MAX_ROWS` (500.000), đếm trước khi đọc dữ liệu: "…hãy lọc bớt hoặc xuất ra Google Sheet"; xuất Google Sheet giữ trần 1.048.575 câu cũ | `322` |

Lỗi nghiệp vụ không trả file: controller trả `ApiResponse` JSON với HTTP 200. FE phải kiểm `Content-Type` của response như `proxy-file` ([11-ho-so-import.md](11-ho-so-import.md#xem-file--proxy)).

Lưu ý: Toàn bộ dòng và các ô trường của hồ sơ xuất (dictionary) vẫn nạp vào RAM, workbook ClosedXML vẫn dựng cả trong RAM; tác vụ nền chỉ bỏ được
bản `byte[]` của file (ghi thẳng ra file tạm). Vì vậy trần Excel hạ còn 500.000. Muốn bớt RAM thật phải ghi SAX (`OpenXmlWriter`) + đọc theo lô.

Bẫy plan cache (đo 2026-10-25 trên DB dev chung, đã sửa 2026-12-04): câu đọc `SubmissionData` trong `FindExportTable` từng có
`SubmissionId IN (subquery Submission)`. Plan dựng cho dự án nhỏ (15 hồ sơ) là nested loops; dùng lại cho 20.000 hồ sơ × 30 trường thì chạy
**hơn 10 phút**, dừng ở `CommandTimeout = 600`. Nay câu đọc ô chỉ lọc dự án + loại văn bản + danh sách trường, đọc theo luồng
(`AsAsyncEnumerable`) và chỉ giữ ô của hồ sơ đã nạp ở câu trên; `FindProfileSummarySource` ([35](35-bang-gop-theo-ho-so.md)) cũng vậy.
Đo trên LocalDB riêng (không tái hiện được treo): cặp 20.000 hồ sơ 2,9–5,3 s, lọc còn 1 hồ sơ 0,7 s; file ra trùng từng ô với trước khi sửa.
Đừng đưa lại điều kiện `SubmissionId` vào câu SQL đọc ô (lọc theo id chỉ làm trong RAM), và đừng "sửa" bằng `DBCC FREEPROCCACHE`.

Lưu ý: Mọi ô được ghi dạng chuỗi (`SetValue(string)`), kể cả `STT`. Excel sẽ coi số là văn bản và không tính được tổng. Muốn ô số
thì đổi `ExcelExternal` và kiểu dữ liệu của hàng, đừng xử lý ở FE.

## Xuất Excel chạy nền

Cùng bộ lọc, cùng nội dung file với `GET export-excel`, chạy trong [khung tác vụ nền](36-tac-vu-nen.md) Kind `SUBMISSION_EXPORT_EXCEL`, queue
`export` (Task 93; tối đa `ExportWorkerCount` = 2 tác vụ xuất cùng lúc). Route và dạng trả giữ nguyên để FE cũ chạy. Xuất Google Sheet cùng
khuôn: [29](29-xuat-google-sheet.md). `includeProfileSummary` thêm sheet "Gom hồ sơ": [35](35-bang-gop-theo-ho-so.md).

1. `POST export-excel/job`: kiểm `303` / `301` / `312` / `337` / `400` mã cột / phiếu QA, tính người giữ, đếm → `322`; chốt tên file theo giờ VN
   và `objectKey` `construction/submission-export/{yyyyMMdd}/{guid}.xlsx` **một lần**; `EnqueueAsync` với `ExclusiveKey =
   export-excel:{userId}:{projectId}:{documentTypeId}` → `{ jobId, status: 0, fileName }`. `ParametersJson` = `{ RestrictedUserId, FileName,
   ObjectKey, Request }`. Lỗi kiểm trước → không tạo tác vụ.
2. Handler `SubmissionExportBackgroundTaskHandler` (cùng class cho 2 Kind) gọi `ExportExcelFromJob`: kiểm lại quyền, bộ lọc, phiếu QA theo
   **người tạo** và đếm lại trần (dữ liệu có thể đổi khi chờ), đọc bảng (30), ghi workbook ra file tạm của hệ điều hành (60), tải lên MinIO (90),
   xoá file tạm trong `finally`, trả `ResultJson = { ObjectKey }`.
3. `GET export-excel/job/{jobId}` mỗi 2–3 giây. Xong thì mỗi lần gọi sinh link ký sẵn mới 15 phút (`attachment` kèm tên file) từ `ResultJson`.

| `status` | Trạng thái tác vụ |
|---|---|
| `0` Đang chờ | Chờ |
| `1` Đang chạy | Đang chạy, Đang thử lại |
| `2` Xong, có `downloadUrl` | Thành công |
| `3` Lỗi, có `errorMessage` | Lỗi |

| Lỗi | Mã |
|---|---|
| Đang có tác vụ xuất Excel của chính mình cùng cặp (người khác không bị chặn); cùng `requestId` thì nhận lại tác vụ cũ | `212` |
| jobId không phải số, không có, đã dọn (30 ngày), của người khác, hoặc là tác vụ xuất Sheet | `326` |
| Tác vụ Thành công nhưng file đã bị dọn (`IFileStorageExternal.ExistsAsync` false) | `352` "File đã hết hạn" |
| Không có server nào nghe queue `export` | `211` |

- Thử lại chỉ lỗi tạm thời của khung: deadlock, Google 429 / 5xx, mất mạng, hết giờ, **MinIO / S3 trả 5xx** (`AmazonS3Exception` qua
  `InnerException` của `209`). Chạy lại ghi đè đúng `objectKey` cũ nên không có file mồ côi. Lỗi nghiệp vụ (`322`, `337`…) → Lỗi ngay.
  `errorMessage` là câu nghiệp vụ hoặc câu chung của khung, không lộ lỗi hệ thống. Xong / lỗi báo `EXPORT_DONE` / `EXPORT_FAILED` ([37](37-thong-bao.md)).
- `SubmissionExportCleanupJob` (giữ nguyên) chạy `BackgroundJob:Jobs:SubmissionExportCleanup` (`0 2 * * *` giờ VN), xoá thư mục ngày cách hôm
  nay 2–8 ngày, dọn cả file Excel tải lên để import ([11](11-ho-so-import.md#import-chạy-nền-google-sheet--excel)). Tác vụ Thành công còn 30
  ngày chỉ là lịch sử: file đã dọn thì `352`.

Lưu ý: MinIO đầy ổ trả `507` ("minimum free drive threshold") cũng là 5xx nên tác vụ thử lại đủ 3 lần (~7,5 phút) rồi mới Lỗi `209`.
Đúng luật khung; đừng "sửa" bằng cách bỏ S3 khỏi lỗi tạm, vì MinIO 503 lúc khởi động lại là lỗi cần thử lại.

Lưu ý: MinIO dev nằm sau Cloudflare: HEAD **đầu tiên** trên object mới đuôi `.xlsx` / `.zip` / `.pdf` / `.docx` / `.csv` trả `403` (lượt sau `200`, GET không
bị), nên lượt hỏi job đầu từng báo `210` dù tác vụ Thành công. `S3FileStorageExternal.ExistsAsync` hỏi lại khi `403` (`StorageConst.EXISTS_HEAD_ATTEMPTS` = 2): đừng gỡ vòng này, đừng coi `403` là "không có object" (báo nhầm `352`).
Lưu ý: Cloudflare lưu đệm file tải qua link ký sẵn theo nguyên URL: link **đã tải một lần** vẫn tải được sau hạn (`cf-cache-status: HIT`), link chưa
ai mở thì hết hạn đúng (`403 Request has expired`), sai chữ ký vẫn `403`. Chặn hẳn phải sửa luật cache Cloudflare của bucket (hạ tầng), không sửa ở code.

Lưu ý: Máy đồng đội chạy code cũ cùng DB vẫn nhận tác vụ queue `export` (bẫy ở [36](36-tac-vu-nen.md)); kiểm `HangFire.Server` trước khi test.

## Đã kiểm thực tế (xuất nền)

Task 93 (2026-12-03, Debug cổng 5347, DB dev chung qua tunnel, máy đồng đội đã tắt; script `test93.py` trong scratchpad, dự án tạm
`ZZTEST93` + role tạm `ZZTEST93_LD` (Leader bỏ `ViewAllSubmission`) + một Sheet đích riêng, dọn hết về 0): lượt chính 20/23, lượt trần 9/9.

- Qua: "Sẽ xuất" = số dòng file (Admin 6, Leader có quyền 6, Leader thiếu quyền giữ 3 → 3); cùng `requestId` → cùng tác vụ; `212` khi chính mình
  đang xuất cùng cặp, người khác vẫn tạo được; `326` người khác / sai loại; Sheet 3 dòng giữ + tab "Gom hồ sơ", chạy lại không dòng dư; `212`
  cùng tab, tab khác cùng file chạy; Leader bị gỡ trước khi chạy → Lỗi ngay `337`; không còn file tạm. Hạ tạm trần Excel 5 / Sheet 7: `322`
  câu gợi ý Google Sheet ở cả `/job` lẫn `GET export-excel`, không tác vụ rác; Sheet 6 dòng vẫn chạy, 8 dòng → `322` câu cũ; `EXPORT_DONE` chỉ
  người tạo, `EXPORT_FAILED` người tạo + Admin kèm lý do.
- MinIO đầy (`507`) lúc đó: 3 tác vụ Excel thử lại đủ 3 lần rồi Lỗi `209` (kiểm được nhánh thử lại). Hai ca FAIL còn lại là lỗi script.
- Task 98 (2026-12-04, LocalDB `ZZTEST98` + MinIO thật, bản build hạ hạn link 2 phút, Chrome thật, 13/13): Thành công, link đúng `X-Amz-Expires`,
  tải mở được; quá ngưỡng FE hỏi lại job lấy link mới; xoá object → `352`, Xuất lại được; kèm gom hồ sơ ra 2 sheet ([35](35-bang-gop-theo-ho-so.md)).

Số đo trước Task 93 (2026-10-25, job Hangfire cũ, Release, DB qua tunnel `cloudflared` ~130 ms mỗi câu, 20.000 hồ sơ × 30 trường, file 5,06 MB):
`GET export-excel` 9,4–13,3 s; job một mình 18,6 s gồm upload; 5 lượt cùng lúc RAM đỉnh 782 MB (nền) so với 1.177 MB (`GET` cũ). Bấm 5 lần liền:
tối đa 2 chạy cùng lúc. Dọn file: còn thư mục 0, 1 và 9 ngày trước, mất 2, 3, 8. `DELETE` hồ sơ gọi thật ở Task 32 (2026-11-14, `ZZTEST32` đã dọn):
Leader / Data / QA `403`, SuperAdmin xoá được, phiếu 4 → 3, về 0 → `CANCELLED`; chưa kiểm khoá import `310`.

> **Tiếp:** [15-han-du-an.md](15-han-du-an.md) — hạn dự án, job kiểm tra hạn và mail báo.
