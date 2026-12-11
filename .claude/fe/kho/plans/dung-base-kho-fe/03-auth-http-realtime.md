# Auth, http, realtime

> **Phần 3/8** · trước: [02-dung-lai-chep-lib.md](02-dung-lai-chep-lib.md) · mục lục: [README.md](README.md)

## Environment

Giữ tên trường như admin, thêm `authClientSecret`, bỏ `pluginUrl`:

```typescript
export const environment: IEnvironment = {
    production: false,                     // prod: true (đúng chiều, không theo admin)
    baseUrl: 'http://localhost:5275',      // launchSettings.json:11 của kho.be.api; prod là địa chỉ tuyệt đối của API
    authGrantType: 'password',
    authClientId: 'client-web',            // WebSessionConstants.WEB_CLIENT_ID
    authClientSecret: '<giá trị client-web>', // commit thẳng, trùng AuthServer:ClientSecret trong appsettings.json của kho.be
    authScope: 'openid offline_access',    // offline_access bắt buộc để có refresh + authorization
    appUrl: 'http://localhost:4300',
};
```

Chốt 2026-12-11: `client_secret` commit thẳng ở FE và ở `kho.be.api/appsettings.json` (`AuthServer:ClientSecret`), hai nơi cùng giá trị; người dùng
chấp nhận lộ trên repo public. Bước BE đi kèm ở [06](06-dot-a-cac-buoc.md) A0.

## Đăng nhập, refresh, đăng xuất (chỉ cookie)

| Việc | Admin hiện tại | Kho |
|---|---|---|
| Login | `auth.service.ts:21-27` gửi `username`, `password`, `grant_type`, `client_id`, `scope` | Thêm `client_secret` |
| Refresh | `:47-50` `grant_type=refresh_token`, `client_id`; refresh token lấy từ cookie (`WebSessionCookies.cs` đọc cookie khi body thiếu) | Thêm `client_secret`: client confidential nên OpenIddict đòi secret ở mọi grant |
| Logout | `:93-100` `POST connect/logout` `withCredentials`, xoá storage | Giữ |
| Token trong body | Bỏ qua | Bỏ qua, không lưu (kho.be vẫn trả token trong body và đặt cookie) |

Chốt 2026-12-11 (người dùng đổi lại, bỏ Bearer dự phòng): FE kho **chỉ dùng cookie HttpOnly** như admin; không lưu token từ body, không có cờ
chế độ token, interceptor không gắn header `Authorization`, SignalR không dùng `accessTokenFactory`.

## Interceptor, guard

- Thứ tự như `app.config.ts:22`: `baseUrlInterceptor` → `httpErrorInterceptor` → `authInterceptor`.
- `authInterceptor` (`auth.interceptor.ts:11`) chỉ xử lý URL bắt đầu `${baseUrl}/api/`; 401 thì refresh một lần, lỗi thì logout. Kho trả 401 khi
  phiên bị thu hồi (đổi mật khẩu, xoá, đổi vai trò) nên luồng này tự đưa người dùng về đăng nhập.
- `authGuard` gọi `GET auth/user/me` (`ViewMeDto` có `roles[].permissions[].key` như admin); `isAdmin()` dùng `KhoAdmin`.

## Cookie, CORS và bẫy triển khai

- Cookie `kho_access_token` (path `/`), `kho_refresh_token` (path `/connect`), HttpOnly, `SameSite=Strict`, `Secure = request.IsHttps` (`WebSessionCookies.cs:75`).
- FE gọi thẳng API nên `AllowedOrigins` phải có địa chỉ FE (`appsettings.json:9`, dev `http://localhost:4300`; `Program.cs:83-103`).

| Bố trí | Cookie Strict |
|---|---|
| Dev `localhost:4300` → `localhost:5275`; cùng IP khác cổng, cùng scheme | Đi được |
| `kho.<miền>` → `api-kho.<miền>` (cùng tên miền gốc) | Đi được |
| Khác tên miền gốc, hoặc FE `https` gọi API `http` | Không đi: quyết khi triển khai (vd đặt FE / API cùng site, hoặc đổi BE sang `SameSite=None; Secure`) |

- Bẫy: TLS kết thúc ở reverse proxy thì `request.IsHttps` là `false`, cookie mất cờ `Secure`; kho.be cần `UseForwardedHeaders` khi đó (chưa có).
- Bẫy: mở FE bằng IP LAN hoặc `127.0.0.1:4300` thì origin khác `localhost:4300`, CORS chặn; thêm origin đó vào `AllowedOrigins` nếu cần.

## Realtime và chuông

`RealtimeService` chép, hub `baseUrl + '/hubs/notification'` `withCredentials` (`Program.cs:399` map hub); `NotificationStore` nghe `NotificationCreated` /
`NotificationRead`; màn tác vụ nền nghe `BackgroundTaskUpdated`; bấm thông báo tác vụ nền mở dialog chi tiết.

> **Tiếp:** [04-man-va-menu.md](04-man-va-menu.md) — route, menu, các màn tối thiểu.
