# Module sử dụng

> **Phần 9/10** · trước: [08-module-luu-tru.md](08-module-luu-tru.md) · tiếp: [10-module-thu-nop.md](10-module-thu-nop.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-KT-B, KHO-DV-A, KHO-KT-C).

Service của `Module/Usage` (schema `sudung`): công bố hồ sơ cho độc giả theo Luật Lưu trữ 2024 Đ43, trưng bày chuyên đề.

## Mức công bố và khoanh vùng

| Cột (`ArchiveDossier`) | Ý nghĩa |
|---|---|
| `PublishLevel` | 1 Ẩn (mặc định, kể cả hồ sơ cũ khi áp migration), 2 Công bố mục lục, 3 Công bố toàn văn (`PublishConst.LEVEL_*`) |
| `PublishNationalityScope` | null = cả hai, 1 Trong nước, 2 Nước ngoài (`ReaderConst`) |
| `PublishOrganizationScope` | null = cả hai, 1 Nội bộ, 2 Bên ngoài |

Lưu ý: chốt cũ "hồ sơ mode 01/02 luôn tìm được ở mục lục" bỏ. Độc giả chỉ thấy hồ sơ Đang lưu có `PublishLevel ≥ 2` và khớp khoanh vùng.
Mức Ẩn thì hai cột khoanh vùng luôn null.

Ràng buộc theo chế độ sử dụng (`Mode`): 03 Mật chặn mọi mức công bố (`3009`), 02 Có điều kiện chặn toàn văn (`3003`).
Sửa, khôi phục hoặc gia hạn hồ sơ làm `Mode` không còn cho phép mức đang công bố thì `ArchiveEditService.SaveDossier` tự hạ: 02 về mục lục,
03 về Ẩn và xoá khoanh vùng, ghi nhật ký `PUBLISH_UPDATE`. Đổi về 01 không tự nâng lại, phải gửi đề xuất.

## Đề xuất và duyệt (`PublishRequestService`)

| Bảng (`sudung`) | Nội dung |
|---|---|
| `PublishRequest` | `Code` CB-yyyy-nnn (unique), lý do, trạng thái Chờ duyệt / Đã duyệt / Từ chối, người đề xuất, người quyết, ghi chú quyết |
| `PublishRequestDossier` | Mỗi hồ sơ một dòng: mức và hai khoanh vùng cũ / mới, `Applied`, `SkipReason`. Unique (`RequestId`, `DossierId`) |

- `CreateRequest`: tối đa 1000 hồ sơ, hồ sơ phải Đang lưu (`3008`), không nằm trong đề xuất Chờ duyệt khác (`3002`), phải có thay đổi
  (`3004`). Kiểm và cấp số chạy trong transaction có `sp_getapplock` nên hai người gửi cùng lúc không trùng số, không trùng hồ sơ chờ.
- Hạ mức: người có `Publish.Approve` gửi đề xuất mà mọi hồ sơ có mức mới ≤ cũ và khoanh vùng không rộng hơn thì duyệt ngay. Trộn nâng
  và hạ thì vẫn chờ duyệt.
- `ApproveRequest` / `RejectRequest`: khoá dòng đề xuất (`UPDLOCK, ROWLOCK`), đã quyết thì `3006`; không tự duyệt đề xuất của mình
  (`3005`); từ chối bắt buộc ghi chú (`3007`).
- Lúc duyệt kiểm lại từng hồ sơ: hết Đang lưu hoặc đổi chế độ sau khi đề xuất thì bỏ qua, ghi `SkipReason`, các hồ sơ khác vẫn áp.
- Mỗi hồ sơ áp một dòng nhật ký `PUBLISH_UPDATE`; thông báo gửi sau khi commit (đề xuất mới cho người duyệt, kết quả cho người đề xuất).

Bẫy: áp mức công bố KHÔNG đổi `ModifiedDate` và `AipOutdated` của hồ sơ. `ArchiveAipService` coi `ModifiedDate` là mốc phiên bản AIP;
mức công bố không nằm trong gói nên đừng "tiện tay" cập nhật hai cột này.

