# Hạ tầng và cấu hình

> **Phần 5/6** · trước: [04-api-auth.md](04-api-auth.md) · tiếp: [06-conventions.md](06-conventions.md) · mục lục: [README.md](README.md)

## Cấu hình

| Khoá | Ở đâu |
|---|---|
| `ConnectionStrings:KHO_DB` (`127.0.0.1,14330`, catalog `KHO_DB`) | user-secrets |
| `AuthServer:SecretKey` (32 byte) | user-secrets |
| `AuthServer:ClientSecret` (trùng `authClientSecret` ở environment app `kho`) | appsettings.json (commit, chấp nhận lộ trên repo public) |
| `Seed:Admin:UserName / Email / Password` | user-secrets |
| `Email:Smtp:UserName / Password`, `Email:DefaultFromAddress`, `S3:S3_ACCESS_KEY / S3_SECRET_KEY` | user-secrets |
| `AllowedOrigins` (`http://localhost:4300`, tách `;`), `AuthServer:Authority / AppUrl`, `S3:S3_URL / S3_BUCKET`, `BackgroundJob:*` | appsettings.json |

`appsettings.json` để trống mọi bí mật trừ `AuthServer:ClientSecret` (nằm sẵn trong bundle JS của FE nên không giấu được).
Lưu ý: user-secrets đè `appsettings.json` khi chạy Development; máy nào còn khoá `AuthServer:ClientSecret` trong user-secrets mà khác giá trị commit thì FE đăng nhập lỗi `invalid_client`, xoá khoá đó. UserSecretsId của `kho.be.api` khác sh.be.

```bash
dotnet user-secrets list --project kho.be/kho.be.api
dotnet user-secrets set "Seed:Admin:Password" "<mat-khau>" --project kho.be/kho.be.api
```

Bẫy: đừng đặt nguồn CORS vào `AllowedHosts`. Khoá đó cũng là bộ lọc Host của ASP.NET Core, và giá trị dạng `http://localhost:4300`
khiến mọi request bị trả 400. Nguồn CORS đặt ở `AllowedOrigins`, còn `AllowedHosts` giữ `*`.

## Hangfire

- Lưu trong `KHO_DB`, schema `hangfire` (tự tạo khi khởi động). Server nghe queue `default` / `export` / `import` (import 1 worker).
- Dashboard `/hangfire` chỉ mở ở Development.
- Job định kỳ đăng ký trong `RecurringJobRegistrar`, lịch đọc từ `BackgroundJob:Jobs`.

Bẫy: không trỏ Hangfire của kho vào DB của sh.be. Hai server cùng nghe queue `default` sẽ nhận job của nhau và gọi handler không tồn tại.

## SignalR

Hub `/hubs/notification`, xác thực JwtBearer, policy CORS riêng. Sự kiện: `BackgroundTaskUpdated`, `NotificationCreated`,
`NotificationRead`, `Ping`. `ISignalRExternal.SendToUserAsync(userId, ...)` gửi theo `sub` của token.

## MinIO / S3

Bucket `kho`, thư mục `sip/`, `aip/`, `dip/`, `backup/` (`StorageConst`). Upload dùng `UseChunkEncoding = false` vì MinIO nằm sau
Cloudflare. Code không tự tạo bucket (sh.be cũng không tạo); chưa có bucket thì health báo `minio` Degraded.

## Mail

`MailExternal` gửi qua SMTP; mẫu `Mail/Templates/AccountCreated.html` là embedded resource. Thêm mẫu mới: file `.html` cạnh mẫu cũ,
lớp `XMailTemplate` đọc qua `MailTemplateLoader`, tên file khai ở `MailTemplateConstants`.

## Health

`/health` và `GET api/v1/core/system/health` (đệm 10 giây). DB lỗi thì Unhealthy (503); MinIO, Hangfire lỗi thì Degraded.
Không kiểm Redis, không kiểm AI.

## Log, Docker

- NLog ghi ra console và `${basedir}/Logs` (thư mục chạy, đã ignore). Không ghi vào thư mục mã nguồn.
- `docker build -f kho.be.api/Dockerfile -t kho.be.api .` chạy trong thư mục `kho.be`. Image không chứa bí mật; khi chạy thì truyền
  chúng bằng biến môi trường (`ConnectionStrings__KHO_DB`, `AuthServer__SecretKey`...).
