# Khai thác: công bố

> **Phần 6/6** · trước: [05-kiem-tra-tai-lieu.md](05-kiem-tra-tai-lieu.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-KT-B).

Nhóm menu "Khai thác" (`features/usage`), BE ở [../../../be/kho/architecture/09-module-su-dung.md](../../../be/kho/architecture/09-module-su-dung.md).

## Thành phần

| Chỗ | Việc |
|---|---|
| `usage/publish/publish-page` | Route `/kho/usage/publish`, cần `Menu.SuDung.Publish` + `Publish.View`. Lọc trạng thái (mặc định Chờ duyệt), `?id=` mở thẳng hộp chi tiết (link từ thông báo) |
| `publish-request-dialog` | Chi tiết đề xuất: mức cũ → mới từng hồ sơ, khoanh vùng, cột kết quả khi đã duyệt. Duyệt khoá khi là đề xuất của mình; Từ chối bắt buộc ghi chú |
| `publish-propose-dialog` | Chọn mức (thẻ bấm), hai khoanh vùng, lý do. Dùng chung cho "Đề xuất công bố" và "Hạ mức" (`lower: true`) |
| `archive/dossier/dossier-list` | Cột Công bố, lọc mức, ô chọn khi có quyền công bố; nút Hạ mức (`Approve`), Đề xuất công bố (`Propose`) |
| `archive/topic/topic-public-dialog` | Trưng bày chuyên đề: công tắc công khai + khoanh vùng, nút chỉ hiện với `Publish.Approve` |

Hằng số ở `shared/constants/usage.constants.ts` (khớp `PublishConst`, `ReaderConst` của BE).

## Quy ước

- Khoanh vùng "Cả hai" ở ô chọn là `SCOPE_ALL = 0` vì `app-select` coi null là chưa chọn; gửi API đổi về null bằng `scopeToApi`, nạp
  về ô bằng `scopeToControl`.
- Hộp đề xuất khoá thẻ mức theo hồ sơ đã chọn: có hồ sơ Có điều kiện thì khoá Toàn văn; chế độ hạ mức thì khoá mức cao hơn mức thấp nhất
  đang có. Hồ sơ Mật chỉ cảnh báo, BE chặn (`3009`).
- Ô chọn hồ sơ giữ qua trang và qua nút cây khi có quyền công bố (đề xuất nhiều phông). Chuyển nhóm chỉ hiện khi mọi hồ sơ chọn thuộc
  phông đang đứng.

Bẫy: `app-select` không có input `disabled`; khoá ô bằng `FormControl.disable()` và gửi bằng `getRawValue()` nếu cần giá trị ô bị khoá.

`npm run build:kho` sạch. Chưa kiểm: giao diện trên trình duyệt (phiên không có công cụ trình duyệt).