## Trưng bày chuyên đề

`Topic` thêm `IsPublic` và hai khoanh vùng. `PUT archive/topic/{id}/public` cần `Publish.Approve`, tắt công khai thì xoá khoanh vùng.
`PublishedDossierCount` đếm hồ sơ Đang lưu của chuyên đề có mức ≥ 2.

## Quyền, route, mã lỗi

| Key | Cấp mặc định |
|---|---|
| `Function.SuDung.Publish.View` | Lưu trữ viên, Phục vụ độc giả, Lãnh đạo |
| `Function.SuDung.Publish.Propose` | Lưu trữ viên |
| `Function.SuDung.Publish.Approve` | Lãnh đạo lưu trữ |

Route `api/v1/usage/publish`: GET danh sách, GET `{id}`, POST tạo (Propose hoặc Approve), POST `{id}/approve`, `{id}/reject`.
Mã lỗi 3001–3010 (`UsageErrorPublish*`); `3010` là mức / khoanh vùng / danh sách không hợp lệ.

Lưu ý: migration `Add_PublishRequest` thêm cột vào `baoquan.ArchiveDossier` và `Topic`; áp sau các migration bảo quản đã có, chưa áp KHO_DB.

## Nhật ký truy cập

Bảng `sudung.AccessLog` ghi **mỗi lần mở tệp lưu trữ**, tách khỏi `AuditLog` (nhật ký thao tác sửa dữ liệu). Không xoá mềm,
không có API sửa / xoá: nhật ký chỉ đọc.

| Cột | Ghi gì |
|---|---|
| `UserId`, `UserName` | Người mở; `UserName` chụp **họ tên** lúc ghi (không có thì tên đăng nhập), để tài khoản đổi tên / bị xoá vẫn đọc được |
| `Action` | `AccessLogConst.ACTION_*`: 1 xem văn bản nội bộ, 2 xem gói AIP, 3 độc giả xem văn bản công bố, 4 độc giả đọc theo phiếu |
| `DossierId`, `DocumentId`, `FileCode`, `DocId` | Chụp mã lúc ghi: hồ sơ thêm phụ tố về sau thì dòng cũ vẫn giữ đúng mã đã mở |
| `IpAddress` | `IRequestContext.IpAddress` (xem [03-applications.md](03-applications.md)), tối đa 45 ký tự cho IPv6 |
| `CreatedDate` | Giờ Việt Nam như mọi bảng kho; có index cùng `UserId`, `DossierId` |

`IAccessLogService.Add(action, dossierId, documentId?)` tự tra mã + tên rồi **tự `SaveChanges`**, vì chỗ gọi là hàm chỉ đọc.
Gọi **sau** khi đã kiểm quyền / kiểm thấy văn bản và **trước** khi trả URL tạm, để lần bị chặn không thành dòng nhật ký.

| Chỗ gọi | Hành động |
|---|---|
| `ArchiveDossierService.FindDocumentFileUrl` (mở PDF ở tab Tài liệu) | 1 |
| `ArchiveEditService.FindDocumentForEdit` (màn sửa đặc tả hiện PDF ngay khi mở, nạp lại sau lưu / khôi phục cũng tính) | 1 |
| `ArchiveDossierService.FindAipUrl` | 2 |
| `ArchiveSearchService.FindPublicReadingCopy` (bản đọc cho độc giả, xem mục Tra cứu bên dưới) | 3 |
| `UsageCopyService.OpenReadingCopy` (bản đọc theo phiếu, xem [14-module-ban-cap.md](14-module-ban-cap.md)) | 4 |

## API `api/v1/usage/access-log`

Cả ba cùng quyền `Function.SuDung.AccessLog.View` (seed cho Viên chức lưu trữ, Lãnh đạo lưu trữ; Admin đủ).

