# Màn module Operation

> **Phần 10/13** · trước: [09-man-qa.md](09-man-qa.md) · mục lục: [README.md](README.md)

Hai màn: Thành viên dự án (Task 47, mở cho Leader ở Task 60 ngày 2026-11-27), Nhóm nhân viên (Task 49), 2026-11-23; màn Chia phiếu ở [13-man-chia-phieu.md](13-man-chia-phieu.md).
BE ở [../../be/nghiep-vu/21-thanh-vien-du-an.md](../../../be/sh/nghiep-vu/21-thanh-vien-du-an.md),
[24-don-gia-tien-cong.md](../../../be/sh/nghiep-vu/24-don-gia-tien-cong.md) và [19-nhom-nhan-vien.md](../../../be/sh/nghiep-vu/19-nhom-nhan-vien.md).

**Picker dùng chung** `shared/components/project-pair-picker` (`app-project-pair-picker`): tải mọi cặp một lần
(`construction/project/paging?pageSize=-1`), giữ cặp có `viewerRole` trong input `viewerRoles`, nhớ cặp trên URL
(`?projectId=&documentTypeId=`, merge với tham số lọc khác). Phát `pairsLoaded` (danh sách) và `pairChange` (cặp mới; `null` khi
mất cặp). `reload()` tải lại danh sách và **luôn** phát lại cặp đang chọn với dữ liệu mới (vd sau `818` dự án vừa đóng).

## Quyền hiện mục menu Vận hành (Task 57)

Mục menu xét key trong `app.menu.ts`; có **bất kỳ** key trong mảng là hiện. Leader không được cấp key `Menu.Operation.*` (tick menu cấp luôn mọi key con, vd `BonusPool.View`, [BE 03](../../../be/sh/nghiep-vu/03-vai-tro-mac-dinh.md)) nên menu phải nhận cả key `Function`.

- **57.1 Chia phiếu:** `[MENU_OPERATION_ASSIGNMENT, FUNCTION_ASSIGNMENT_MANAGE]`, giống `ASSIGNMENT_PERMISSIONS` của route. Leader có `Assignment.Manage` thấy menu, mở được, picker tự chọn cặp mình là Leader.
- **57.2 Thành viên dự án:** Task 57 giữ chỉ `MENU_OPERATION_PROJECT_MEMBER`; Task 60 (M2-F08) mở màn cho Leader nên menu đổi sang
  `[MENU_OPERATION_PROJECT_MEMBER, FUNCTION_PROJECT_MEMBER_MANAGE]`, Leader có `ProjectMember.Manage` thấy menu.
- **57.3 Nhóm nhân viên:** giữ nguyên. `Menu.Operation.StaffGroup` chỉ có một con nên Leader có `StaffGroup.Manage` là menu tự bật (`ResolveGrantedKeys`).
- **57.4:** mảng key viết tại chỗ trong `app.menu.ts`, không export từ `operation.routes.ts` (menu không phụ thuộc module lazy).

Đã test trình duyệt 2026-11-26 (user tạm, đã xoá): Leader thấy Chia phiếu + Nhóm nhân viên, chưa thấy Thành viên dự án (Task 60 đã mở); Data / QA không thấy cả ba mục Vận hành trừ Tiền công; Admin đủ mục.

## Thành viên dự án

| Thứ | Chỗ |
|---|---|
| Route | `/sohoa/operation/project-member?projectId=&documentTypeId=`, `permissionGuard` và mục menu cùng [`MENU_OPERATION_PROJECT_MEMBER`, `FUNCTION_PROJECT_MEMBER_MANAGE`] |
| Màn | `features/operation/project-member/project-member-list.component.*` |
| Ô bảng | `project-member-cells.ts`: vòng chữ cái, chip vai trò, giá (Admin / 2 ô riêng của Leader), trạng thái; thao tác ⋯ Sửa / Gỡ khỏi dự án khai trong màn (`visible: row.canEdit`, dòng của chính Leader không có nút) |
| Dialog | `project-member-add/` (Thêm), `project-member-edit/` (Sửa); Gỡ dùng `ConfirmationService` ngay trong màn |
| Service / model | `services/project-member.service.ts`, `services/staff-group.service.ts` (dùng paging); `models/project-member.model.ts`, `models/staff-group.model.ts` |
| Hằng | `shared/constants/project-member.constants.ts`; 4 key `Function.Operation.*` trong `permission.constants.ts` |

