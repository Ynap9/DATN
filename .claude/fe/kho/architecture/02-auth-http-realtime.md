# Auth, http, realtime

> **Phần 2/3** · trước: [01-workspace.md](01-workspace.md) · mục lục: [README.md](README.md)

## Đăng nhập chỉ cookie

| Việc | Code |
|---|---|
| Đăng nhập | `AuthService.login`: `POST /connect/token` grant `password`, `client_id`, `client_secret`, `scope`, `withCredentials`; bỏ qua token trong body |
| Refresh | `refreshAccessToken`: grant `refresh_token` + `client_id` + `client_secret`; refresh token đi bằng cookie `kho_refresh_token` (path `/connect`); các 401 cùng lúc dùng chung một lượt refresh |
| Đăng xuất | `POST /connect/logout` rồi xoá storage, `SharedService.clearAll()`, về `auth/login` |
| Cookie | `kho_access_token` (path `/`), `kho_refresh_token`, HttpOnly, `SameSite=Strict`; tên riêng nên chạy sohoa 4200 cùng lúc không đăng xuất lẫn nhau |

Client `client-web` là confidential nên mọi grant phải kèm `client_secret`; thiếu là `invalid_client` (401). Không có luồng code / PKCE,
không màn đổi mật khẩu, không khoá tài khoản.

## Interceptor, guard

- Thứ tự `baseUrlInterceptor` → `httpErrorInterceptor` → `authInterceptor` (`app.config.ts`), giữ như sohoa.
- `authInterceptor` chỉ xử lý URL `${baseUrl}/api/`: gắn `withCredentials`; 401 thì refresh một lần rồi gọi lại, refresh lỗi thì logout.
  kho.be trả 401 khi phiên bị thu hồi (đổi mật khẩu, xoá, đổi vai trò) nên người dùng tự về đăng nhập.
- `authGuard` gọi `GET auth/user/me`, nạp vai trò + quyền vào `SharedService`; lỗi thì sang `auth/login?redirect_uri=…`.
- `permissionGuard` đọc `route.data.permissions` (có một là qua), SuperAdmin luôn qua, thiếu quyền sang `auth/access` (403).
- `SharedService.isAdmin()` = SuperAdmin hoặc `KhoAdmin` (`AuthConstants.ADMIN_ROLE`), khớp `PermissionTreeUtils.IsAdmin` của kho.be.

## Cookie và CORS khi triển khai

| Bố trí | Cookie `SameSite=Strict` |
|---|---|
| Dev `localhost:4300` → `localhost:5275` | Đi được (cùng site) |
| `kho.<miền>` → `api-kho.<miền>` | Đi được |
| Khác tên miền gốc, hoặc FE `https` gọi API `http` | Không đi: quyết lúc triển khai |

Bẫy: mở FE bằng IP LAN hoặc `127.0.0.1:4300` thì origin khác `http://localhost:4300`, CORS chặn; thêm origin đó vào `AllowedOrigins`.
Bẫy: TLS kết thúc ở reverse proxy thì `request.IsHttps` của kho.be là `false`, cookie mất cờ `Secure`; khi đó kho.be cần `UseForwardedHeaders`.

## Realtime và thông báo

- `RealtimeService`: một kết nối hub `baseUrl + /hubs/notification`, `withCredentials` (cookie), không `accessTokenFactory`; mở khi vào
  `AppLayout`, đóng khi rời. Sự kiện: `NotificationCreated`, `NotificationRead`, `BackgroundTaskUpdated` (khớp `SignalRConst`).
- `NotificationStore`: số chưa đọc + 20 tin mới nhất; REST là nguồn chính, nối lại thì nạp lại. Không toast khi có tin mới (đã có chuông và màn tiến độ).
- Loại tin chỉ `BACKGROUND_TASK_DONE` / `BACKGROUND_TASK_FAILED` (`NotificationConst`), gom một nhóm "Tác vụ nền".
- `NotificationActionService`: tin có `backgroundTaskId` (cả xong lẫn lỗi; BE chỉ gắn ở dòng của quản trị) có link "Xem chi tiết" mở dialog
  chi tiết tác vụ, ở cả popover chuông và trang Thông báo; tin không có id không có đích.
- DTO kho dùng `refType` / `refId` thay cho dự án / loại văn bản; FE chưa dùng hai trường này nên model không khai.

> **Tiếp:** [03-man-va-ban-chep.md](03-man-va-ban-chep.md) — route, menu, màn và phần chép từ sohoa.
