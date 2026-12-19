# Sổ phương tiện lưu trữ

> **Phần 12/12** · trước: [11-module-tra-cuu.md](11-module-tra-cuu.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-19 (KHO-BQ-D).

`StorageMediumService` (`Module/Archive`): sổ thiết bị chứa dữ liệu số của kho (TT05 Đ30.4, NĐ 113 Đ18.2b–c). Kho chỉ số hoá nên
sổ chỉ có thiết bị / vật mang tin, không có kho giấy. Mỗi thao tác ghi một `SaveChanges`, không transaction.

## Entity `baoquan.StorageMedium`

| Trường | Ý nghĩa |
|---|---|
| `Code` | Mã, unique có lọc `[Deleted] = 0` (xoá rồi dùng lại mã được) |
| `Type` | 1 Ổ cứng máy chủ · 2 Mảng lưu trữ · 3 Băng từ · 4 Đĩa quang · 5 Khác |
| `Purpose` | 1 Lưu chính · 2 Sao lưu |
| `CapacityGb` | `decimal(18,2)`, FE hiện TB từ 1000 GB |
| `InUseDate` | Ngày đưa vào sử dụng, chỉ lưu ngày |
| `DurabilityYears` / `DurabilityEndDate` | Phải có ít nhất một; có cả hai thì **ngày hết độ bền thắng** |
| `Status` | 1 Đang dùng · 2 Đã chuyển đổi · 3 Ngừng dùng |
| `ReplacedById`, `ConvertedDate` | Chỉ ghi khi sang Đã chuyển đổi; Id thuần, không FK |

Hằng ở `StorageMediumConst` (shared/Constants/Archive). Migration `Add_StorageMedium` chỉ tạo bảng này.

## Hạn chuyển đổi

```text
hạn = (DurabilityEndDate ?? InUseDate + DurabilityYears năm) − 1 năm
cờ (chỉ Đang dùng): hạn < hôm nay → 2 Quá hạn (đỏ); hạn < hôm nay + 6 tháng → 1 Sắp tới hạn (vàng); còn lại 0
```

Không lưu cột hạn: `FindPaging` tính lại bằng `let` trong LINQ (SQL dịch được `DATEADD`) để lọc `Deadline`, `Fill` tính lại trong bộ
nhớ cho từng dòng. Hai chỗ phải cùng công thức; harness 3l–3m giữ chúng khớp. P1 chỉ tô màu trên màn, không thông báo, không job.

## Luật trạng thái và xoá

| Việc | Luật |
|---|---|
| `ChangeStatus` | Chỉ từ Đang dùng; đích Đã chuyển đổi hoặc Ngừng dùng, cả hai là trạng thái cuối |
| Sang Đã chuyển đổi | Bắt buộc `ReplacedById` + `ConvertedDate`; thay thế phải là phương tiện khác, đang dùng; ngày trong [`InUseDate`, hôm nay] |
| Sang Ngừng dùng | Bỏ qua `ReplacedById` / `ConvertedDate` gửi lên |
| `Update` | Sửa thông tin ở mọi trạng thái (sửa nhầm), không đổi trạng thái; không cho `InUseDate` muộn hơn `ConvertedDate` |
| `Delete` (mềm) | Chặn khi Đã chuyển đổi hoặc đang là `ReplacedById` của phương tiện khác; muốn bỏ thì chuyển Ngừng dùng |

Mã thay thế đọc bằng `IgnoreQueryFilters` để lịch sử không mất mã kể cả dòng đã xoá mềm.

## API `api/v1/archive/storage-medium`

| Method | Đường dẫn | Quyền |
|---|---|---|
| GET | `/` (`keyword`, `type`, `status`, `deadline`, phân trang) · `/{id}` · `/in-use` (ô chọn thay thế) | `Function.BaoQuan.StorageMedium.View` |
| POST / PUT / DELETE | `/` · `/{id}` · `/{id}/status` · `/{id}` | `Function.BaoQuan.StorageMedium.Update` |

Menu `Menu.BaoQuan.StorageMedium` dưới `Menu.BaoQuan`. Không sửa `SeedRolePermission`: luật sẵn có cho Viên chức lưu trữ mọi Function
Bảo quản và Lãnh đạo mọi `.View` Bảo quản tự cấp key mới. Nhật ký: `ACTION_STORAGE_MEDIUM_UPDATE`, loại Create / Update / Delete.

## Mã lỗi

| Mã | Khi |
|---|---|
| 2431 | Không tìm thấy |
| 2432 | Trùng mã |
| 2433 | Thiếu cả độ bền lẫn ngày hết độ bền |
| 2434 | Sang Đã chuyển đổi thiếu phương tiện thay thế hoặc ngày |
| 2435 | Xoá phương tiện đã chuyển đổi hoặc đang là thay thế |
| 2436 | Thay thế là chính nó / không có / không Đang dùng, hoặc ngày chuyển đổi ngoài khoảng |
| 2437 | Đổi trạng thái phương tiện không còn Đang dùng |
| 2438 | Thiếu mã, tên hoặc ngày đưa vào sử dụng |

Lỗi chung 400 cho loại / mục đích lạ, dung lượng âm, độ bền ngoài 1–1000 năm, ngày hết độ bền không sau ngày dùng, chữ quá dài.

## Đã kiểm

Harness 58/58 trên LocalDB riêng (quyền mặc định, kiểm đầu vào, cờ hạn kể cả biên hạn = hôm nay, lọc SQL, đổi trạng thái, xoá,
nhật ký). HTTP trên 5275: 15 lời gọi đủ mã lỗi và đường thành công. Chưa kiểm: gọi bằng tài khoản Lãnh đạo qua HTTP (mới kiểm ở
service), migration chưa áp KHO_DB.
