# Người dùng (Auth)

> **Phần 1/22** · mục lục: [README.md](README.md)

Quản lý tài khoản đăng nhập. Logic nằm ở `UserService` (applications) và `UserDomainService` (domain); ghi xuống
DB qua `UserRepository` (dùng `UserManager<AppUser>`).

## Các chức năng

| Nghiệp vụ | Endpoint | Quyền yêu cầu | Ghi chú |
|---|---|---|---|
| Danh sách có phân trang | `GET api/auth/user/paging` | `Menu.Auth` | Qua `IUserQuery`, trả DTO; ẩn tài khoản đã xoá |
| Xem thông tin của tôi | `GET api/auth/user/me` | đăng nhập | Lấy theo user trong token |
| Tạo người dùng | `POST api/auth/user` | `Menu.Auth` | Gán vai trò và gửi mail thông tin đăng nhập |
| Sửa hồ sơ | `PUT api/auth/user` | `Menu.Auth` | Chỉ sửa **chính người đang đăng nhập**; không nhận `Id` |
| Xoá người dùng | `DELETE api/auth/user/{userid}` | `Menu.Auth` | Xoá mềm tài khoản + `UserRole`, tự gỡ khỏi mọi dự án và nhóm nhân viên ([dưới](#xoá-người-dùng--xoá-mềm)) |
| Đổi mật khẩu | `PUT api/auth/user/change-password` | đăng nhập | Chỉ đổi cho chính mình |
| Gán vai trò | `PUT api/auth/user/role` | `Menu.Auth` | Thay **toàn bộ** vai trò của một user; tự gỡ dòng thành viên mất vai trò |

## Tạo người dùng

1. Mật khẩu: nếu `IsRandomPassword` thì sinh chuỗi 8 ký tự bằng `CryptoUtils`; nếu không thì kiểm mật khẩu và xác nhận khớp nhau.
2. Tên đăng nhập và email phải chưa tồn tại → nếu trùng thì lỗi `409`. Trùng tài khoản đã xoá cũng `409` với câu "Tên đăng nhập thuộc
   tài khoản đã xoá" / "Email thuộc tài khoản đã xoá": không dùng lại, không có chức năng khôi phục (sửa hồ sơ cùng luật).
3. Danh sách vai trò được khử trùng lặp. **Phải có ít nhất một vai trò**, và mọi Id phải là vai trò còn hoạt động; thiếu thì lỗi `105`.
   Không được vừa `Data` vừa `QA` (`RoleConstants.EXCLUSIVE_STAFF_ROLES`, `RoleDomainService.EnsureCompatibleAsync`) → lỗi `109`; `Data` + `Leader` vẫn được.
4. Trong transaction: tạo user → gán vai trò → ghi audit → gửi mail → commit. Lỗi ở bất kỳ bước nào thì rollback.

## Sửa hồ sơ

- Chỉ các trường không rỗng mới được cập nhật; trường rỗng giữ nguyên giá trị cũ.
- Tên đăng nhập hoặc email mới không được trùng với user **khác** (so sánh với giá trị hiện tại trước).
- Audit lưu cả giá trị cũ và mới.

## Đổi mật khẩu

1. Mật khẩu mới phải hợp lệ và khớp xác nhận.
2. Mật khẩu hiện tại phải đúng → lỗi `101` nếu sai.
3. Mật khẩu mới phải khác mật khẩu hiện tại → lỗi `400`.
4. Đổi qua `UserManager`, nên `SecurityStamp` đổi theo (refresh token cũ bị chặn); sau đó `RevokeUserTokensAsync` thu hồi mọi access token cấp trước, kể cả phiên đang đổi ([40](40-thu-hoi-token.md)).

## Gán vai trò

- Xoá toàn bộ `UserRole` cũ của user rồi thêm danh sách mới (đã khử trùng lặp) trong một transaction.
- Cùng hai kiểm tra như lúc tạo: vai trò phải tồn tại (`105`), không vừa `Data` vừa `QA` (`109`). Nhóm nhân viên dựa vào luật này
  để suy vai trò nhóm ([19-nhom-nhan-vien.md](19-nhom-nhan-vien.md)).
- Audit ghi `RoleIds` trước và sau khi đổi.
- Sau commit, `RevokeUserTokensAsync` thu hồi access token cấp trước. Không đổi security stamp nên refresh vẫn được và lấy token mang vai trò mới ([40](40-thu-hoi-token.md)).
- Cùng transaction, gỡ dòng thành viên có `Role` không còn trong danh sách mới ở dự án còn mở (`ProjectConst.MEMBER_OPEN_STATUSES` = Đang triển khai /
  Đang nghiệm thu); dự án Đã xong / Hết hạn giữ dòng. Gỡ như nút Gỡ, sau commit báo `MEMBER_REMOVED` từng cặp ([21](21-thanh-vien-du-an.md#tự-gỡ-khi-xoá-người-dùng--đổi-vai-trò)).
- Quy trình này không làm gì với quyền trực tiếp; quyền của user luôn suy ra từ vai trò (xem [02-phan-quyen.md](02-phan-quyen.md)).

## Xoá người dùng — xoá mềm

`AppUser` có `Deleted`, `DeletedDate`, `DeletedBy` (migration `Add_User_Deleted`) và **không** có query filter: tiền công, lịch sử, nhật ký,
biên bản, thông báo, tác vụ nền, mẫu ký vẫn tra ra tên người đã xoá. `Delete` trong một transaction: `AppUser.Delete` + đổi security stamp
(`UserRepository.UpdateSecurityStampAsync`, `UserManager` lưu luôn cờ) → xoá mềm `UserRole` → gỡ mọi dòng thành viên chưa gỡ, **kể cả dự án
Đã xong / Hết hạn** ([21](21-thanh-vien-du-an.md#tự-gỡ-khi-xoá-người-dùng--đổi-vai-trò)) → rút khỏi mọi nhóm nhân viên (xoá cứng) → audit → commit.
Sau commit, `RevokeUserTokensAsync` thu hồi mọi access token đang còn hạn của user ([40](40-thu-hoi-token.md)). Không gửi thông báo. Tài khoản đã xoá: Sửa / Xoá / Đổi vai trò / Đổi mật khẩu → `103` (`UserDomainService.EnsureUserExistsAsync`), không thêm được
vào dự án (`GetUserRoleNamesAsync` coi như không tồn tại). Ứng viên, mail theo vai trò, Admin nhận thông báo, nhóm nhân viên đi qua `UserRole`
(đã xoá mềm) nên tự loại.

## Đăng nhập lấy token

Đi qua `POST /connect/token` (`AuthorizationController.Exchange`), grant `password`:

1. Tìm user theo tên đăng nhập. Không có **hoặc đã xoá** → ghi audit "Đăng nhập thất bại" (không có `UserId`) và trả `404` "Tài khoản không tồn tại".
   Grant `authorization_code` và `refresh_token` (cả refresh qua cookie web) cũng coi tài khoản đã xoá như không tồn tại.
2. Sai mật khẩu → ghi audit "Đăng nhập thất bại" có `UserId`, trả `101`.
3. Đúng → token có claim `sub` = Id, `name` = họ tên, `username`, `SecurityStamp`, và một claim `role` cho mỗi vai trò còn hoạt động.
4. Ghi audit "Đăng nhập" thành công.

Các grant khác (`refresh_token`, `client_credentials`, `authorization_code`) và cấu hình OpenIddict: xem [../architecture/01-api.md](../architecture/01-api.md).

## Giới hạn hiện tại

Lưu ý: **Không chặn xoá chính mình, cũng không chặn xoá SuperAdmin cuối cùng.** `UserService.Delete` không kiểm tra
người gọi hay vai trò của user bị xoá, nên một admin có thể tự khoá mình khỏi hệ thống. Cách tránh: thêm kiểm tra vào
domain (`UserDomainService`), đừng chỉ chặn ở FE.

Lưu ý: **Không có API sửa hồ sơ người khác.** `UpdateUserDto` không có `Id`; `Update` luôn lấy user từ token. Muốn admin sửa
user khác phải thêm endpoint có `Id` và đổi DTO — đổi DTO là đổi contract với FE, hỏi trước.

Lưu ý: **Mật khẩu được gửi qua email dạng rõ.** `SendAccountCreatedAsync` nhận mật khẩu gốc để đưa vào mail. Đây là hành vi
hiện tại, không phải lỗi cú pháp; đừng "sửa" bằng cách bỏ mail mà không hỏi lại luồng cấp tài khoản.

Lưu ý: **Thông báo đăng nhập tiết lộ tên đăng nhập có tồn tại hay không.** Trả `404` riêng cho tên sai và `101` cho mật khẩu sai
cho phép đoán tên hợp lệ. Đổi mã lỗi là đổi contract FE; hỏi trước.

Lưu ý: **Chưa thấy cơ chế khoá tài khoản khi sai mật khẩu nhiều lần.** `Exchange` không đếm lần sai, và `Program.cs` không
có cấu hình lockout (đã tìm, không thấy). Đây là ghi nhận từ đọc code, chưa kiểm thử tấn công thực tế.

Lưu ý: **Đừng đặt query filter cho `AppUser`.** Chỗ chọn người (danh sách, kiểm trùng, thêm vào dự án) phải tự loại `Deleted` hoặc đi qua `UserRole`;
filter chung sẽ làm mất tên người đã xoá ở tiền công, lịch sử, nhật ký. Tài khoản bị xoá hẳn trước Task 110 không khôi phục được
(đếm 2026-12-05: DB dev chung và demo không còn dòng thành viên, nhóm, văn bản đang giữ nào của tài khoản không còn).

Lưu ý: Mail gửi **trước** `CommitAsync` trong `Create` — xem bẫy đã ghi trong [../architecture/02-applications.md](../architecture/02-applications.md).

> **Tiếp:** [02-phan-quyen.md](02-phan-quyen.md) — cây quyền và luật kiểm quyền.
