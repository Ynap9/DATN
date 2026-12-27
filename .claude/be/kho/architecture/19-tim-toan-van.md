# Tìm trong nội dung văn bản

> Tìm theo chữ của tài liệu và đặc tả bằng OpenSearch. Máy chủ, chỉ mục ở [05-ha-tang.md](05-ha-tang.md), hàng đợi và dựng lại ở [19-2](19-2-chi-muc-tim-kiem.md); màn hình ở
> [fe 06](../../../fe/kho/architecture/06-khai-thac.md) (độc giả), [fe 04](../../../fe/kho/architecture/04-tai-lieu-luu-tru.md) (cán bộ). Cập nhật 2026-12-28.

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

Quyền được kiểm hai lần vì chỉ mục chậm hơn DB tới một phút: lần đầu trong câu tìm, lần sau bằng DB.
Lần sau xét cả chế độ Mật của từng văn bản, vì hồ sơ không Mật vẫn có thể chứa văn bản Mật. Hồ sơ vừa hạ xuống mục lục thì bỏ đoạn
trích; văn bản chỉ khớp ở nội dung thì bỏ hẳn, vì chỉ riêng việc nó có trong kết quả đã lộ là tài liệu chứa từ đó.

Lưu ý: văn bản bị bỏ ở lần kiểm sau vẫn nằm trong tổng số, nên trong khoảng một phút đó tổng có thể lớn hơn số dòng hiện ra.

## Thứ hạng

- Mã, số, ký hiệu khớp cả chuỗi đứng đầu; `15/PA-STC` được tách thành số 15 và ký hiệu PA-STC,
  kể cả khi nằm trong câu ("quyết định số 15/PA-STC"). Khoảng trắng trong ký hiệu không tính (`KH - UBND` là `KH-UBND`). Sau đó là trích yếu, đặc tả khác, chữ tài liệu.
- Khớp đúng dấu được điểm gấp đôi khớp bỏ dấu; các từ đứng gần nhau đúng thứ tự được cộng điểm.
- Từ khoá tới 2 từ phải khớp hết, dài hơn thì khớp từ 75%. Hệ số ở `OpenSearchConst`.
- Mỗi từ khoá tìm hai lượt: có đổi viết tắt và không đổi, lấy điểm cao hơn. Chỉ có lượt đổi thì cụm như "thủ tục hành chính" phải khớp nguyên
  cụm, nhận dạng sai một chữ là mất văn bản.
- Đã đo trên 1.000 văn bản, 91 câu tìm (39 câu chỉ dùng để kiểm): văn bản đúng đứng đầu ở 95% câu kiểm, trước khi chỉnh là 79%. Đáp án do bên
  phát triển soạn, chưa được người dùng xác nhận; dữ liệu mẫu không có tiêu đề hồ sơ, tên loại, từ khoá nên chưa đo được hệ số các trường đó.
- Lật tối đa 10.000 kết quả; tổng số lớn hơn thì ghi 10.000.

Đoạn trích và trích yếu tô đậm đã mã hoá HTML, chỉ có thẻ `mark` là thẻ thật, nên giao diện hiện bằng `innerHTML` được.

## Lưu từ khoá

`SearchKeywordService.Add` ghi `SearchKeywordLog` sau khi có kết quả, ở ba chỗ: tìm hồ sơ và tìm nội dung của độc giả, tìm nội dung của cán bộ.
Màn tìm văn bản theo trường không ghi vì tự tìm khi đang gõ, sẽ lưu cả từ gõ dở.

- Không ghi khi: từ khoá trống, từ trang 2, hoặc cùng người tìm lại cùng từ ở cùng thẻ trong 5 phút (không phân biệt dấu, hoa thường).
- Nhóm xét theo quyền `FUNCTION_ARCHIVE_VIEW` của người tìm, không theo API: cán bộ dùng màn tra cứu của độc giả vẫn là cán bộ.
- Ghi lỗi thì vẫn trả kết quả tìm. `SearchKeywordPurgeJob` (45 1 * * *) xoá cứng từ quá 12 tháng.

Đối soát: `GET api/v1/usage/search-keyword/paging`, `/users`, `/export`, cùng quyền `FUNCTION_ACCESS_LOG_VIEW` với nhật ký truy cập.

## Gợi ý khi gõ

`GET usage/search/suggest` (độc giả), `GET archive/document/suggest` (cán bộ), tham số `keyword` từ 2 tới 200 ký tự, trả tối đa 8 dòng chữ:

1. Tối đa 3 từ hay tìm bắt đầu bằng chữ đang gõ, chỉ của nhóm người đang gõ, phải có kết quả và từ 3 người khác nhau tìm. Ít người tìm thì có thể là tên
   riêng của một vụ việc, gợi ý cho người khác là lộ việc người trước đang tìm.
2. Tiêu đề hồ sơ (2 dòng, nhiều hơn nếu thiếu trích yếu) rồi trích yếu văn bản. Chỉ mục chỉ trả mã, chữ hiện ra lấy từ DB sau khi kiểm lại quyền.

Máy chủ tìm kiếm hỏng hoặc quá 1 giây thì chỉ còn từ hay tìm.

Lưu ý: quy tắc i / y làm chữ gõ dở "quy" chỉ khớp quy, quỹ, quý; gõ thêm một chữ (quyế, quye) mới ra "quyết định".

## Từ khoá không vào log ứng dụng

- Service chỉ ghi điều kiện lọc; `BaseController.OkException` bỏ tham số `keyword` trước khi ghi.
- `nlog.config` tắt dòng log request mức Info của ASP.NET (`Hosting.Diagnostics`) vì dòng này ghi cả query string.

Bẫy: cấu hình `Logging:LogLevel` trong appsettings không chặn được dòng này, chỉ `nlog.config` có tác dụng.

## Lỗi và giới hạn

| Mã | Khi nào |
|---|---|
| `3045` | Máy chủ tìm kiếm hỏng hoặc chưa cấu hình. Tìm theo hồ sơ vẫn chạy |
| `3046` | Quá 60 lượt tìm / phút mỗi tài khoản, tính chung hai API; gợi ý đếm riêng, 120 lượt / phút |
| `3047`, `3048` | Đối soát từ khoá: khoảng ngày ngược; xuất quá 100.000 dòng |

`UseRateLimiter` đặt sau `UseAuthorization`: scheme mặc định là Cookie nên trước đó chưa có người dùng của JWT, mọi tài khoản sẽ dùng chung một hạn mức.