- Cặp qua picker dùng chung (`viewerRoles = ['Admin', 'Leader']`); thiếu / sai cặp trên URL → cặp đầu tiên (dự án sắp theo tên).
  Không có cặp nào → "Bạn chưa là Leader của dự án nào", ẩn bảng và nút Thêm.
- **Chế độ Leader** = `pair.viewerRole === 'Leader'` (theo cặp, không theo vai trò hệ thống). Admin giữ nguyên giao diện Task 47.
  Leader quản lý **cả cặp** (BE trả chính mình + mọi Nhập liệu / QA): banner xanh "Bạn quản lý mọi nhân viên của cặp này…", tab Tất cả /
  Nhập liệu / QA. Dòng của mình lên đầu trang, nền accent (`rowClass`), nhãn "Bạn", không thao tác. Giá công ty chỉ xem (khoá);
  giá thực nhận trống → "Chưa đặt giá" (đặt được trước giá công ty).
- Không còn ô / cột / chip "Leader quản lý" (Task 136): POST không gửi `managedByUserId`, PUT `member/{id}` chỉ gửi `isActive` kèm
  `clearManager: false` (trường bắt buộc của DTO, BE bỏ qua); `managedByUserId` / `managedByFullName` / `unmanagedMemberCount` còn trong model
  response nhưng không hiển thị. Gỡ Leader: xác nhận "nhân viên của cặp không đổi", toast "Đã gỡ {tên}".
- Dialog của Leader (`isLeaderView` trong `IProjectMemberDialogData`): Thêm chỉ Nhập liệu / QA, nhóm chỉ nhóm mình là trưởng (BE lọc).
  Sửa chỉ gửi `actualPrice` (gửi `companyPrice` là `809`); chưa có giá công ty vẫn sửa được giá thực nhận.
- Thêm có khối "Đơn giá" (Task 133, ẩn khi vai Leader): Admin 2 ô, Leader chỉ ô thực nhận; đơn vị theo vai `MEMBER_PRICE_UNIT` ("đ / trường",
  "đ / lượt chấm"), câu "Áp chung cho n người (thêm theo nhóm: mọi người) được thêm"; thực nhận > giá công ty → lỗi tại ô, khoá nút; đổi vai xoá giá;
  bỏ trống thì không gửi. Bẫy khi kiểm tự động: `app-input-number` có `max` chỉ nhận số khi phím vừa gõ là phím số, `insertText` bị trả về giá trị cũ.
  Giá gửi kèm ngay trong `POST member` (một lời gọi); giá sai → BE `808` cả request, chưa ai được thêm, giữ popup. Lệch spec 136.5 (POST rồi
  PUT `member/price`) đã chốt giữ cách này.
- Cột và tab gán lại khi đổi cặp, không dùng getter: getter trả mảng mới mỗi lần render làm `DataTable` dựng lại cột.
- Dự án `DONE` / `EXPIRED` → banner xám chỉ xem, ẩn Thêm và Sửa / Gỡ (BE chặn `818` cả SuperAdmin); Lưu trữ chỉ xem với Leader, Admin vẫn thao tác (`isProjectMemberClosed`).
- Số trên 4 tab = `totalItems` của 4 lần paging `pageSize 1` cùng từ khoá; tải lại khi đổi cặp / từ khoá / sau Thêm, Gỡ.
- Sửa chỉ gửi phần đã đổi: giá qua `member/price`, rồi Đang làm qua `member/{id}`. Giá lưu được mà bước sau lỗi →
  giữ dialog, lần bấm sau chỉ gửi phần còn lại; đóng bằng Huỷ vẫn tải lại bảng.
