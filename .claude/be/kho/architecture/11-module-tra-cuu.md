# Tra cứu cho độc giả

> **Phần 11/12** · trước: [10-module-thu-nop.md](10-module-thu-nop.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-KT-C).

`ArchiveSearchService` (`Module/Usage`): độc giả tìm hồ sơ đã công bố, xem mục lục, mức toàn văn thì đọc bản đọc (NĐ 113 Đ19, TT05 Đ37).
Chỉ đọc: không `SaveChanges` nào ngoài dòng nhật ký truy cập. Mức công bố và khoanh vùng ở [09-module-su-dung.md](09-module-su-dung.md).

## Hồ sơ độc giả thấy được

Một chỗ lọc chung `FindPublicDossierQuery`, mọi API đều đi qua nó:

- `Status` Đang lưu, `PublishLevel ≥ 2`;
- khoanh vùng khớp **cả hai trục**: cột null (cả hai) hoặc bằng đúng giá trị của độc giả.

`FindCurrentReaderScope()` trả đối tượng độc giả. Lô 1 chưa có đăng ký độc giả nên mọi người coi là Trong nước + Bên ngoài; đổi
cách xác định độc giả thì chỉ sửa hàm này. Chuyên đề lọc tương tự: `IsPublic` và hai khoanh vùng của `Topic`.

Lưu ý: hồ sơ ẩn, khác trạng thái hoặc khác khoanh vùng trả `3041` **như không tồn tại**, kể cả khi gõ thẳng id; không có mã lỗi riêng
"không đủ quyền" để độc giả không dò được hồ sơ nào đang có.

## Tìm (`SearchDossiers`)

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

## Thông tin, mục lục, chuyên đề

- `FindPublicDossier`: mã, tiêu đề, phông, thời gian, loại, số văn bản, số trang, ngôn ngữ, từ khoá, chế độ sử dụng (tên tra từ bảng mã),
  mức công bố. **Không** có người nạp, lần nộp, cơ quan nộp, cảnh báo, AIP, lịch sử sửa, PREMIS, trạng thái, nhóm.
- `FindPublicDocuments`: số thứ tự, số / ký hiệu, ngày, trích yếu, số trang (đọc `ArchiveDocumentData` theo mã trường). Mức 2 vẫn xem được.
- `FindPublicTopics`: số hồ sơ và khoảng năm chỉ tính hồ sơ độc giả thấy được. `FindPublicFonds`: phông có hồ sơ thấy được, cho ô lọc
  (độc giả không có quyền danh mục phông).

## Bản đọc (`FindPublicReadingCopy`)

1. Văn bản phải thuộc hồ sơ thấy được, không thì `3043`; hồ sơ mức 2 thì `3042`.
2. `Archive:Name` trống thì `3044`: bản đọc thiếu tên cơ quan lưu trữ là trái TT05 Đ37.3, nên chặn thay vì đóng chữ rỗng.
3. Tải PDF gốc từ MinIO, `IReadingCopyPdfExternal.AddArchiveName` (PDFsharp, trong `PdfSharpSetup.Lock`) đóng tên ở lề dưới, chính giữa
   **mọi** trang, cỡ 9, chữ xám, Times New Roman. Tải lỗi, PDF hỏng / có mật khẩu đều `3044`, chi tiết ghi log.
4. Ghi `AccessLog` hành động 3 rồi trả luồng PDF inline.

Lưu ý: không trả URL tạm MinIO (URL tạm tải được bản gốc) và không lưu bản đọc. Chữ ký số của bản gốc mất ở bản đọc, đúng luật vì bản đọc
không phải bản sao có giá trị pháp lý. Lần bị chặn không thành dòng nhật ký.

## Quyền, route, mã lỗi

`Menu.SuDung.Search` / `Function.SuDung.Search`, seed cho Độc giả (chỉ quyền này) và Viên chức phục vụ độc giả; Admin đủ.

| Route `api/v1/usage/search` | Việc |
|---|---|
| `GET` | Tìm, phân trang |
| `GET {id}`, `GET {id}/documents` | Thông tin hồ sơ, mục lục |
| `GET document/{documentId}/reading-copy` | Luồng PDF; lỗi trả HTTP 200 kèm JSON, FE đọc `Content-Type` |
| `GET topics`, `GET fonds` | Chuyên đề công khai, phông cho ô lọc |

| Mã | Khi nào |
|---|---|
| 3041 | Hồ sơ không thấy được |
| 3042 | Hồ sơ chỉ công bố mục lục |
| 3043 | Văn bản không thấy được |
| 3044 | Không tạo được bản đọc (thiếu `Archive:Name`, tải tệp lỗi, PDF không mở được) |

Lưu ý: chưa kiểm trên PDF thật có trang xoay (`/Rotate`) hoặc `CropBox` lệch gốc; dòng tên có thể lệch vị trí ở các trang đó.

> **Tiếp:** [12-module-so-phuong-tien.md](12-module-so-phuong-tien.md) — sổ phương tiện lưu trữ: hạn chuyển đổi, đổi trạng thái, chặn xoá.
