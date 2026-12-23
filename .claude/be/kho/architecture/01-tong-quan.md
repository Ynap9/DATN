# Tổng quan và khác biệt với sh.be

> **Phần 1/10** · tiếp: [02-domain-data.md](02-domain-data.md) · mục lục: [README.md](README.md)

## Khác sh.be ở đâu

| Mặt | sh.be | kho.be |
|---|---|---|
| Entity | Setter private, factory `Create`, method nghiệp vụ | Setter public, `[Table]` + `[Index]`, `ISoftDelted`, không FK, không method |
| Tầng giữa | Repository, Query, UnitOfWork, DomainService | Không có; service truy vấn thẳng `KhoDbContext` |
| Luật thuần | `PermissionDomainService`, `BackgroundTask.Start()`... | `PermissionTreeUtils` (shared), trạng thái tác vụ trong `BackgroundTaskService` |
| Phân trang | `BaseResponsePagingDto` | `PagingResult<T>` (Items, TotalItems, CustomData) |
| Audit field | Gán qua factory | `KhoDbContext.SaveChanges` tự điền Created* / Deleted* |
| Async | Async gần hết | Đồng bộ mặc định; async chỉ khi thư viện chỉ có async |
| Thu hồi token | Redis + bản sao RAM | Bảng token OpenIddict + `TokenRevocationMiddleware` |
| Vai trò seed | Nhiều vai trò thi công | `SuperAdmin`, `KhoAdmin` + 6 vai trò nghiệp vụ TT05 (xem [04-api-auth.md](04-api-auth.md#quyền)) |
| Tác vụ nền / thông báo | `ProjectId`, `DocumentTypeId` | `RefType`, `RefId` (chuỗi, tuỳ chọn) |
| Cổng | 5265 / 7083 | 5275 / 7093; FE 4300 |
| Cookie | `access_token`... | `kho_access_token`, `kho_refresh_token` |
| Kiểm issuer JWT | Tắt | Bật (`AuthServer:Authority`) |
| Hangfire dashboard | Mở mọi môi trường (chỉ đọc khi prod) | Chỉ mở ở Development |

## Nguồn gốc file chép từ sh.be

| Chép gần nguyên (đổi namespace) | Viết lại theo khuôn kho |
|---|---|
| `shared`: HttpRequest, Settings (trừ Google / AI / ký số), Utils, phần lớn Constants | Entity Auth / Core |
| `external`: Hangfire, SignalR, S3, Mail, SystemHealth, health check | Mọi service Auth / Core, job tác vụ nền |
| `api`: Swagger, `DevelopmentOnly*`, `WebSessionCookies`, `BaseController` | `AuthorizationController`, `AuthWorker`, `Program.cs` |
| `Dockerfile`, `nlog.config` (đổi đường log) | Seeder (đọc admin từ cấu hình), DTO Core (Ref thay Project) |

Không chép: Google OAuth (`AuthorizationStateProtector`), Redis, AI.

Ký số và đóng gói bê sau (2026-12-15) theo [plan](../plans/ky-so-dong-goi/README.md): external, hằng, DTO chép gần nguyên; entity viết
lại thuần dữ liệu; Repository / Query / DomainService của sh gộp vào service. Chưa bê lô ký theo dự án (chờ thiết kế dự án của kho).

## Chạy thử

```bash
dotnet build kho.be/kho.be.api/kho.be.api.sln
cd kho.be/kho.be.api && dotnet run --launch-profile http
```

Swagger `http://localhost:5275/swagger`, Scalar `http://localhost:5275/scalar`, Hangfire `http://localhost:5275/hangfire`,
health `http://localhost:5275/health`. Đăng nhập `POST /connect/token` grant `password`, `client_id=client-web`, tài khoản `admin`
(mật khẩu trong user-secrets `Seed:Admin:Password`). Client `client-web` confidential (kèm `client_secret`); `connect/token` đặt cookie `kho_access_token` / `kho_refresh_token`, body không có token; gọi API bằng công cụ ngoài trình duyệt thì giữ cookie giữa các lời gọi.

Bẫy: gọi `connect/token` không kèm `client_id` sẽ bị từ chối ở luồng password, vì cần client để tạo authorization (xem
[04-api-auth.md](04-api-auth.md)).