- Giá đã có không xoá được (BE: `null` = giữ nguyên) → lỗi tại ô, khoá Lưu. Thực nhận không vượt giá công ty (khi đã có).
- Lỗi trong dialog giữ dialog; `onMemberError` báo màn tải lại cặp (`805`, `818`) hoặc bảng (`806`). `821` / `808` / `809` toast câu BE.
- Đã kiểm 2026-11-27 trên dự án test `ZZTEST60` (đã xoá): 24/24 lần kiểm phủ 12 ca bảng 60.2 — Admin, 2 Leader cùng cặp,
  Leader không có cặp, dự án Đã xong, dự án không QA (nút QA khoá), lỗi `821` giả lập (toast câu BE, dialog giữ).
- Đã kiểm 2026-12-06 (Task 136, Chrome headless, BE trỏ `SO_HOA_DEMO`, `ZZTEST136` đã xoá): 22 ca K1–K6 đạt — thêm kèm giá Admin / Leader
  (một POST), cả nhóm kèm giá, lỗi vượt giá, vai Leader không khối giá, PUT chỉ `isActive`, gỡ Leader, nhãn hộp ở cây / chi tiết phiếu / Trang chủ.
- Đã kiểm ghi thật 2026-12-02 (Task 88, LocalDB riêng `ZZTEST88` đã xoá, BE bản main): 34 lần kiểm Thành viên + Đơn giá bằng tài khoản
  thật Admin, Leader A, Leader B, Leader không cặp. Admin thêm lẻ / cả nhóm / sửa giá + Leader quản lý / gỡ có xác nhận, dự án Đã xong và
  Hết hạn chỉ xem; đủ 12 ca 60.2; lỗi thật `821` `809` `808` (DB không đổi sau lỗi); giá trên màn khớp `wage/paging`. Mỗi thao tác ghi đối
  chiếu DB + `core.AuditLog`. Đạt hết.
- Lưu ý: Ô nhóm "Không chọn" dùng giá trị giả `0` vì `p-select` coi option có value `null` là chưa chọn. Id nhóm thật là số dương nên
  không trùng; lúc gửi BE đổi lại thành `staffGroupIds: []`.
- Lưu ý: Ô chọn người tìm qua server (`onFilter` của `app-multi-select`): mỗi lần tìm thay `options`, nên phải ghép lại người đã chọn kèm nhãn
  đã nhớ, nếu không chip hiện GUID.

## Nhóm nhân viên

| Thứ | Chỗ |
|---|---|
| Route | `/sohoa/operation/staff-group?role=&ownerUserId=&keyword=`, `permissionGuard` [`MENU_OPERATION_STAFF_GROUP`, `FUNCTION_STAFF_GROUP_MANAGE`] |
| Màn | `features/operation/staff-group/staff-group-list.component.*` |
| Ô bảng | `staff-group-cells.ts`: tên + mô tả, chip vai trò (`getStaffGroupRoleChip`); thao tác ⋯ Sửa / Xoá nhóm khai trong màn |
| Dialog | `staff-group-form/` dùng chung Tạo / Sửa (có `group` = Sửa); Xoá dùng `ConfirmationService` ngay trong màn |
| Service / model | `services/staff-group.service.ts` (đủ 9 API), `models/staff-group.model.ts` |
| Hằng | `shared/constants/staff-group.constants.ts`; nhãn vai trò dùng `MEMBER_ROLE_LABELS` |

- Admin và Leader đều vào. Admin = `isSuperAdmin()` hoặc role `Admin`: thấy cột và ô lọc **Trưởng nhóm** (API `owners`). Leader
  không có hai thứ đó, chân bảng thêm "· Bạn chỉ thấy nhóm mình tạo". Không có `FUNCTION_STAFF_GROUP_MANAGE` → không gọi API, bảng
  trống "Bạn không có quyền quản lý nhóm", ẩn nút; có quyền mà không có nhóm → "Không có dữ liệu" (luôn chiếu `tableEmpty`).