| Endpoint | Việc |
|---|---|
| `GET paging` | Lọc `fromDate` / `toDate` (trọn ngày), `userId`, `action`, `fileCode` (**chứa** chuỗi); mới nhất trước; `docIdSuffix` = phần mã văn bản sau mã hồ sơ (".1") |
| `GET users` | Người đã có dòng nhật ký, cho ô lọc người: còn tài khoản thì họ tên hiện tại, không còn thì tên chụp ở lần ghi mới nhất |
| `GET export` | Cùng bộ lọc, trả thẳng tệp Excel `NhatKyTruyCap_<từ>_<đến>.xlsx` qua `IExcelExternal.CreateTable` |

| Mã | Khi nào |
|---|---|
| 3061 | `fromDate` sau `toDate` |
| 3062 | Bộ lọc ra quá `EXPORT_MAX_ROWS` (100.000) dòng khi xuất; đo trên LocalDB 100.000 dòng xuất mất khoảng 3 giây, tệp 2,5 MB |

Lưu ý: lỗi của `export` trả HTTP 200 kèm JSON thay cho tệp (như mọi API kho), FE phải đọc `Content-Type` trước khi lưu tệp.

## Tra cứu cho độc giả (`ArchiveSearchService`, KHO-KT-C)


`ArchiveSearchService` (`Module/Usage`): độc giả tìm hồ sơ đã công bố, xem mục lục, mức toàn văn thì đọc bản đọc (NĐ 113 Đ19, TT05 Đ37).
Chỉ đọc: không `SaveChanges` nào ngoài dòng nhật ký truy cập. Mức công bố và khoanh vùng ở các mục trên.

### Hồ sơ độc giả thấy được

Một chỗ lọc chung `FindPublicDossierQuery`, mọi API đều đi qua nó:

- `Status` Đang lưu, `PublishLevel ≥ 2`;
- khoanh vùng khớp **cả hai trục**: cột null (cả hai) hoặc bằng đúng giá trị của độc giả.

`FindCurrentReaderScope()` trả đối tượng độc giả. Hàm lấy từ đăng ký Đã duyệt gắn với tài khoản đang tra cứu
([12-module-doc-gia.md](12-module-doc-gia.md)). Người không có đăng ký (viên chức, tài khoản cấp tay) coi là Trong nước + Bên ngoài. Lập phiếu yêu cầu dùng cùng bộ lọc qua `FindVisibleDossierIds` ([13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md)). Chuyên đề lọc tương tự: `IsPublic` và hai khoanh vùng của `Topic`.

Lưu ý: hồ sơ ẩn, khác trạng thái hoặc khác khoanh vùng trả `3041` **như không tồn tại**, kể cả khi gõ thẳng id; không có mã lỗi riêng
"không đủ quyền" để độc giả không dò được hồ sơ nào đang có.

### Tìm (`SearchDossiers`)

| Lọc | Cách khớp |
|---|---|
| `keyword` | Cắt khoảng trắng, tối đa 200 ký tự. Chứa trong `FileCode`, `Title` hoặc `ShortValue` của trường `subject` của văn bản |
| `fondsId`, `kind` | Bằng đúng (`ArchiveConst.KIND_*`: 1 Hồ sơ, 2 Gói tài liệu) |
| `fromYear`, `toYear` | Giao nhau với khoảng `StartDate`–`EndDate` (thiếu một đầu thì lấy đầu kia); hồ sơ không có ngày nào bị loại khi có lọc năm |
| `topicId` | Hồ sơ của chuyên đề, chuyên đề phải công khai và khớp khoanh vùng, không thì rỗng |

Sắp theo mã. Cỡ trang ≤ 0 hoặc > 100 bị đưa về 100 (`PAGE_SIZE_MAX`) vì API mở cho độc giả, không cho lấy cả danh sách một lượt.

Bẫy: trong LINQ đừng viết `subQuery == null || subQuery.Contains(...)` với `subQuery` là `IQueryable` có thể null, EF không dịch được
ra SQL (lỗi lúc chạy, build vẫn qua). Lọc có điều kiện thì nối `Where` trong `if`. Tương tự, `let` một `IQueryable` rồi `Min / Max / Count`
trong projection cũng lỗi; `FindPublicTopics` gom số liệu bằng `group by` riêng rồi ghép trong bộ nhớ.

