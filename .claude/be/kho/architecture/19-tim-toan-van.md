# Tìm trong nội dung văn bản

> Tìm theo chữ của tài liệu và đặc tả bằng OpenSearch. Máy chủ, chỉ mục, hàng đợi ở [05-ha-tang.md](05-ha-tang.md); màn hình ở
> [fe 06](../../../fe/kho/architecture/06-khai-thac.md) (độc giả), [fe 04](../../../fe/kho/architecture/04-tai-lieu-luu-tru.md) (cán bộ). Cập nhật 2026-12-27.

| API | Quyền | Phạm vi |
|---|---|---|
| `GET api/v1/usage/search/full-text` | `FUNCTION_SEARCH` | Độc giả: hồ sơ công bố, đúng khoanh vùng |
| `GET api/v1/archive/document/full-text` | `FUNCTION_ARCHIVE_VIEW` | Cán bộ: mọi hồ sơ Đang lưu trừ Mật, không xét công bố; thêm lọc `groupId` (tính cả nhóm con) |

Tham số chung: `keyword`, `fondsId`, `documentTypeId`, `fromYear`, `toYear` (năm ban hành), `pageNumber`, `pageSize` (tối đa 100).
Từ khoá trống thì trả rỗng, dài hơn 200 ký tự thì cắt.

## Luồng

1. `ArchiveSearchService` / `ArchiveDocumentService` quyết định hồ sơ nào được thấy, rồi gọi `FullTextSearchService.SearchDocuments`.
2. `OpenSearchExternal.SearchPages` tìm theo trang, gộp theo văn bản, mỗi văn bản tối đa 3 trang có đoạn trích.
3. `SearchDocuments` kiểm lại từng văn bản bằng DB và lấy giá trị hiển thị từ DB.

## Quyền xem

| Mức công bố | Độc giả tìm được theo | Đoạn trích |
|---|---|---|
| Toàn văn | Đặc tả và chữ của tài liệu | Có |
| Mục lục | Chỉ đặc tả | Không |
| Chưa công bố | Không thấy | Không |

Quyền được kiểm hai lần vì chỉ mục chậm hơn DB tới một phút: lần đầu trong câu tìm, lần sau bằng DB. Hồ sơ vừa hạ xuống mục lục thì bỏ đoạn
trích; văn bản chỉ khớp ở nội dung thì bỏ hẳn, vì chỉ riêng việc nó có trong kết quả đã lộ là tài liệu chứa từ đó.

Lưu ý: văn bản bị bỏ ở lần kiểm sau vẫn nằm trong tổng số, nên trong khoảng một phút đó tổng có thể lớn hơn số dòng hiện ra.

## Thứ hạng

- Mã, số, ký hiệu khớp cả chuỗi đứng đầu; `15/PA-STC` được tách thành số 15 và ký hiệu PA-STC. Sau đó là trích yếu, đặc tả khác, chữ tài liệu.
- Khớp đúng dấu được điểm gấp đôi khớp bỏ dấu; các từ đứng gần nhau đúng thứ tự được cộng điểm.
- Từ khoá tới 2 từ phải khớp hết, dài hơn thì khớp từ 75%. Hệ số ở `OpenSearchConst`, chưa đo trên bộ câu hỏi mẫu.
- Lật tối đa 10.000 kết quả; tổng số lớn hơn thì ghi 10.000.

Đoạn trích và trích yếu tô đậm đã mã hoá HTML, chỉ có thẻ `mark` là thẻ thật, nên giao diện hiện bằng `innerHTML` được.

## Từ khoá không vào log ứng dụng

- Service chỉ ghi điều kiện lọc; `BaseController.OkException` bỏ tham số `keyword` trước khi ghi.
- `nlog.config` tắt dòng log request mức Info của ASP.NET (`Hosting.Diagnostics`) vì dòng này ghi cả query string.

Bẫy: cấu hình `Logging:LogLevel` trong appsettings không chặn được dòng này, chỉ `nlog.config` có tác dụng.

## Lỗi và giới hạn

| Mã | Khi nào |
|---|---|
| `3045` | Máy chủ tìm kiếm hỏng hoặc chưa cấu hình. Tìm theo hồ sơ vẫn chạy |
| `3046` | Quá 60 lượt / phút mỗi tài khoản, tính chung hai API |

`UseRateLimiter` đặt sau `UseAuthorization`: scheme mặc định là Cookie nên trước đó chưa có người dùng của JWT, mọi tài khoản sẽ dùng chung một hạn mức.
