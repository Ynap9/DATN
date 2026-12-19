# Màn Sổ phương tiện lưu trữ (TT05 Đ30.4)

> **Phần 7/8** · trước: [06-khai-thac.md](06-khai-thac.md) · tiếp: [08-huy-tai-lieu.md](08-huy-tai-lieu.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-BQ-D).

Luật nghiệp vụ, công thức hạn và mã lỗi ở BE [../../../be/kho/architecture/08-module-luu-tru.md](../../../be/kho/architecture/08-module-luu-tru.md).

## Route, menu, quyền

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/kho/archive/storage-medium` | Bảng phương tiện + hộp thêm / sửa, hộp đổi trạng thái | `Menu.BaoQuan.StorageMedium` + `Function.BaoQuan.StorageMedium.View` |

Mục "Sổ phương tiện" (`pi pi-server`) cuối nhóm "Tài liệu lưu trữ", sau Kiểm tra tài liệu. Nút Thêm, cột Thao tác và bấm mã mở hộp sửa
theo `Function.BaoQuan.StorageMedium.Update`; Lãnh đạo chỉ xem bảng. Hằng ở `shared/constants/storage-medium.constants.ts` (URL ở
`archive.constants.ts`), API ở `services/storage-medium.service.ts`.

## Thành phần (`features/archive/storage-medium`)

| File | Việc |
|---|---|
| `storage-medium-page` | Ô tìm mã / tên (debounce 400 ms), lọc Loại, Trạng thái, Hạn chuyển đổi; bảng Mã · Tên · Loại · Mục đích · Dung lượng · Đưa vào dùng · Độ bền · Hạn chuyển đổi · Trạng thái; thao tác Sửa, Đổi trạng thái (chỉ Đang dùng), Xoá (mờ khi Đã chuyển đổi) |
| `storage-medium-form` | Thêm / sửa; sửa thì tải `findById` để có số hiệu, nơi đặt, ghi chú; bắt nhập độ bền (năm) hoặc ngày hết độ bền trước khi gửi |
| `storage-medium-status-dialog` | Chọn Đã chuyển đổi (phương tiện thay thế lấy từ `/in-use` trừ chính nó, ngày chuyển đổi mặc định hôm nay) hoặc Ngừng dùng |

Cột Trạng thái dùng `storageMediumBadge`: phương tiện Đang dùng có cờ thì hiện "Quá hạn chuyển đổi" (đỏ) / "Sắp tới hạn" (vàng) thay
chữ Đang dùng; Đã chuyển đổi hiện "Đã chuyển đổi → mã thay thế". Cờ do BE tính (`deadlineState`), FE không tự tính lại ngày.

Lưu ý: xoá phương tiện đang là thay thế của phương tiện khác không mờ sẵn trên bảng (danh sách không trả cờ đó); BE trả 2435 và câu
lỗi hiện qua toast.

## Đã kiểm

`npm run build:kho` sạch. Giao diện chạy Chrome headless ở 1440px (FE 4284, BE 5275): thêm, lọc quá hạn, đổi trạng thái sang Đã chuyển
đổi, xoá phương tiện thay thế bị chặn kèm toast 2435; không lỗi console. Chưa kiểm: màn hẹp dưới 1440px, tài khoản Lãnh đạo.

Lưu ý: bảng 10 cột chỉ vừa khung 1440px khi Loại, Mục đích, Độ bền được xuống dòng và Tên tối thiểu 130px; thêm cột hoặc đặt lại
`nowrap` thì cột Thao tác bị đẩy khuất sang phải.
