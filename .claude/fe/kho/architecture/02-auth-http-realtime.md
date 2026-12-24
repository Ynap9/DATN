# Auth, http, realtime

> **Phần 2/7** · trước: [01-workspace.md](01-workspace.md) · mục lục: [README.md](README.md)

## Đăng nhập chỉ cookie

| Việc | Code |
|---|---|
| Đăng nhập | `AuthService.login`: `POST /connect/token` grant `password`, `client_id`, `client_secret`, `scope`, `withCredentials`; token chỉ về qua cookie, body không có token |
| Refresh | `refreshAccessToken`: grant `refresh_token` + `client_id` + `client_secret`; refresh token đi bằng cookie `kho_refresh_token` (path `/connect`); các 401 cùng lúc dùng chung một lượt refresh |
| Đăng xuất | `POST /connect/logout` rồi xoá storage, `SharedService.clearAll()`, về `auth/login` |
| Cookie | `kho_access_token` (path `/`), `kho_refresh_token`, HttpOnly, `SameSite=Strict`; tên riêng nên chạy sohoa 4200 cùng lúc không đăng xuất lẫn nhau |

Client `client-web` là confidential nên mọi grant phải kèm `client_secret`; thiếu là `invalid_client` (401). Không có luồng code / PKCE,
không khoá tài khoản. Menu tài khoản ở chân thanh bên có Thông tin cá nhân (`PUT auth/user`, họ tên + email) và Đổi mật khẩu
(`PUT auth/user/change-password`); đổi xong kho.be thu hồi mọi phiên nên FE đăng xuất về màn đăng nhập.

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
- `NotificationActionService` (chung cho popover chuông và trang Thông báo) mở đích theo `type` + `refId`: chờ xử lý trùng → màn so trùng;
  Xem xét hủy / dựng AIP lỗi → chi tiết hồ sơ; đợt kiểm có lỗi → màn đợt kiểm; đề xuất công bố → màn Công bố; thu nộp đủ gói chờ tiếp nhận / bị trả về
  xử lý tiếp → màn Tiếp nhận; trình phê duyệt → màn Phê duyệt; sao lưu không đạt / lỗi → chi tiết lượt sao lưu; chữ ký cần xử lý → màn Kiểm chữ ký định kỳ; đề nghị hủy chờ thẩm định → chi tiết đề nghị; nhắc hạn nộp → danh sách Đăng ký nộp; tin gộp cơ quan đến hạn → Nguồn nộp đến hạn; tin thu nộp khác (đăng ký gửi / trả lại / đồng ý / từ chối, gói đã kiểm, đã tiếp nhận, đã phê duyệt) → chi tiết đăng ký nộp,
  `refId` là id đăng ký. Không khớp đích mà có `backgroundTaskId` (BE chỉ gắn ở dòng của quản trị) thì "Xem chi tiết" mở dialog tác vụ;
  còn lại không có link. Loại tin mới có đích thì thêm hằng ở `NOTIFICATION_TYPE` và một nhánh ở `refUrl`.

> **Tiếp:** [03-man-va-ban-chep.md](03-man-va-ban-chep.md) — route, menu, màn và phần chép từ sohoa.
