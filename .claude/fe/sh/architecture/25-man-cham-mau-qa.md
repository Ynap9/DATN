# Chấm mẫu QA (FE)

> **Phần 25/25** · trước: [24-man-cau-hinh-ocr.md](24-man-cau-hinh-ocr.md) · mục lục: [README.md](README.md)

Dự án bật chấm mẫu thì QA không chấm hết mà bốc mẫu theo phiếu nhập liệu. Luật, API và mã lỗi ở
[BE 18](../../../be/sh/nghiep-vu/18-qa-cham-mau.md); thông báo ở [BE 37](../../../be/sh/nghiep-vu/37-thong-bao.md).

| Thứ | Chỗ |
|---|---|
| Hằng, badge trạng thái phiếu, công thức n / k, mã lỗi 327 / 332–335 / 357–362 | `shared/constants/qa-assignment.constants.ts` |
| Model, service (`config`, `ticket/paging`, `ticket/{id}/sample`) | `models/qa-assignment.model.ts`, `services/qa-assignment.service.ts` |
| Phân QA theo người nhập (`qa-reviewer`) | `services/assignment.service.ts` |
| Hộp cấu hình | `features/construction/project/qa-sampling-config-dialog/` |
| Bảng người nhập + phân QA | `features/operation/assignment/qa-reviewer-list/`, `qa-reviewer-dialog/` |
| Khối phiếu chấm mẫu | `features/construction/submission/sample-ticket-panel/` |

## Cấu hình (màn Dự án)

Action "Cấu hình chấm mẫu" (quyền cấu hình dự án `ProjectConfig.Update`, nên chỉ Admin) chỉ hiện ở dự án có QA. Hộp có công tắc, % mẫu, % ngưỡng sai (1–100, mặc định 30 / 50),
câu ví dụ "Phiếu 100 văn bản → bốc n mẫu; sai từ k mẫu là trượt". Lưu lỗi (vd `360` bật giữa chừng, `357` tắt khi còn phiếu) thì công tắc
trả về giá trị đã lưu.

## Phân QA (màn Chia phiếu, vai QA)

Cặp có `isQaSamplingEnabled` thì tab QA của màn Chia phiếu thay bảng cũ bằng `app-qa-reviewer-list`: lọc Mọi người nhập / Chưa phân QA
(`isUnassigned`), tìm, chọn nhiều dòng → Phân QA / Bỏ phân; "Đổi QA" từng dòng. Dự án đóng thì nút khoá kèm lý do. Phiếu đang chấm giữ QA
cũ tới khi đạt.

## Khối phiếu ở danh sách văn bản (chế độ QA)

`app-sample-ticket-panel` ở đầu danh sách khi xem QA và dự án bật chấm mẫu. Mặc định chỉ phiếu chưa xong (`statuses`), link "Hiện cả phiếu
đã đạt". Nút theo dòng:

| Trạng thái phiếu | Nút |
|---|---|
| Chờ bốc mẫu | Bốc mẫu (xác nhận) — chỉ QA của phiếu hoặc Admin, dự án Đang triển khai |
| Đang chấm | Chấm mẫu → danh sách lọc `qaTicketId` + `isSample=true` + đã kiểm + chưa QA |
| Còn lại / dự án không Đang triển khai | Xem văn bản (lọc `qaTicketId`); dòng phụ báo chưa bốc / chấm được |

Chip "Phiếu #id · chỉ mẫu" có nút x bỏ lọc phiếu. `qaTicketId`, `isSample` nằm trong `submission-query.ts` nên màn QA mang theo khi đi
trước / sau. Ở màn QA, query có `isSample` thì hiện tag "Mẫu"; chấm xong mà `ticketStatus` là Đạt / Trượt thì toast rồi về danh sách
(bỏ lọc mẫu). Mã `333` (văn bản ngoài mẫu khi phiếu đang chấm) cũng về danh sách; phiếu đã đạt thì chấm lại văn bản đã Đạt nhận `332`.

## Thông báo

Nhóm "Chấm mẫu QA": `QA_SAMPLE_READY` (icon xanh dương) và `QA_SAMPLE_CONCLUDED`. Tin chốt mới chỉ có trượt (icon đỏ theo `isPassed`
qua `getNotificationIcon`); icon xanh lá chỉ còn cho tin đạt đã lưu trước khi BE ngừng gửi. Tin trượt mở dialog văn bản sai như `QA_RETURNED`
(link "Xem văn bản sai"); tin sẵn sàng / đạt cũ sang danh sách văn bản của cặp `?view=qa`. Người nhập không có dải báo phiếu bị trả trên
màn: biết qua chuông và tab Trả lại.

## Đã kiểm

2026-12-13 (Task 146, DB demo `SO_HOA_DEMO`, dự án ZZTEST146 đã dọn): cấu hình (ví dụ n / k, chặn ô rỗng, chỉ Admin, `360`, `357`); phân QA
(dialog bỏ QA bị tắt, Đổi / Bỏ phân, dự án Đã xong chỉ xem); phiếu WAITING sau văn bản thứ 10 + tin cho QA; bốc trùng → toast `335` rồi tải lại;
chấm Đạt hết mẫu → phiếu Đạt, không có tin; văn bản ngoài mẫu `333`; trượt → toast, tin đỏ cho người nhập + Leader (kèm tên người nhập),
dialog 2 văn bản sai, tab Trả lại 10; sửa văn bản khi phiếu đang chấm `332`; đổi QA chuyển phiếu WAITING, phiếu ACTIVE giữ QA cũ; trượt 3 vòng
→ phiếu huỷ, 10 văn bản về pool.
- Lưu ý: `totalRecords` của `BaseComponent` mặc định 100 nên khối phiếu và bảng phân QA nháy "100 phiếu" / "100 người nhập" lúc đang tải;
  component có bảng phân trang phải `override totalRecords = 0`.

## Dự án Lưu trữ

Người không phải Admin không thấy dự án Lưu trữ ở bất kỳ đâu (BE lọc và trả `303`, [BE 45](../../../be/sh/nghiep-vu/45-giai-phong-kho-luu-tru.md)).
FE không cần lọc thêm; vào thẳng link cũ thì nhận "không tồn tại" như dự án đã xoá.
