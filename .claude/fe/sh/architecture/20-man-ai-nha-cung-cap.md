# Màn Nhà cung cấp AI và tab Model

> **Phần 20/21** · trước: [19-man-tien-do-xu-ly.md](19-man-tien-do-xu-ly.md) · mục lục: [README.md](README.md)

Màn quản trị nhà cung cấp AI (danh sách, trang chi tiết có tab Model và Header thêm), dialog API key và form model. Nghiệp vụ, luật
M1–M9 và mã lỗi ở [BE 20](../../../be/sh/nghiep-vu/20-ai-nha-cung-cap.md); đối chiếu code 2026-12-05.

## File

| Thứ | Chỗ |
|---|---|
| Route | `features/ai/ai.routes.ts`: `/sohoa/ai/provider` (danh sách), `/sohoa/ai/provider/:id` (chi tiết); hằng `AI_PROVIDER_URL` |
| Quyền vào màn | `Menu.Ai.Provider` hoặc `Function.Ai.Provider.View`: tick một Function con không cấp key Menu cha nên guard nhận cả hai |
| Danh sách | `features/ai/provider/ai-provider-list.component.*`, ô dựng ở `ai-provider-cells.ts` |
| Chi tiết | `ai-provider-detail.component.*` (thông tin, tab Model, tab Header thêm) |
| Form nhà cung cấp | `ai-provider-form/`; mở bằng `openAiProviderForm` trong `ai-provider-dialogs.ts` |
| API key | `ai-provider-api-key/`; `openAiProviderApiKey`, `downloadAiProviderApiKey` (qua `DownloadService`, không tự ghép blob) |
| Tab Model + form | `ai-model-tab/`, `ai-model-form/` |
| Service / model | `services/ai-provider.service.ts`, `services/ai-model.service.ts`, `models/ai-model.model.ts` |
| Hằng | `shared/constants/ai-provider.constants.ts`: giao thức, phạm vi, khả năng, giới hạn, placeholder, mã lỗi 901 / 915 |

## Quyền theo nút

| Nút | Key |
|---|---|
| Thêm nhà cung cấp | `Function.Ai.Provider.Create` |
| Sửa, đặt / đổi API key, thêm / sửa / xoá model | `Function.Ai.Provider.Update` |
| Xoá nhà cung cấp | `Function.Ai.Provider.Delete` |
| Tải file API key | `Function.Ai.Provider.DownloadApiKey` |

Model dùng lại key của nhà cung cấp, không có key riêng.

## Hành vi cần nhớ

- Lưu nhà cung cấp mới xong tự mở dialog API key; key chỉ hiện dạng che, lấy lại bằng "Tải file API key" (BE ghi nhật ký).
- Nút "Thêm nhà cung cấp" nằm cuối hàng bộ lọc (riêng màn này), không ở thanh tiêu đề. Popup: Phạm vi chỉ "Nội bộ / Công khai" (mã
  LOCAL / PUBLIC xem ở chip danh sách), selectbutton cao 36px rộng vừa chữ; nhãn Phạm vi / Trạng thái tự dựng nên đặt `leading-[normal]`
  để cao bằng nhãn `app-select`, ô thẳng hàng với Giao thức.
- Form nhà cung cấp: giao thức HTTP tuỳ chỉnh mới hiện ô Tên header API key, Tiền tố và danh sách header thêm. Nhà cung cấp đã có
  model thì khoá đổi giao thức.
- Form model chỉ báo lỗi sau lần Lưu đầu (cờ `submitted`), lỗi hiện tại từng ô. Giao thức khác HTTP tuỳ chỉnh không có ô Mẫu request
  và Mapping kết quả. Khi sửa, ô Mã bị khoá.
- API ghi của model trả `400` khi sai định dạng DTO: service tắt toast chung (`SKIP_ERROR_TOAST`) để dialog tự báo; lỗi nghiệp vụ
  (placeholder lạ, model đang được dự án dùng `917`, trùng mã `916`) hiện toast và dialog giữ nguyên để sửa tiếp.
- Mở dialog sửa mà model đã bị xoá (`915`) hoặc nhà cung cấp mất (`901`) thì dialog đóng và danh sách nạp lại.
- Xoá nhà cung cấp còn model bị BE từ chối (`903`), toast nêu rõ còn model.

Bẫy: ô Mẫu request phải là JSON object hợp lệ ngay lúc gõ, nên placeholder số cũng phải đặt trong ngoặc kép
(`"max_tokens": "{{max_tokens}}"`). Gõ `{{max_tokens}}` trần làm FE và BE đều báo sai JSON; đừng nới kiểm tra ở FE để cho qua.

## Kiểm thử

Kiểm trình duyệt 21 ca (tạo qua giao diện, API key, tải file, lọc, thêm / sửa model, `917`, xoá `903`) đạt 21/21 ngày 2026-12-05
trên LocalDB riêng. Lưu ý khi tự động hoá: mục menu "⋯" của PrimeNG chỉ nhận click trên liên kết bên trong `li`, bấm vào `li` thì
không chạy.

> **Tiếp:** [21-man-trang-chu.md](21-man-trang-chu.md) — Trang chủ Admin.