### Thông tin, mục lục, chuyên đề

- `FindPublicDossier`: mã, tiêu đề, phông, thời gian, loại, số văn bản, số trang, ngôn ngữ, từ khoá, chế độ sử dụng (tên tra từ bảng mã),
  mức công bố. **Không** có người nạp, lần nộp, cơ quan nộp, cảnh báo, AIP, lịch sử sửa, PREMIS, trạng thái, nhóm.
- `FindPublicDocuments`: số thứ tự, số / ký hiệu, ngày, trích yếu, số trang (đọc `ArchiveDocumentData` theo mã trường). Mức 2 vẫn xem được.
- `FindPublicTopics`: số hồ sơ và khoảng năm chỉ tính hồ sơ độc giả thấy được. `FindPublicFonds`: phông có hồ sơ thấy được, cho ô lọc
  (độc giả không có quyền danh mục phông).

### Bản đọc (`FindPublicReadingCopy`)

1. Văn bản phải thuộc hồ sơ thấy được, không thì `3043`; hồ sơ mức 2 thì `3042`.
2. `Archive:Name` trống thì `3044`: bản đọc thiếu tên cơ quan lưu trữ là trái TT05 Đ37.3, nên chặn thay vì đóng chữ rỗng.
3. Tải PDF gốc từ MinIO, `IReadingCopyPdfExternal.AddArchiveName` (PDFsharp, trong `PdfSharpSetup.Lock`) đóng tên ở lề dưới, chính giữa
   **mọi** trang, cỡ 9, chữ xám, Times New Roman. Tải lỗi, PDF hỏng / có mật khẩu đều `3044`, chi tiết ghi log.
4. Ghi `AccessLog` hành động 3 rồi trả luồng PDF inline.

Lưu ý: không trả URL tạm MinIO (URL tạm tải được bản gốc) và không lưu bản đọc. Chữ ký số của bản gốc mất ở bản đọc, đúng luật vì bản đọc
không phải bản sao có giá trị pháp lý. Lần bị chặn không thành dòng nhật ký.

### Quyền, route, mã lỗi

`Menu.SuDung.Search` / `Function.SuDung.Search`, seed cho Độc giả (chỉ quyền này) và Viên chức phục vụ độc giả; Admin đủ.

| Route `api/v1/usage/search` | Việc |
|---|---|
| `GET` | Tìm, phân trang |
| `GET {id}`, `GET {id}/documents` | Thông tin hồ sơ, mục lục |
| `GET document/{documentId}/reading-copy` | Luồng PDF; lỗi trả HTTP 200 kèm JSON, FE đọc `Content-Type` |
| `GET full-text` | Tìm trong nội dung văn bản, xem [19](19-tim-toan-van.md) |
| `GET topics`, `GET fonds`, `GET document-types` | Chuyên đề công khai, phông và loại văn bản cho ô lọc |

| Mã | Khi nào |
|---|---|
| 3041 | Hồ sơ không thấy được |
| 3042 | Hồ sơ chỉ công bố mục lục |
| 3043 | Văn bản không thấy được |
| 3044 | Không tạo được bản đọc (thiếu `Archive:Name`, tải tệp lỗi, PDF không mở được) |

Lưu ý: chưa kiểm trên PDF thật có trang xoay (`/Rotate`) hoặc `CropBox` lệch gốc; dòng tên có thể lệch vị trí ở các trang đó.

Lưu ý: phần hệ thống tự trích xuất / tổng hợp thông tin (TT05 Đ44.2, 44.3a) làm ở giai đoạn tra cứu + RAG, nối vào bước tải kết quả của
phiếu cung cấp thông tin ([15-module-cung-cap-thong-tin.md](15-module-cung-cap-thong-tin.md)).

> **Tiếp:** [10-module-thu-nop.md](10-module-thu-nop.md) — module Thu nộp: đăng ký nộp, mục lục, cấp mã, xét của kho.