- Giao diện ghi **"Trưởng nhóm"** thay "Chủ nhóm" của bảng CASE / BE (người dùng đổi 2026-11-23); field BE vẫn là `ownerUserId`.
- Lọc ghi lên URL bằng `replaceUrl` như mọi màn lọc (Back rời màn, không đọc lại lọc); `queryParamMap` đổi thì đọc lại và về trang 1. Chip `role`: `null` "Chưa có người", có dấu phẩy "Lệch vai trò".
- Dialog Sửa: nhóm đã có người thì khoá vai trò, kể cả lệch hoà; bỏ hết người mới chọn lại được (nhóm mở ra có bên đông hơn thì vai cũ giữ tới khi đóng).
  Nhóm lệch: vai trò = bên đông người hơn, hoà thì không chọn. Có bên đông hơn thì người khác vai có chip vàng "Đang là … — lệch vai trò";
  hoà thì mỗi người chip màu vai trò của mình (QA xanh lá, Nhập liệu xanh dương). Ô Thêm người khoá tới khi còn một vai trò (BE `804`).
- Lưu Sửa chỉ gửi phần đổi: `PUT {id}` → `DELETE {id}/members` → `POST {id}/members` (bỏ trước thêm sau). Bước giữa lỗi giữ dialog,
  lần sau chỉ gửi phần còn lại. `802` → lỗi tại ô Tên; `801` → toast, đóng, tải lại bảng.
- Lưu ý: HTTP 400 của `[ApiController]` bị `httpErrorInterceptor` báo câu chung. Bốn API ghi (`create`, `update`, `addMembers`,
  `removeMembers`) đặt `SKIP_ERROR_TOAST` để dialog tự báo "Dữ liệu gửi lên không hợp lệ"; gọi chúng phải tự xử lý `error`.
- Gợi ý người gửi `excludeStaffGroupId`, nên người đã lưu vừa bỏ trong dialog không hiện lại trong gợi ý tới khi Lưu.
- Đã kiểm ghi thật 2026-12-02 (Task 88, `ZZTEST88` đã xoá): 9 lần kiểm. `owners` trả 200 trên BE bản main (49A), lọc Trưởng nhóm ghi
  `ownerUserId` lên URL; Admin tạo / thêm người / bỏ người (vai trò khoá) / xoá có xác nhận, DB + audit đúng từng bước; Leader chỉ thấy
  nhóm mình, không gọi `owners`; Leader đụng nhóm người khác `801`; thêm QA vào nhóm Nhập liệu `804`. Đạt hết.

Đã kiểm 2026-12-13 (Task 147, DB demo): màn Thành viên và Nhóm nhân viên theo VH01 / VH02 / VH04: lỗi 806 / 808 / 802 / 804 / 805 / 818 hiện toast và giữ hộp thoại; dự án DONE chỉ xem; không quyền quản lý nhóm thì không gọi API nhóm.
Đã kiểm 2026-12-13 (Task 148, DB demo): chip Sửa nhóm đúng như trên, không có chip xám; nhóm hoà hai nút Vai trò khoá và bấm không đổi gì; Leader xoá nhóm để lại 1 dòng audit. Thành viên dự án thêm sai vai (đổi vai giữa chừng, hoặc theo nhóm) là toast "Bỏ qua n người" kèm lý do, không có 804 (804 chỉ ở Nhóm nhân viên). Sửa nhóm: PUT tên đã lưu rồi POST thêm người đã đổi vai trả 804. Bấm qua UI (Admin / Leader): toast vàng "Bỏ qua n người" khi sai vai, Thêm theo nhóm cho từng người đúng vai hệ thống hiện tại, toast 804 trong hộp Sửa (hộp giữ, bỏ người rồi Lưu không PUT tên lần 2), hộp xoá của Leader (Huỷ không request, xoá xong lùi trang), lỗi giữa chừng khi Sửa thành viên, số 4 tab theo từ khoá, chip giữ tên, URL cặp sai về cặp đầu, người vừa bỏ chưa Lưu không hiện lại. Chưa chạy: Huỷ ở lần lỗi vẫn tải lại bảng. M2-G28 (Thấp): nhóm mở ra có bên đông hơn thì bỏ hết người vẫn không đổi được vai trò. M2-G29 (Thấp): câu gợi ý của nhóm hoà còn vế "Chỉ gợi ý người cùng vai trò" dù ô Thêm người đang khoá.

> **Tiếp:** [11-man-nhap-xuat.md](11-man-nhap-xuat.md) — màn Nhập / Xuất dữ liệu (wizard import, xuất Excel chạy nền).
