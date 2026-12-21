# Màn Kiểm chữ ký định kỳ, gia hạn dấu thời gian lưu trữ và phiên bản văn bản (NĐ 113 Đ16.6, Đ18.2)

> **Phần 12/13** · trước: [11-sao-luu.md](11-sao-luu.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-22 (KHO-BQ-C).

Luật xếp trạng thái, chặn lô ký, mã lỗi ở BE [08-3-luu-tru-kiem-chu-ky.md](../../../be/kho/architecture/08-3-luu-tru-kiem-chu-ky.md). API ở
`services/archive-signature-check.service.ts`, hằng ở `shared/constants/archive-signature-check.constants.ts`. Khác màn "Kiểm tra chữ ký"
của Ký số (`SIGNATURE_CHECK_URL`, tải tệp lên kiểm từng tệp).

## Thành phần

| Thành phần | Nội dung |
|---|---|
| `archive/signature-check/signature-check-page` | Tab trong mục Bảo quản. 8 thẻ số liệu và bảng của lượt đã xong gần nhất; mở ra lọc sẵn 4 trạng thái cần xử lý (đúng 4 loại vào chuông) |
| `signature-status-cell` | Trạng thái (rê chuột thấy lý do), dòng dưới ghi "Đang ở lô ký #n" (link nếu là lô của mình, không thì kèm tên chủ lô) hoặc "Đã gia hạn dd/MM/yyyy" |
| `certificate-cell`, `pdf-cell` | Số hiệu rút gọn 3 byte đầu, hạn chứng thư tô màu; nút xem PDF |
| `archive/document/document-edit/document-version-dialog` | Nút Phiên bản cạnh Lịch sử sửa ở màn văn bản: mới nhất trước, mỗi dòng xem được PDF |
| `shared/components/pdf-dialog` | `openPdfDialog(dialogService, tiêu đề, link$)`: hộp xem PDF dùng chung, lấy link tạm mới mỗi lần mở |

## Lưu ý

- `Signature.View` xem; Kiểm ngay, ô chọn và nút Gia hạn dấu thời gian cần `Signature.Update` (không cần quyền ký: kho đóng dấu bằng TSA).
- Gia hạn: hỏi xác nhận, gọi `archive-timestamp`, bỏ chọn rồi mở hộp chi tiết tác vụ nền (`openBackgroundTaskDetail`) để theo dõi.
- Lượt đang chạy: hỏi lại mỗi 3 giây, bảng vẫn là lượt cũ (`run/latest?succeededOnly=true`) tới khi lượt mới xong thì tự đổi.
- Khoá ô chọn (`lockReason`): đang ở lô ký, hồ sơ rời Đang lưu, Hợp lệ / Không có chữ ký / Lỗi đọc tệp / Không hợp lệ / Bị thu hồi, đã có
  tệp mới sau lượt đang xem. Khoá
  trên màn chỉ để dễ thấy, BE vẫn tự chặn văn bản đang ở lô.
- Mỗi chữ ký một dòng nên một văn bản có thể có nhiều dòng; số trên nút Gia hạn đếm theo văn bản.
- Đổi bộ lọc thì bỏ chọn; tải lại bảng thì bỏ chọn dòng vừa bị khoá. Đừng bỏ bước sau: ô vừa tick vừa khoá thì không bỏ tick được.
- Bẫy: nút xoá lọc của `app-multi-select` không đổi giá trị của form (thư viện chỉ nghe `onChange`), nên ô Trạng thái dùng thẳng `p-multiselect`.

> **Tiếp:** [13-trang-chu-so-lieu.md](13-trang-chu-so-lieu.md), trang chủ số liệu.
