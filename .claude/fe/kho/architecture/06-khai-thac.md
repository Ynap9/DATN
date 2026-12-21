# Khai thác: công bố, tra cứu

> **Phần 6/7** · trước: [05-kiem-tra-tai-lieu.md](05-kiem-tra-tai-lieu.md) · mục lục: [README.md](README.md) · tiếp: [07-so-phuong-tien.md](07-so-phuong-tien.md). Đối chiếu code 2026-12-19 (KHO-KT-B, KHO-KT-C).

Nhóm menu "Khai thác" (`features/usage`), BE ở [../../../be/kho/architecture/09-module-su-dung.md](../../../be/kho/architecture/09-module-su-dung.md).

## Thành phần

| Chỗ | Việc |
|---|---|
| `usage/publish/publish-page` | Route `/kho/usage/publish`, cần `Menu.SuDung.Publish` + `Publish.View`. Lọc trạng thái (mặc định Chờ duyệt), `?id=` mở thẳng hộp chi tiết (link từ thông báo) |
| `publish-request-dialog` | Chi tiết đề xuất: mức cũ → mới từng hồ sơ, khoanh vùng, cột kết quả khi đã duyệt. Duyệt khoá khi là đề xuất của mình; Từ chối bắt buộc ghi chú |
| `publish-propose-dialog` | Chọn mức (thẻ bấm), hai khoanh vùng, lý do. Dùng chung cho "Đề xuất công bố" và "Hạ mức" (`lower: true`) |
| `archive/dossier/dossier-list` | Cột Công bố, lọc mức, ô chọn khi có quyền công bố; nút Hạ mức (`Approve`), Đề xuất công bố (`Propose`) |
| `archive/topic/topic-public-dialog` | Trưng bày chuyên đề: công tắc công khai + khoanh vùng, nút chỉ hiện với `Publish.Approve` |
| `usage/search/search-page` | Route `/kho/usage/search` (`Menu.SuDung.Search` + `Function.SuDung.Search`). Chưa có bộ lọc thì hiện thẻ chuyên đề công khai, có thì hiện bảng; dải chip chủ đề luôn ở trên |
| `usage/search/search-detail` | Route `/kho/usage/search/:dossierId`: thông tin hồ sơ, mục lục bên trái; mức toàn văn thì bản đọc ở `app-pdf-viewer`, mức mục lục thì chỉ hiện câu báo |

Hằng số ở `shared/constants/usage.constants.ts` (khớp `PublishConst`, `ReaderConst` của BE).

## Quy ước

- Khoanh vùng "Cả hai" ở ô chọn là `SCOPE_ALL = 0` vì `app-select` coi null là chưa chọn; gửi API đổi về null bằng `scopeToApi`, nạp
  về ô bằng `scopeToControl`.
- Hộp đề xuất khoá thẻ mức theo hồ sơ đã chọn: có hồ sơ Có điều kiện thì khoá Toàn văn; chế độ hạ mức thì khoá mức cao hơn mức thấp nhất
  đang có. Hồ sơ Mật chỉ cảnh báo, BE chặn (`3009`).
- Ô chọn hồ sơ giữ qua trang và qua nút cây khi có quyền công bố (đề xuất nhiều phông). Chuyển nhóm chỉ hiện khi mọi hồ sơ chọn thuộc
  phông đang đứng.

Bẫy: `app-select` không có input `disabled`; khoá ô bằng `FormControl.disable()` và gửi bằng `getRawValue()` nếu cần giá trị ô bị khoá.

## Tra cứu cho độc giả

- Bộ lọc nằm trên query string (`keyword`, `fondsId`, `fromYear`, `toYear`, `kind`, `topicId`, `page`, `size`) nên nút Quay lại ở trang
  hồ sơ lùi lịch sử là về đúng kết quả. Mở hồ sơ từ bảng gắn cờ `SEARCH_BACK_STATE` vào `history.state`; mở thẳng link thì Quay lại về
  `/kho/usage/search`. Gõ ngược khoảng năm thì đảo lại trước khi gửi.
- Bản đọc tải bằng `DownloadService.get` (blob), `Content-Type` không phải PDF thì đọc JSON lỗi và hiện câu báo trong khung xem. Không
  dùng URL tạm, không có nút tải / in (`pdf-viewer` vốn không có).
- Độc giả có `Function.SuDung.Search` và `Request.Create` nên menu còn Tra cứu và Phiếu của tôi; trang chủ `/kho` không gọi API nên không
  báo lỗi quyền. Nút Thêm vào phiếu / Phiếu đang lập chỉ hiện khi có `Request.Create`, xem [09-doc-gia-va-phieu.md](09-doc-gia-va-phieu.md).

Lưu ý: `history.state` đọc lúc bấm nút, không đọc ở hàm dựng component, vì lúc component tạo ra router có thể chưa ghi URL mới vào lịch sử.

`npm run build:kho` sạch. Chưa kiểm: giao diện trên trình duyệt (phiên không có công cụ trình duyệt).

> **Tiếp:** [07-so-phuong-tien.md](07-so-phuong-tien.md) — sổ phương tiện lưu trữ: bảng, cờ hạn chuyển đổi, đổi trạng thái.
