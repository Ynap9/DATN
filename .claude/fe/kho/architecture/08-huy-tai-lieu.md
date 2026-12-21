# Màn Danh mục tài liệu hết giá trị (TT05 Đ48)

> **Phần 8/10** · trước: [07-so-phuong-tien.md](07-so-phuong-tien.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-GT-A).

Luật quét, gia hạn, kết xuất và mã lỗi ở BE [../../../be/kho/architecture/11-module-huy.md](../../../be/kho/architecture/11-module-huy.md).

## Route, menu, quyền

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/kho/disposal/list` | Danh mục hết giá trị; `?year=` mở đúng năm (link tin quét) | `Menu.Huy.DisposalList` + `Function.Huy.DisposalList.View` |

Nhóm menu "Hủy tài liệu" (sau "Tài liệu lưu trữ") có mục "Danh mục hết giá trị" (`pi pi-trash`). Nút Quét hồ sơ hết hạn, Gia hạn, Sửa ghi
chú theo `Function.Huy.DisposalList.Update`; Lãnh đạo chỉ xem, kết xuất và Mở hồ sơ. Hằng ở `shared/constants/disposal.constants.ts`, API ở
`services/disposal-list.service.ts`.

## Thành phần (`features/disposal`)

| File | Việc |
|---|---|
| `disposal-list` | Lọc năm (`/years`), lý do, trạng thái, từ khoá; một bảng phẳng Cấp · Mã lưu trữ · Tiêu đề / trích yếu · Thời hạn · Tài liệu · trang · Lý do huỷ · Ghi chú · Trạng thái; dưới bảng "Quét gần nhất" từ `customData.lastScanDate`. Thao tác: Gia hạn (mờ ở dòng trùng lặp), Sửa ghi chú (chỉ dòng Xem xét hủy), Mở hồ sơ |
| `disposal-extend-dialog` | Tải `GET {id}/extend`: thời hạn hiện tại, các thời hạn dài hơn để chọn, ô cho trường bắt buộc còn thiếu của hồ sơ (chọn theo bảng mã hoặc gõ, ngày dạng dd/mm/yyyy); lý do bắt buộc |
| `disposal-note-dialog` | Sửa ghi chú, để trống là xoá |
| `disposal-export-dialog` | Chọn năm, nhập số ký hiệu + địa danh rồi tải DOCX mẫu DM_HETGT |

Bảng theo thiết kế là bảng phẳng một cấp có cột Cấp (Hồ sơ / Tài liệu), không mở dòng; cột Ghi chú thêm so với thiết kế để thấy ghi chú
TT05 Đ48.5 trên từng dòng. Tin `DISPOSAL_LIST_SCANNED` trên chuông có link "Xem danh mục" về `/kho/disposal/list?year=<năm>`.

> **Tiếp:** [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md) — màn Phê duyệt thu nộp và khối Kết quả của cơ quan nộp.
