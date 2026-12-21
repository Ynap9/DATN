# Trang chủ số liệu

> **Phần 13/13** · trước: [12-kiem-chu-ky.md](12-kiem-chu-ky.md) · mục lục: [README.md](README.md)
> `features/home` tại `/kho`, API và cách tính: [BE 18](../../../be/kho/architecture/18-trang-chu-so-lieu.md). Cập nhật 2026-12-22.

Có `Function.Core.Dashboard.View` thì thấy "Tổng quan kho"; không có thì chỉ thấy tiêu đề "Trang chủ" và không gọi API nào. Số in kiểu Việt
(`9.610`, `93,5%`) bằng `toLocaleString('vi-VN')`, không dùng pipe `number` vì app chạy locale mặc định `en-US`.

| Khối | Cách làm |
|---|---|
| Thẻ số liệu | `GET summary`. Hồ sơ Đang lưu gồm cả gói tài liệu, có gói thì ghi tách dưới số |
| Việc cần chú ý | `GET attention`, chỉ hiện loại có việc; cả dòng là link |
| Hoạt động trong kỳ | `GET activity`, nạp lại khi đổi khoảng ngày; phiếu ghi thêm kết quả dưới tên chỉ tiêu |
| Xuất Excel | `GET export` theo khoảng ngày đang xem; quá 1 năm BE báo 4502 |

## Link của việc cần chú ý

| `type` | Màn đích |
|---|---|
| 1 | Đăng ký nộp `?status=2`: lọc Chờ xác nhận và mọi năm |
| 2 | Phê duyệt (mặc định đã là Đã trình, mọi năm) |
| 8 | Tiếp nhận `?status=7`: lọc Đang xử lý |
| 3 | Phiếu yêu cầu `?overdue=true`: tick sẵn Quá hạn |
| 4 | Chi tiết lượt sao lưu; ngày trong ngoặc lấy thêm từ `GET backup/run/{id}` vì `attention` chỉ trả `refId` |
| 5 | Một lượt thì mở lượt đó, nhiều lượt thì mở danh sách đợt kiểm `?tab=runs` |
| 6, 7, 9, 10 | Kiểm chữ ký định kỳ; có từ hai loại trở lên thì gộp một dòng "Chữ ký cần xử lý" |

Lưu ý: màn Đăng ký nộp, Tiếp nhận không có bộ lọc quá hạn nên số dòng ở màn đích có thể nhiều hơn số ở trang chủ.

Lưu ý: ô khoảng ngày dùng `app-calendar` kiểu `range`. Mới chọn một ngày thì giá trị form chưa đổi; đóng lịch lúc đó thì `onPeriodClose` đưa ô về
khoảng đang xem.

Lưu ý: tiêu đề khối dùng `div`, không dùng `h2`: CSS chung phóng to thẻ `h2` và đè class cỡ chữ của Tailwind.
