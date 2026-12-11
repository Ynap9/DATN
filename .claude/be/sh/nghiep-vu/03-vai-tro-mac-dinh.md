# Vai trò và quyền mặc định

> **Phần 3/22** · trước: [02-phan-quyen.md](02-phan-quyen.md) · mục lục: [README.md](README.md)

## Vai trò mặc định

Hằng số trong `RoleConstants`; `SeedRole` tạo các vai trò còn thiếu khi khởi động (idempotent).

| Hằng | Tên trong DB | Tên hiển thị | Quyền khi khởi tạo |
|---|---|---|---|
| `ROLE_SUPER_ADMIN` | `SuperAdmin` | Super Administrator | Mọi quyền (bỏ qua kiểm quyền khi gọi API) |
| `ROLE_ADMIN` | `Admin` | Admin | Mọi quyền (`SeedRolePermission`) |
| `ROLE_LEADER` | `Leader` | Quản lý | 21 key Function (`SeedRolePermission`, [mục dưới](#quyền-do-seeder-cấp-task-57a)) |
| `ROLE_DATA` | `Data` | Nhân viên nhập liệu | 9 key Function (cùng mục) |
| `ROLE_QA` | `QA` | Nhân viên QA | 9 key Function (cùng mục) |
| `ROLE_USER` | `User` | Người dùng | Chưa có |

Một user không được giữ cùng lúc `Data` và `QA` (`RoleConstants.EXCLUSIVE_STAFF_ROLES`) — tạo / gán vai trò như vậy lỗi `109`
(từ Task 10, 2026-10-26; DB dev lúc đó không có user nào vi phạm). Các tổ hợp khác (`Data` + `Leader`…) vẫn được.

## Quyền do seeder cấp (Task 57A)

`SeedRolePermission.SeedDefaultPermissionRolesAsync` cấp bộ quyền mặc định cho `Leader`, `Data`, `QA` để DB mới (máy demo, máy chấm) dùng
được ngay, khỏi gán tay qua `PUT api/auth/role/permission`. `User` vẫn chưa có quyền nào.

| Key `Function.*` | Leader | Data | QA |
|---|:-:|:-:|:-:|
| `Project.View`, `DocumentType.View`, `DocumentField.View`, `Submission.View` | x | x | x |
| `Submission.ProgressStats`, `Submission.QaStats`, `Operation.Wage.View` | x | x | x |
| `Submission.Import`, `Submission.Export` | x | | |
| `Submission.Check` | x | x | |
| `Submission.Qa` | | | x |
| `StaffGroup.Manage`, `ProjectMember.Manage`, `Price.ManageActual`, `Assignment.Manage`, `Assignment.ViewAllSubmission`, `Core.BackgroundTask.View` ([36](36-tac-vu-nen.md#api)) | x | | |
| `Assignment.ViewOwn` | | x | x |
| `DigitalSignature.Template.View`, `DigitalSignature.SigningBatch.View / Create / Sign / Delete` ([10](10-lo-ky.md)) | x | | |

- Seed **từng vai trò** khi vai trò đó chưa có dòng `RolePermission` nào, **kể cả dòng xoá mềm** (khoá chính là `(RoleId, PermissionKey)`,
  thêm trùng dòng xoá mềm sẽ lỗi khoá). Đã có ≥ 1 dòng thì bỏ qua hẳn: DB dev đã gán tay không bị đổi, thiếu key nào phải gán tay.
- Chỉ liệt kê key `Function`, rồi qua `Role.AssignPermissions` như API gán quyền nên menu cha chỉ tự bật khi đủ **mọi** con: Leader có thêm
  `Menu.Operation.StaffGroup` và `Menu.DigitalSignature.SigningBatch` (menu Lô ký, Lịch sử lô ký), Data / QA không có key `Menu.*`. Key không có trong bảng `Permission` bị bỏ qua.
- Mỗi vai trò được seed ghi một `AuditLog` (`ACTION_SEED_ROLE_PERMISSION`, "Khởi tạo quyền mặc định cho vai trò <Tên>").
- Leader **không** có: `Project.Accept / Create / Update / Delete / Deadline`, `Submission.Delete / AssignQa / Qa`, `Price.ManageCompany`,
  `BonusPool.View`, `DigitalSignature.Template.Create / Update / Delete` (mẫu dùng chung, Admin quản lý; Leader chọn được mẫu khi tạo lô nhưng không có menu Mẫu chữ ký), `DigitalSignature.Verify`, mọi key `Menu.*` khác.
- Lưu ý: không được liệt kê key `Menu.*` trong bộ mặc định: `SyncChecked` tick key cha thì tick luôn **mọi** key con (ví dụ `Menu.DigitalSignature` sẽ kéo theo `Verify` và quyền sửa / xoá mẫu).
- Quyền ký số cho Leader thêm 2026-12-03: DB đang có dòng quyền của Leader thì seeder bỏ qua, Admin gán tay 5 key trên một lần. Quyền chỉ mở cửa API; phạm vi vẫn do service (Task 30, 36, 40).

`Function.Construction.Project.Accept` (nghiệm thu dự án, Task 23) chỉ Admin có qua seeder. Gán thêm cho Leader thì Leader bắt
đầu / hoàn tất được khi **đủ** điều kiện và chỉ ở dự án mình đang là Leader (`337`); cho vào khi chưa đủ và trả dự án về đang triển khai vẫn
chỉ Admin / SuperAdmin (`400`, [22](22-nghiem-thu-du-an.md)).

`Function.Construction.Submission.ProgressStats` (tiến độ theo ngày, Task 46A): từ Task 57A seeder cấp cho Leader / Data / QA nên DB mới vào được
màn Báo cáo tiến độ (Task 46). DB dev đã bổ sung ngày 2026-11-26 (Task 57A, bước bù key thiếu bằng SQL cho Leader id 2, Data id 3, QA id 4; seeder bỏ qua vì đã có quyền) ([17](17-thong-ke-qa.md#tiến-độ-theo-ngày--progress-statsdaily-task-46a)).

`Function.Construction.Project.View` gán cho Leader id 2, Data id 3, QA id 4 bằng `PUT api/auth/role/permission` trên DB dev ngày
2026-11-13 (Task 29): paging dự án giờ lọc theo thành viên nên mọi vai trò cần quyền này ([25](25-xoa-du-an-danh-sach-cap.md)); DB mới do seeder cấp.
Từ Task 30, Leader / Data / QA chỉ thấy dự án mình được phân ở **mọi** API cần quyền này (danh sách, dropdown, chi tiết, nghiệm thu; ngoài
phạm vi `303`), Data / QA không thấy link Google Sheet ([07](07-du-an.md#phạm-vi-xem--task-30)).

`Function.Construction.DocumentType.View` gán cho Leader id 2, Data id 3, QA id 4 cùng cách trên ngày 2026-11-14 (Task 36), để lọc
metadata ở màn Dự án. Năm API đọc loại văn bản lọc theo dự án được phân ([05](05-loai-van-ban.md#phạm-vi-xem--task-36)); menu / màn
Metadata hiện cho ba vai trò này nhưng chỉ đọc; DB mới do seeder cấp.

### Quyền Operation mặc định (seeder cấp từ Task 57A)

| Key | Admin | Leader | Data | QA |
|---|:-:|:-:|:-:|:-:|
| `Menu.Operation.StaffGroup` + `StaffGroup.Manage` | x | x | | |
| `ProjectMember.Manage`, `Price.ManageActual` | x | x | | |
| `Price.ManageCompany`, `BonusPool.View`, `Dashboard.View` ([39](39-trang-chu-theo-vai.md)), các menu `Menu.Operation`, `.ProjectMember`, `.Assignment` | x | | | |
| `Assignment.Manage`, `Assignment.ViewAllSubmission` | x | x | | |
| `Assignment.ViewOwn` | x | | x | x |
| `Wage.View` (thống kê tiền công, Task 12) | x | x | x | x |

Trước Task 57A đã gán tay trên DB dev ngày 2026-10-26 (Leader id 2, Data id 3, trước đó chưa có quyền nào); QA id 4 gán `ViewOwn` ngày 2026-11-12. `Wage.View` gán cho Leader id 2, Data id 3, QA id 4 bằng `PUT api/auth/role/permission` ngày 2026-11-13 (spec 12.2, Task 12). Admin tự có **mọi** key qua `SeedRolePermission`, kể cả `ViewOwn` — vô hại vì Admin không giữ phiếu.

Bẫy: tick một menu là `SyncChecked` cấp **mọi** con của nó. Tick `Menu.Operation.ProjectMember` cho Leader là Leader có luôn
`Price.ManageCompany`; tick `Menu.Operation.Assignment` là có `BonusPool.View`. Chỉ tick key `Function` (menu tự bật khi đủ mọi con).
Leader vì vậy không có key hai menu này — FE phải hiện menu khi có **bất kỳ** key con, đừng đòi key `Menu.*`. Từ Task 13 QA xem đợt QA
của mình ở `my-assignment` ([23](23-chia-phieu.md)) nên **cần** `ViewOwn` (thiếu thì QA nhận `403`; seeder đã cấp). Leader vẫn bị chặn ở service nếu không phải `ProjectMember`
vai trò `Leader` của đúng (dự án, loại văn bản) — quyền chỉ mở cửa API.

## Tài khoản khởi tạo

`SeedUser` tạo khi chưa có:

- Vai trò `SuperAdmin`;
- tài khoản `admin` (email `admin@example.com`), gán vai trò `SuperAdmin`.

Lưu ý: **Mật khẩu của `admin` được ghi cứng trong `SeedUser`** (`"123456Aa@"`). Seeder chỉ tạo user khi chưa có, nên đổi
mật khẩu qua API không ảnh hưởng tới seed; nhưng mật khẩu mặc định vẫn nằm trong source. Trên môi trường thật phải đổi
ngay sau khi triển khai. Đừng xoá dòng tạo user để "sạch code" — seeder sẽ không có tài khoản quản trị nào để đăng nhập.

## Tạo vai trò

- Id do **client gửi lên** (`CreateRoleDto.Id`), không tự sinh. Hệ thống chỉ kiểm tra Id đã tồn tại chưa (`EnsureNotExists`) → lỗi `409`.
- Tên vai trò **không được kiểm trùng**. Hai vai trò khác Id có thể cùng tên, và `GetRoleNames` trả về cả hai.
- `Role.Create` luôn gán `IsSystem = 1`, nên cờ này không phân biệt được vai trò hệ thống và vai trò người dùng tạo.

Lưu ý: Hai điểm trên là hệ quả của thiết kế hiện tại. Sửa (kiểm trùng tên, sinh Id tự động) là thay đổi schema hoặc
contract với FE — hỏi trước.

## Sửa vai trò

Chỉ đổi `Name` và `Description`. Quyền của vai trò đổi qua API riêng `PUT api/auth/role/permission`.

## Gán quyền cho vai trò

`PUT api/auth/role/permission` nhận cây `UpdateRolePermissionDto`:

1. Lấy các node có `IsChecked`, khử trùng lặp.
2. Lấy toàn bộ quyền đang hoạt động, chạy `Role.AssignPermissions` (qua `PermissionDomainService`) để ra tập key cuối.
3. Trong transaction: xoá hết `RolePermission` cũ của vai trò, thêm tập mới, ghi audit với danh sách key cũ và mới.

Xem luật chọn key tại [02-phan-quyen.md](02-phan-quyen.md#luật-chọn-quyền-cho-vai-trò).

## Xoá vai trò

- Xoá mềm: `Role.Delete` đặt `Deleted = true`. Global query filter ẩn vai trò khỏi mọi truy vấn, kể cả `GetRoleNames`,
  nên user đang giữ vai trò đó **mất vai trò ngay** mà không cần xoá `UserRole`.
- Không kiểm tra vai trò còn đang gán cho user nào, và không chặn xoá vai trò `SuperAdmin`.

Lưu ý: Xoá `SuperAdmin` bằng API là có thể làm mất toàn bộ quyền quản trị, và không có đường lấy lại ngoài sửa DB tay.
Đây là chỗ nên thêm kiểm tra trong `RoleDomainService` trước khi mở API này rộng hơn.

## Đọc cây quyền của vai trò

`GET api/auth/role/{id}/tree` trả toàn bộ cây quyền đang hoạt động, mỗi node có `IsChecked` theo quyền hiện tại của vai trò.
FE dùng cây này để render form gán quyền; `Key` của node là giá trị gửi lại khi lưu.

> **Tiếp:** [04-nhat-ky-he-thong.md](04-nhat-ky-he-thong.md) — nhật ký các thao tác trên.
