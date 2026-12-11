# Plan API khoá / mở khoá tài khoản (kho.be)

> Trạng thái: **hoãn** (2026-12-11 người dùng dời lại vì nghiệp vụ chưa cần; khảo sát giữ để làm sau, chưa sửa code). Các chỗ ghi "chờ chốt Qn" chưa được làm cho tới khi người dùng trả lời mục Cần người dùng chốt.

## Hiện trạng có căn cứ

| Chỗ | Có gì |
|---|---|
| `AppUser.cs:8-19` | Kế thừa `IdentityUser` nên có sẵn `LockoutEnabled`, `LockoutEnd`, `SecurityStamp`; không cần cột mới |
| `AuthorizationController.cs:200-204` | Đăng nhập password: `IsLockedOutAsync` đúng thì ghi audit "đang bị khóa" và trả `ACCOUNT_LOCKED_MESSAGE` (`AuthServerConstants.cs:21`) |
| `AuthorizationController.cs:86-90, 250-253` | Refresh / code: so security stamp, rồi `FindActiveUserAsync` chặn tài khoản bị khoá |
| `UserService.cs:104` | `FindPaging` trả `IsLocked = LockoutEnd > now` (không xét `LockoutEnabled`, còn `IsLockedOutAsync` thì xét) |
| `UserService.cs:196-219` | Mẫu xoá: đổi stamp + audit, thu hồi `RevokeUserTokensAsync` sau khi lưu |
| `UserService.cs:222-244` | Mẫu đổi mật khẩu: một lời gọi `UserManager` lưu cả dòng audit, không transaction |
| `TokenRevocationService.cs:23-34` | Thu hồi mọi authorization + token theo subject, gọi sau khi lưu |
| `PermissionConstants.cs:47-50`, `SeedPermission.cs:18-22` | Có `Function.Auth.User.View/Create/Update/Delete`, chưa có key khoá |
| `SeedRolePermission.cs:13-15` | SuperAdmin và KhoAdmin tự nhận mọi quyền, kể cả key mới |
| `ErrorCodes.cs:3, 15-24` | Dải Auth 101–199, giữ số như sh.be; đang dùng tới 110 (sh.be dùng 109 cho xung đột vai trò) |
| `Program.cs:113` | `AddIdentityCore<AppUser>()` không đổi `Lockout`, nên user tạo qua `UserManager.CreateAsync` có `LockoutEnabled = true` (mặc định Identity) |

Dự án tham khảo:

- e.huce: `PUT users/change-status/{id}` (đảo trạng thái) với key riêng `UserButtonAccountManagerLock` (`UsersController.cs:182-185`), cờ `Status`
  ACTIVE / DEACTIVE (`UserStatus.cs`), mã `UserIsLock = 1011`; thân hàm `ChangeStatus` còn `NotImplementedException` (`UserService.cs:237-242`).
- SMS Marketing: không có khoá tài khoản (tìm `lock` / `status` trong `thongbao.be*` không ra). sh.be: chỉ hiển thị `IsLocked` (`UserQuery.cs:110`), không có API.

## Thiết kế

| Mục | Nội dung |
|---|---|
| Route | Đề xuất `PUT api/v1/auth/user/{userId}/lock` và `PUT api/v1/auth/user/{userId}/unlock` (chờ chốt Q1) |
| DTO | Đề xuất `LockUserDto { string? Reason }` chỉ ghi vào audit, không lưu cột (chờ chốt Q4); mở khoá không có body |
| Quyền | Đề xuất key mới `Function.Auth.User.Lock` con của `Menu.Auth.User` (chờ chốt Q2) |
| Luật chặn | Đề xuất: không tự khoá mình, không khoá tài khoản có vai trò SuperAdmin (chờ chốt Q3) |
| Thời hạn khoá | Đề xuất `LockoutEnd = DateTimeOffset.MaxValue`, khoá tới khi mở (chờ chốt Q5) |
| Đã khoá mà khoá lại | Chờ chốt Q6 (đề xuất trả thành công, không ghi gì) |
| Mã lỗi | `111` tự khoá mình, `112` tài khoản được bảo vệ, `113` lỗi lưu khi khoá / mở khoá; câu ở `ErrorMessages` (số chốt sau Q3 / Q6) |
| Audit | Hằng `ACTION_USER_LOCK = "Khóa người dùng"`, `ACTION_USER_UNLOCK = "Mở khóa người dùng"`, loại `ACTION_TYPE_UPDATE` |
| Migration | Không cần: dùng `LockoutEnabled`, `LockoutEnd`, `SecurityStamp` có sẵn |

Luồng `Lock(userId, dto)` (`async Task` vì `UserManager` chỉ có async):

1. `FindActiveUser(userId)` (`UserService.cs:276`): đã xoá mềm thì 103. Áp luật chặn theo Q3 (`getCurrentUserId()`, `_permissionService.GetRoleNames`).
2. Gán `user.LockoutEnabled = true`, `user.LockoutEnd = …` để `IsLockedOutAsync` và `IsLocked` của danh sách cùng ra một kết quả.
3. `AddAuditLog(ACTION_USER_LOCK, ACTION_TYPE_UPDATE, "Khóa người dùng {UserName}", cũ, mới)` (kèm lý do nếu Q4 chốt có).
4. `await _userManager.UpdateSecurityStampAsync(user)`: đổi stamp và lưu một lần cả thay đổi khoá lẫn dòng audit (như `UpdateAsync` ở `UserService.cs:186-187`).
   Một lần lưu nên **không mở transaction** (luật Transaction). Lỗi thì 113.
