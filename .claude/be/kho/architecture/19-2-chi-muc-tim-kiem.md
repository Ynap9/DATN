# Quản lý chỉ mục tìm kiếm

> Giữ chỉ mục OpenSearch khớp với DB: hàng đợi, đối soát, dựng lại, thử lại hồ sơ lỗi. Cấu trúc chỉ mục ở [05-ha-tang.md](05-ha-tang.md), phần tìm ở
> [19-tim-toan-van.md](19-tim-toan-van.md), màn ở [fe 03](../../../fe/kho/architecture/03-man-va-ban-chep.md). Vận hành máy chủ ở [19-3](19-3-van-hanh-tim-kiem.md). Cập nhật 2026-12-28.

Mọi việc nằm ở `SearchIndexService`. Chỉ hồ sơ Đang lưu, không Mật mới có trong chỉ mục.

| Việc | Khi nào | Hàm |
|---|---|---|
| Cập nhật hồ sơ vừa đổi | Mỗi phút, `SearchIndexJob` | `IndexQueuedDossiers` |
| Đối soát với DB | 4 giờ sáng, `SearchReconcileJob` (`BackgroundJob:Jobs:SearchReconcile`) | `Reconcile` |
| Dựng lại toàn bộ | Người quản trị bấm, tác vụ nền `SEARCH_REBUILD` | `StartRebuild`, `RebuildFromJob` |

## Hàng đợi

Service nào đổi trạng thái, đặc tả, nhóm hoặc mức công bố của hồ sơ thì gọi `ISearchIndexService.Enqueue(dossierId)` **trước** `SaveChanges`, để hai
việc cùng lưu. Quên gọi thì kết quả tìm bị cũ tới lượt đối soát.

- Đang sao lưu hoặc lượt trước chưa xong thì bỏ qua. Hồ sơ lỗi thì chờ gấp đôi lần trước, tối đa 1 giờ.
- Hàng đợi kẹt: hồ sơ chờ quá 10 phút (`BLOCKED_MINUTES`) mà khoá vẫn bị giữ, không có chữ mới đọc, không phải đang dựng lại thì ghi log, báo
  chuông quản trị (`SEARCH_QUEUE_BLOCKED`, tối đa một tin mỗi giờ) và hiện cảnh báo ở màn quản lý. Thường do đứt VPN: phiên SQL chết còn giữ khoá.
- Chữ PDF tách một lần bằng PdfPig (`PdfTextExternal`), lưu ở `DocumentPageText`. Trang chữ hỏng (`VietnameseTextUtils.IsBroken`) chỉ tìm được theo đặc tả.
- Một tệp PDF không đọc được thì các văn bản còn lại của hồ sơ vẫn lên chỉ mục, hồ sơ nằm lại hàng đợi kèm mã văn bản hỏng.
- Xoá chỉ mục trên máy chủ thì lượt sau tự tạo và nạp lại. Máy chủ tắt thì hàng đợi nằm chờ, không tính là lần lỗi.

## Đối soát

So từng văn bản: nhóm, loại, trạng thái, chế độ sử dụng, mức công bố, hai khoanh vùng, ngày sửa hồ sơ, số trang. Hồ sơ thiếu, thừa hoặc lệch thì đưa vào
hàng đợi, không ghi thẳng lên chỉ mục. Đang sao lưu thì bỏ qua đêm đó.

Lưu ý: đặc tả đổi mà ngày sửa hồ sơ (`ModifiedDate`) không đổi thì đối soát không thấy; dùng dựng lại.

## Dựng lại

1. Lấy khoá hàng đợi (`QUEUE_LOCK_NAME`), giữ suốt lượt. Hồ sơ đổi trong lúc này nằm chờ, chuyển xong mới cập nhật nên không sót.
2. Tạo chỉ mục mới, nạp mọi hồ sơ Đang lưu từ `DocumentPageText`; chỉ đọc PDF khi chưa có chữ.
3. Chuyển tên thay thế trong một lệnh rồi xoá bản cũ. Người dùng tìm trên bản cũ tới lúc chuyển.

- Hồ sơ hỏng tệp thì ghi vào hàng đợi rồi làm tiếp. Lỗi khác (máy chủ tìm kiếm, DB) thì dừng, xoá bản mới, giữ bản cũ.
- Mỗi lúc một lượt (khoá độc quyền `SEARCH_REBUILD`). Ghi Nhật ký hệ thống.

Bẫy: `DeleteUnusedPageIndexes` xoá mọi chỉ mục `<tiền tố>-pages-*` không có tên thay thế trỏ tới; đừng để chỉ mục riêng theo mẫu tên đó.
Lưu ý: lượt sao lưu chờ tác vụ nền xong, tối đa 30 phút. Kho lớn thì đừng bấm dựng lại sát 1 giờ sáng.

## API

`api/v1/core/search-index`, quyền `Function.Core.SearchIndex.Manage` (mặc định chỉ SuperAdmin và Quản trị kho).

| API | Nội dung |
|---|---|
| `GET status` | Trạng thái máy chủ, số hồ sơ / trang đã lập chỉ mục, hồ sơ chờ, `blockedSince` (kẹt từ lúc nào), trang chờ OCR (không có chữ hoặc chữ hỏng), lượt dựng lại gần nhất |
| `GET error/paging` | Mỗi hồ sơ lỗi một dòng. `lastAttemptDate` trống là đã tới lượt thử lại |
| `GET page/paging` | Chữ từng trang trong `DocumentPageText`, lọc `keyword` (mã hồ sơ, mã văn bản), `source`; bỏ hồ sơ và văn bản Mật |
| `POST error/{dossierId}/retry` | Dời giờ thử về hiện tại, tác vụ mỗi phút sẽ chạy |
| `POST rebuild` | `requestId`; trả id tác vụ nền. Mã `212` khi đang có lượt chạy, `2501` khi không kết nối được máy chủ tìm kiếm |
