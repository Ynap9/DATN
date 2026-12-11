# Màn Chi phí (Operation)

> **Phần 23/25** · trước: [22-man-trang-chu-vai.md](22-man-trang-chu-vai.md) · mục lục: [README.md](README.md)

Chỉ đọc, chỉ Admin / SuperAdmin: chi phí tiền công theo dự án và theo người. Luật tính tiền, ai bị tính, dự án Hết hạn ở
[BE 41](../../../be/sh/nghiep-vu/41-chi-phi.md); FE **không tự tính tiền**, chỉ hiện số BE trả và định dạng.

| Thứ | Chỗ |
|---|---|
| Route | `/sohoa/operation/cost?tab=user&keyword=&statuses=2,3&role=&projectId=&pageNumber=&pageSize=`, `permissionGuard` [`FUNCTION_DASHBOARD_VIEW`] (key chỉ Admin / SuperAdmin có); menu "Chi phí" (`pi-chart-bar`) sau "Tiền công" |
| Màn | `features/operation/cost/cost-list.component.*`; ô bảng `cost-cells.ts`; dialog `cost-project-dialog/`, `cost-user-dialog/` |
| Service / model | `DashboardService` 5 hàm `findCost*` (`summary`, `projects`, `project`, `users`, `user`), phần Cost của `models/dashboard.model.ts` |
| Hằng | `shared/constants/cost.constants.ts` (`COST_URL`, tab, vai trò, trang 25 / [10, 25, 50, 100]); `WAGE_URL` ở `wage.constants.ts` |

## Dải số, tab, bộ lọc

- Dải 4 số (Thực nhận, Giá công ty, Chênh lệch, Văn bản đã kiểm / tổng) lấy `costs/summary`, **không đổi theo bộ lọc**. Đơn vị triệu
  (`formatMillions`), `null` → "—", đang tải lần đầu hiện skeleton.
- Hai tab "Theo dự án" / "Theo người". Bộ lọc thuộc từng tab: đổi tab bỏ hết lọc và về trang 1. Số cạnh tên tab tab đang mở =
  `totalItems` theo bộ lọc; tab kia gọi `pageSize` 1 không lọc, tải lúc mở trang / đổi tab / Làm mới.
- Lọc nằm trên URL (`replaceUrl`, giá trị mặc định không ghi); giá trị lạ (tab, trạng thái, vai trò, `pageSize`) bị bỏ qua. Tìm kiếm
  debounce 400 ms. Tải bằng `Subject` + `switchMap`: đổi lọc nhanh thì request cũ bị huỷ.
- Tab dự án lọc giai đoạn (nhiều lựa chọn); tab người lọc vai trò Data / QA (Leader không có dòng tiền công) và dự án
  (`project/dropdown`, sắp theo tên `vi`).

## Tab Theo dự án

- Cột: Dự án, Giai đoạn, Data · QA (số thành viên), Văn bản, Đã kiểm, QA đạt, Thực nhận, Giá công ty, Chênh lệch.
- Ô Đã kiểm là thanh + %, tooltip "x / y văn bản". QA đạt "—" khi dự án không bật QA; tiền "—" khi dự án Hết hạn (BE trả `null`).
- Tag giai đoạn dùng `getProjectStatusBadge` như các màn khác (Hết hạn đỏ), không tô riêng cho màn này.
- Dòng "Tổng theo bộ lọc" lấy `summary` của response: văn bản, QA đạt, tiền (`null` → "—").

## Tab Theo người

- Cột: Người (họ tên + tài khoản), Vai trò, Dự án, Đang giữ, Đã kiểm / chấm, Chưa xong, Thực nhận, Giá công ty, Chênh lệch.
  Với QA, "Đã kiểm / chấm" là số văn bản đã chấm. Dòng tổng chỉ có tiền.

## Dialog chi tiết

- Mở bằng bấm **tên** (ô `CUSTOM_COMP` phát sự kiện qua `TBL_CUSTOM_COMP_EMIT`), không bấm cả dòng: bảng chung không có sự kiện dòng
  và đã chốt không sửa bảng chung vì việc này.
- Dialog dự án (rộng 1060 px): phụ đề "Thực nhận … đ · Giá công ty … đ" (`null` → "—"); bảng 7 cột người × loại văn bản; người đã gỡ có
  nhãn "Đã gỡ"; dòng văn bản Admin kiểm hộ ghi "Không gắn người"; dòng Tổng. Nút "Mở màn Tiền công" đóng dialog rồi sang
  `WAGE_URL?projectId=` ([14](14-man-tien-cong.md)).
- Dialog người: tiêu đề "{họ tên} · {vai}"; bảng 8 cột dự án × loại văn bản; vai QA đổi nhãn thành "Đã chấm" (văn bản) và
  "Lượt chấm" (lượt), vai Data là "Đã kiểm" / "Ô có dữ liệu"; dòng Tổng.

## Định dạng tiền

Tiền trong bảng là số vi-VN đủ chữ số, không kèm "đ" (ô `NUMBER`, `null` → "—"); `formatCostCell` cho dòng tổng, `formatCostMoney`
(kèm "đ") cho phụ đề dialog, cả hai ở `cost-cells.ts`. Dòng tổng dựng bằng input `footerCells` của `DataTable`
([05](05-conventions.md)).

Lưu ý: `app-select` / `app-multi-select` phát lại giá trị lúc khởi tạo, nên các hàm `onStatusesChange` / `onRoleChange` /
`onProjectChange` so với giá trị đang chọn rồi mới ghi URL; bỏ so sánh thì mỗi lần mở trang đẩy một vòng điều hướng thừa.

Lưu ý: API `costs/*` dựng dòng tiền của mọi dự án nên chậm hơn các API danh sách thường (xem [BE 41](../../../be/sh/nghiep-vu/41-chi-phi.md));
vì vậy số cạnh tab kia chỉ tải ở các mốc trên, không tải lại mỗi lần đổi lọc.

## Đã kiểm thực tế

Chrome headless qua CDP trên DB demo `SO_HOA_DEMO` (1366 / 1920 px): menu và chặn quyền (Leader / Data / QA về trang access, không gọi API),
dải số, hai tab và mọi bộ lọc trên URL, dòng tổng khớp `summary`, hai dialog (QA đã chấm 20 văn bản / 24 lượt), tổng tiền dialog dự án =
màn Tiền công, lỗi 500 không vỡ màn. Đạt. "Đã gỡ" / "Không gắn người" và phân trang nhiều trang chỉ kiểm bằng response giả (demo không có
dữ liệu đó). Còn lại: ở 1366 px vùng bảng cuộn ngang ~90 px vì cột tên giữ tối thiểu 220 px.

> **Tiếp:** [24-man-cau-hinh-ocr.md](24-man-cau-hinh-ocr.md) — cấu hình OCR theo dự án và đọc thử.
