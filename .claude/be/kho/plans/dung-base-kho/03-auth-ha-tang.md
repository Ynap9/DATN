# Auth, phân quyền và hạ tầng kho.be

> **Phần 3/4** · trước: [02-chep-tu-sh.md](02-chep-tu-sh.md) · mục lục: [README.md](README.md)

## OpenIddict

- Endpoint như sh.be: `connect/token`, `/connect/authorize`, `/connect/logout`. Grant password + refresh cho `client-web`; code + PKCE để sẵn;
  không client credentials (chốt 11/12: bỏ `sh-thi-cong` và nút "Nộp vào kho", kho tự import gói SIP).
- Khoá đối xứng `AuthServer:SecretKey` riêng của kho. Giữ `DisableAccessTokenEncryption` như sh.be để JwtBearer đọc được.
- `SetIssuer(AuthServer:Authority)` và JwtBearer `ValidateIssuer = true` (sh.be đang `false` ở `Program.cs` dòng 310): khoá riêng đã chặn token
  sh.be, kiểm issuer là lớp chặn thêm, rẻ.
- Access token 30 phút, refresh 14 ngày (khớp cookie). `DisableTransportSecurityRequirement` chỉ bật khi Development.

## Cookie và CORS

- `kho_access_token` (path `/`), `kho_refresh_token` (path `/connect`), HttpOnly, `SameSite=Strict`.
- Đổi tên vì cookie localhost không tách theo cổng: chạy admin (4200) và kho (4300) cùng lúc mà trùng tên thì đăng xuất lẫn nhau.
- CORS hai policy như sh.be (API, SignalR), nguồn đọc từ `AllowedOrigins` của kho (code: không dùng `AllowedHosts`, xem README "Code khác plan"); dev `http://localhost:4300`.

## Thu hồi token

Theo e.huce (SMS Marketing không thu hồi, JwtBearer chỉ kiểm hạn):

- Middleware kiểm thu hồi, mẫu `e.huce\src\BE\Library\CR.IdentityServerBase\Middlewares\CheckAuthorizationTokenMiddleware.cs`, đặt sau
  `UseAuthentication`: đọc claim `oi_au_id`, có token nào của authorization đó `Revoked` thì trả 401 dạng `ApiResponse`.
- Service thu hồi theo mẫu `ManagerTokenService` của e.huce: đăng xuất → thu hồi authorization + token của phiên; khoá / xoá / đổi mật khẩu /
  đổi vai trò → thu hồi mọi authorization của user (theo subject) và `UpdateSecurityStampAsync`.
- Không thêm bảng, không cache. Đánh đổi: mỗi request có quyền thêm một truy vấn bảng token theo `AuthorizationId`; kho ít người dùng nên chấp nhận.

Lưu ý: middleware chỉ chặn được khi token mang `oi_au_id`, tức token phát qua luồng có authorization lưu DB. Kiểm luồng password của
`AuthorizationController` có tạo authorization trước khi dựa vào middleware; nếu không thì phải tạo (như e.huce) rồi mới coi là xong.

## Vai trò và cây quyền

- Seed: `SuperAdmin` (Quản trị hệ thống, bỏ qua kiểm quyền như sh.be) và `KhoAdmin` (Quản trị kho: người dùng, vai trò, danh mục).
- Vai trò nghiệp vụ theo TT05 (seed từ đợt nền kho): Viên chức lưu trữ, Viên chức phục vụ độc giả, Lãnh đạo lưu trữ lịch sử, Cơ quan nộp,
  Độc giả, Cơ quan quản lý nhà nước về lưu trữ. Quyền mặc định xem [../../architecture/04-api-auth.md](../../architecture/04-api-auth.md#quyền).
- Tài khoản khởi tạo đọc `Seed:Admin:UserName / Email / Password` từ user-secrets, thiếu thì seeder báo lỗi rõ ràng.

```text
Menu.Auth
  Menu.Auth.User        → Function.Auth.User.View / Create / Update / Delete
  Menu.Auth.Role        → Function.Auth.Role.View / Create / Update / Delete / AssignPermission
  Menu.Auth.Permission  → Function.Auth.Permission.View
Menu.Core
  Menu.Core.AuditLog    → Function.Core.AuditLog.View, Function.Core.BackgroundTask.View
Menu.ThuNop, Menu.BaoQuan, Menu.SuDung, Menu.Huy, Menu.DanhMuc   (chỉ khai menu, Function thêm khi làm module)
```

Key Auth / Core giữ y chuỗi sh.be để chép màn `role-permission` và `permission.constants.ts` của FE không phải đổi.

## DB, migration, cấu hình

- DB `KHO_DB` trên SQL Server dev sẵn có (`127.0.0.1,14330`). Migration ở `kho.be.infrastructure.data\Migrations`; khởi động gọi
  `Database.MigrateAsync()` trước seeder (không dùng `EnsureCreatedAsync` như `AuthWorker` sh.be: trộn hai cách thì lần migrate sau lỗi trùng bảng).

```bash
dotnet ef migrations add InitialCreate --project kho.be/kho.be.infrastructure.data --startup-project kho.be/kho.be.api
dotnet ef database update --project kho.be/kho.be.infrastructure.data --startup-project kho.be/kho.be.api
```

| Khoá | Ở đâu |
|---|---|
| `ConnectionStrings:KHO_DB`, `AuthServer:SecretKey`, `Seed:Admin:*`, `Email:Smtp:Password`, `S3:ACCESS_KEY`, `S3:SECRET_KEY` | user-secrets |
| `AllowedOrigins`, `AuthServer:Authority` (`http://localhost:5275`), `AuthServer:AppUrl` (`http://localhost:4300`), `S3:S3_URL`, `S3:S3_BUCKET` (`kho`), `BackgroundJob:*`, `ApiVersion:*`, `DataProtection:KeysPath` | appsettings.json (chuỗi kết nối để rỗng) |

## Hangfire, SignalR, cổng, MinIO

- Hangfire lưu trong `KHO_DB` schema `hangfire`; dashboard chỉ mở ở Development. Hub `/hubs/notification`.
- Cổng API http 5275 / https 7093; FE dev 4300. MinIO một bucket `kho`, prefix `sip/`, `aip/`, `dip/`, `backup/`.
- `kho.be\docker-compose.yml` dev chỉ cần khi chạy MinIO riêng; không có Redis.

Bẫy: trỏ Hangfire của kho vào DB của sh.be thì hai server nhận job của nhau (cùng queue `default`) và gọi handler không tồn tại. Luôn DB riêng.

> **Tiếp:** [04-cac-buoc.md](04-cac-buoc.md) — các bước thi công, rủi ro và điểm mở.