5. Sau khi lưu: `await _tokenRevocationService.RevokeUserTokensAsync(userId)`. Access token còn hạn bị middleware trả 401 ngay vì authorization
   đã `Revoked`; refresh token cũ hỏng vì stamp đổi và vì `FindActiveUserAsync` chặn tài khoản khoá.

Luồng `Unlock(userId)`: `FindActiveUser`; gán `LockoutEnd = null`; audit `ACTION_USER_UNLOCK`; `await _userManager.UpdateAsync(user)` (một lần lưu).
Không đổi stamp, không thu hồi: mọi phiên đã bị thu hồi lúc khoá, người dùng đăng nhập lại. Comment method một dòng theo luật chung, không số task.

## File sửa

| File | Việc |
|---|---|
| `kho.be.shared/Constants/Auth/PermissionConstants.cs` | Thêm `FUNCTION_USER_LOCK` (nếu Q2 chọn key mới) |
| `kho.be.infrastructure.data/Persistence/Seeder/SeedPermission.cs` | Thêm dòng key mới, mô tả "Khóa / mở khóa tài khoản người dùng" |
| `kho.be.shared/Constants/Core/AuditLogConstants.cs` | Hai hằng hành động |
| `kho.be.shared/HttpRequest/Error/ErrorCodes.cs`, `ErrorMessages.cs` | Mã 111–113 và câu |
| `kho.be.applications/Module/Auth/Dtos/User/LockUserDto.cs` | DTO mới (nếu Q4 chọn có lý do) |
| `kho.be.applications/Module/Auth/Interfaces/IUserService.cs`, `Implements/UserService.cs` | `Task Lock(string userId, LockUserDto dto)`, `Task Unlock(string userId)` |
| `kho.be.api/Controllers/Module/Auth/UserController.cs` | Hai action theo khuôn `try / OkException` |
| `.claude/be/kho/architecture/03-applications.md`, `04-api-auth.md` | Thêm khoá vào bảng `UserService` và mục Thu hồi token |

## Kiểm thử (Swagger / Yaak, tài khoản A = SuperAdmin seed, B = KhoAdmin, C = KhoAdmin thứ hai)

| Ca | Kỳ vọng |
|---|---|
| A khoá C | `Status = 1`; `paging` trả C `isLocked = true`; audit có dòng "Khóa người dùng" |
| C đang đăng nhập gọi `GET auth/user/me` sau khi bị khoá | 401 "Phiên đăng nhập đã bị thu hồi" |
| C refresh (`grant_type=refresh_token`) | `invalid_grant` |
| C đăng nhập lại | `invalid_grant` "Tài khoản đã bị khóa"; audit "đang bị khóa" |
| A mở khoá C, C đăng nhập | Được; `isLocked = false`; audit "Mở khóa người dùng" |
| A khoá chính mình / B khoá A | Theo Q3: 111 / 112 |
| Khoá user không tồn tại hoặc đã xoá | 103 |
| Không có quyền khoá | 403 từ `PermissionAttribute` |
| Khoá lại người đang khoá | Theo Q6 |

Chốt: `dotnet build kho.be/kho.be.api/kho.be.api.sln` 0 lỗi; `dotnet ef migrations has-pending-model-changes --project kho.be/kho.be.infrastructure.data
--startup-project kho.be/kho.be.api` phải "No changes"; khởi động API để seeder thêm key mới.

## Điểm cần chú ý

- Lưu ý: `UserService.Delete` (`UserService.cs:196`) hiện không chặn tự xoá mình hay xoá SuperAdmin seed; luật Q3 nên áp cả cho xoá (ngoài phạm vi plan này, chờ chốt Q3).
- Đổi route / key quyền / mã lỗi là nhóm phải hỏi theo skill `task-workflow`, nên chưa thi công trước khi có câu trả lời.

## Cần người dùng chốt

| # | Câu hỏi | Phương án (đầu là đề xuất) |
|---|---|---|
| Q1 | Route | (a) hai route `{userId}/lock`, `{userId}/unlock`: gọi lại không đảo ngược trạng thái; (b) một route `PUT user/lock` body `{ userId, isLocked }`; (c) đảo trạng thái như e.huce `change-status/{id}` |
| Q2 | Quyền | (a) key mới `Function.Auth.User.Lock` như e.huce tách nút khoá, sau này vai trò nghiệp vụ có thể sửa user mà không khoá được; (b) dùng `Function.Auth.User.Update` |
| Q3 | Luật chặn | (a) không tự khoá mình + không ai khoá SuperAdmin; (b) chỉ chặn tự khoá; (c) thêm: chỉ SuperAdmin khoá được KhoAdmin |
| Q4 | Lý do khoá | (a) tuỳ chọn, chỉ ghi audit, không migration; (b) không có lý do; (c) bắt buộc và lưu cột mới (cần migration) |
| Q5 | Thời hạn | (a) vĩnh viễn tới khi mở; (b) cho chọn ngày hết khoá |
| Q6 | Khoá người đang khoá / mở người không khoá | (a) trả thành công, không ghi audit; (b) trả lỗi 400 "Tài khoản đang bị khóa" |
