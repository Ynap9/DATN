# Màn Cấu hình OCR dự án (AI)

> **Phần 24/25** · trước: [23-man-chi-phi.md](23-man-chi-phi.md) · sau: [25-man-cham-mau-qa.md](25-man-cham-mau-qa.md) · mục lục: [README.md](README.md)

Cấu hình OCR theo cặp dự án · loại tài liệu, hạn mức token của dự án, đọc thử một văn bản và OCR cả dự án. API, luật lưu và định dạng `pageRuleJson` ở
[BE 43](../../../be/sh/nghiep-vu/43-ai-cau-hinh-du-an.md) và [BE 27](../../../be/sh/nghiep-vu/27-ai-prompt.md); OCR cả dự án ở [BE 44](../../../be/sh/nghiep-vu/44-ai-ocr-ca-du-an.md).

| Thứ | Chỗ |
|---|---|
| Route | `/admin/ai/project-config?projectId=&documentTypeId=`, route và menu cùng `Function.Ai.ProjectConfig.View` |
| Màn | `features/ai/project-config/project-ai-config.component.*` |
| Chọn trang | `page-rule.ts` (đọc / kiểm / dựng JSON, có `page-rule.spec.ts`), `field-scope-cell.component.ts` |
| Đọc thử | `ocr-preview/` (dialog), quyền `Function.Ai.Ocr.Preview` |
| OCR cả dự án | Nút đầu trang + `ocr-run-confirm/` (hộp Ghi đè tất cả / Bỏ qua văn bản đã sửa / Huỷ), quyền `Function.Ai.Ocr.Run`, hằng `AI_OCR_EDITED_MODE` |
| Hạn mức | Dải số đầu form, `budget-form/` (dialog Sửa hạn mức), `services/project-ai-budget.service.ts` |
| Service / model | `services/project-ai-config.service.ts`, `services/ai-ocr.service.ts`; `models/` cùng tên |
| Hằng | `shared/constants/project-ai-config.constants.ts` |

## Hành vi

- Cặp chọn bằng picker dùng chung, `viewerRoles = ['Admin']`. Không có `Function.Ai.ProjectConfig.Update` thì chỉ xem.
- Form chỉ hiện khi cả 6 API tải xong và thành công; tải lỗi thì không cho sửa, tránh ghi đè cấu hình bằng form trống.
- Model chỉ liệt kê nhà cung cấp `OPENAI_COMPAT` đang bật; chế độ Nội bộ chỉ còn nhà cung cấp `LOCAL`.
- Prompt: "luôn dùng bản đang xuất bản" (gửi `null`) hoặc ghim bản đó. Bản ghim cũ không còn xuất bản thì form trở về `null`.
- Người dùng không gõ JSON chọn trang: `page-rule.ts` dựng từ ô tick; trường để "Lần lượt các trang đã chọn" không ghi vào `fields`.
- Đọc thử dùng cấu hình **đã lưu**, nên khoá nút khi cặp chưa có cấu hình hoặc dự án hết hạn mức; không ghi kết quả vào văn bản.
- OCR cả dự án: hỏi xác nhận → gửi `editedMode` null; BE trả `needsConfirmation` thì mở hộp 3 lựa chọn (bảng từng loại tài liệu, lý do bỏ qua, số đã ký)
  rồi gửi lại cùng `requestId`. Xong thì toast + dải báo trên màn có link "Xem tiến độ xử lý" (toast của layout không có chỗ gắn link). Nút khoá khi
  dự án Đang nghiệm thu / Đã xong hoặc hết hạn mức. Tin `AI_OCR_*` bấm vào mở màn này với `?projectId=`.
- Hạn mức tính cho cả dự án. Đóng dialog đọc thử hoặc lưu hạn mức chỉ tải lại số liệu, không đụng phần form đang sửa.
- Số hiện theo `vi-VN` qua `format-number.ts`; pipe `number` của Angular ra kiểu `3,466`.

## Lưu ý

- Lưu ý: `ai/model/paging` và `ai/provider/paging` chỉ nhận `pageSize` 1–200, gửi `-1` bị trả lỗi và màn không hiện form. Dùng `AI_OPTION_PAGE_SIZE`.
- Lưu ý: Khoá của bảng "Đọc trường này ở" là `fieldNameOcr` hiện tại của trường. Đổi tên khoá OCR sau khi xuất bản prompt thì phải
  xuất bản lại, nếu không BE không khớp được phạm vi trang của trường đó.
- Model dự phòng được lưu nhưng BE chưa dùng khi đọc. Đọc song song là số văn bản cùng lúc của OCR cả dự án.

> **Tiếp:** hết bộ tài liệu — quay lại [README.md](README.md).
