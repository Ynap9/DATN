# Màn Hủy tài liệu: danh mục hết giá trị và đề nghị hủy (TT05 Đ48, Đ50)

> **Phần 8/12** · trước: [07-so-phuong-tien.md](07-so-phuong-tien.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-22 (KHO-GT-B).

Luật và mã lỗi ở BE: danh mục [11-module-huy.md](../../../be/kho/architecture/11-module-huy.md), đề nghị và thực hiện huỷ
[11-2-huy-de-nghi.md](../../../be/kho/architecture/11-2-huy-de-nghi.md).

## Route, menu, quyền

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/kho/disposal/list` | Danh mục hết giá trị; `?year=` mở đúng năm (link tin quét) | `Menu.Huy.DisposalList` + `Function.Huy.DisposalList.View` |
| `/kho/disposal/proposal`, `proposal/:id` | Đề nghị hủy: danh sách, chi tiết (link tin gửi thẩm định) | `Function.Huy.Disposal.View` |

Mục "Hủy tài liệu" của nhóm Lưu trữ có hai tab: Danh mục hết giá trị, Đề nghị hủy; cơ quan quản lý nhà nước (QLNN) chỉ thấy tab sau. Nút Quét,
Gia hạn, Giữ lại, Sửa ghi chú theo `Function.Huy.DisposalList.Update`; cột chọn và nút Lập đề nghị hủy cần `Function.Huy.Disposal.Propose` + `.View`.
Hằng ở `shared/constants/disposal.constants.ts`, API ở `services/disposal-list.service.ts`, `services/disposal-proposal.service.ts`.

## Danh mục (`features/disposal`)

| File | Việc |
|---|---|
| `disposal-list` | Lọc năm (`/years`), lý do, trạng thái, từ khoá; một bảng phẳng Cấp · Mã lưu trữ · Tiêu đề (kèm số tài liệu, trang, ghi chú) · Thời hạn · Lý do huỷ · cảnh báo · Trạng thái; dưới bảng "Quét gần nhất" từ `customData.lastScanDate`. Thao tác: Gia hạn (mờ ở dòng trùng lặp), Giữ lại, Sửa ghi chú (chỉ dòng Xem xét hủy), Mở hồ sơ. Chọn nhiều dòng rồi Lập đề nghị hủy (n) |
| `disposal-extend-dialog` | Tải `GET {id}/extend`: thời hạn hiện tại, các thời hạn dài hơn để chọn, ô cho trường bắt buộc còn thiếu của hồ sơ (chọn theo bảng mã hoặc gõ, ngày dạng dd/mm/yyyy); lý do bắt buộc |
| `disposal-retain-dialog` | Giữ lại, bắt lý do; nói rõ năm sau quét lại |
| `disposal-note-dialog` | Sửa ghi chú, để trống là xoá |
| `disposal-export-dialog` | Chọn năm, nhập số ký hiệu + địa danh rồi tải DOCX mẫu DM_HETGT |

Bảng theo thiết kế là bảng phẳng một cấp có cột Cấp (Hồ sơ / Tài liệu), không mở dòng; số tài liệu và ghi chú
TT05 Đ48.5 nằm dưới tiêu đề để bảng không tràn. Dòng có `proposalCode` hiện "Trong đề nghị HUY-…" (bấm mở), khoá ô chọn, ẩn Gia hạn / Giữ lại; đổi
bộ lọc hoặc dòng vừa bị khoá thì bỏ chọn. Tin `DISPOSAL_LIST_SCANNED` trên chuông có link "Xem danh mục" về `/kho/disposal/list?year=<năm>`.

## Đề nghị hủy

| File | Việc |
|---|---|
| `proposal-create-dialog` | Lập Nháp từ dòng đã chọn, tích "Đã xem cảnh báo" từng dòng có cảnh báo, xong mở chi tiết |
| `proposal-list` | Lọc trạng thái, tìm theo mã, số quyết định |
| `proposal-detail` | Một màn cho mọi vai trò, tab Dòng đề nghị và Lịch sử; nút theo trạng thái + quyền, xem bảng dưới |
| `proposal-add-dialog` | Thêm dòng cùng năm danh mục; chỉ trả dòng đã chọn, màn chi tiết mới lưu |
| `proposal-return-dialog`, `proposal-decision-dialog`, `proposal-execute-dialog` | Trả lại (bắt lý do); số, ngày, người ký, tệp PDF; gõ lại đúng mã đề nghị mới bấm được Thực hiện hủy |

| Trạng thái | Người làm | Ở chi tiết |
|---|---|---|
| Nháp, Trả lại | Viên chức | Sửa ghi chú, gỡ / thêm dòng, Lưu, Gửi thẩm định (tự lưu trước khi gửi) |
| Chờ thẩm định | QLNN | Ý kiến từng dòng, ý kiến chung, Trả lại, Hoàn tất thẩm định |
| Đã thẩm định | Lãnh đạo | Nhập quyết định; từ bước này mọi người xem có Kết xuất kết quả thẩm định |
| Đã quyết định, Đang hủy | Viên chức | Thực hiện hủy / Hủy tiếp (chỉ dòng chưa hủy), thanh tiến độ, khối phần dữ liệu còn bản sao |

- Ý kiến thẩm định không chọn sẵn; nút "Đồng ý các dòng chưa có ý kiến" chỉ điền dòng trống. Thiếu ghi chú ở dòng Không đồng ý thì chuyển về trang
  có dòng đó. Ý kiến chưa gửi chỉ nằm ở máy, nên rời màn hoặc đóng tab thì hỏi lại (`unsavedChangesGuard`).
- Tiến độ hủy đọc lại chi tiết đề nghị theo chu kỳ (`isTaskRunning`), không gọi API tác vụ nền: người không bấm lệnh không xem được tác vụ của người khác.
- Hồ sơ Đã hủy: còn đặc tả, lịch sử, danh sách văn bản; mã văn bản không bấm được, không có Xem, Sửa, AIP.
- Bẫy: `app-input-text` tự cập nhật giá trị lúc khởi tạo, nên nghe `valueChanges` để đánh dấu "có thay đổi" sẽ sai; dùng sự kiện `(input)`.
- Bẫy: xoá hết chữ ở `app-input-text` vốn có chữ thì control thành `undefined` dù khai `nonNullable`; viết `value?.trim() ?? ''`.

> **Tiếp:** [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md) — màn Phê duyệt thu nộp và khối Kết quả của cơ quan nộp.
