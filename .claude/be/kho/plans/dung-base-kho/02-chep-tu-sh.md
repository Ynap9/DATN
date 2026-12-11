# Chép từ sh.be sang kho.be

> **Phần 2/4** · trước: [01-khao-sat-cau-truc.md](01-khao-sat-cau-truc.md) · mục lục: [README.md](README.md)

Nguồn `ĐATN\sh.be\`, đích `ĐATN\kho.be\`. Mọi file đổi namespace `sh.be.` → `kho.be.`.

## shared

- `Constants\Auth\WebSessionConstants`: client `client-web`, cookie `kho_access_token` / `kho_refresh_token`. `ProgramExtensions`, `CustomClaimTypes`,
  `CustomLoginParameters`, `UserConstants` giữ nguyên.
- `RoleConstants`: bộ vai trò kho ([03](03-auth-ha-tang.md#vai-trò-và-cây-quyền)), bỏ `EXCLUSIVE_STAFF_ROLES`. `PermissionConstants`: chỉ giữ phần Auth + Core, thêm cây kho. Bỏ `TokenRevocationConst`.
- `DbSchemas`, `BackgroundJob\*`, `AuditLogConstants`, `BackgroundTaskConst`, `NotificationConst`, `SystemHealthConst`: bỏ hằng thi công (kind import / export / AI, thông báo dự án, hạn dự án), bỏ queue `ai-ocr`.
- `Http`, `SignalR`, `Storage`, `Swagger`, `Versioning`, `Mail`: giữ. `HttpRequest\*`: thêm `PagingResult<T>`, lọc mã lỗi theo dải ở phần 1.
- `Interfaces\IFullAudited` → `ISoftDelted` setter public. `Settings`: giữ Auth, Email, S3, BackgroundJob, ApiVersion.
- `Utils`: TreeUtils, ValidationUtils, CryptoUtils, AuditLogUtils, DateTimeUtils; thêm `PermissionTreeUtils` (từ `PermissionDomainService.ResolveGrantedKeys`,
  `HasAnyPermission`, `IsAdmin`, `IsSuperAdmin`).

## domain

- `AppUser`, `Role`, `Permission`, `UserRole`, `RolePermission`, `AuditLog`: bỏ method, setter public, attribute Table / Index; khoá ghép khai ở DbContext.
- `BackgroundTask`, `UserNotification`: bỏ `ProjectId`, `DocumentTypeId`, thêm `RefType` / `RefId` (chuỗi, tuỳ chọn) để gắn đối tượng nghiệp vụ kho.
- Không chép `IUnitOfWork`, `Repositories`, `Services`.

## applications

- `BaseService` viết lại: `_khoDbContext`, `_mapper`, `_logger`, `_requestContext`, `_timeProvider`; giữ `getCurrentUserId`, `GetVietnamTime`,
  `AddAuditLog`; bỏ `ProjectDomainService`, `EnsureAdminOrProjectLeaderAsync`. `MappingProfile` chỉ Auth / Core.
- Interface External giữ BackgroundJob, Health, Mail (bỏ `SendProjectDeadlineAsync`), SignalR, Storage.
- `UserService` viết lại bằng `UserManager<AppUser>` + `_khoDbContext`: bỏ ProjectMember, StaffGroup, `RemoveProjectMembersAsync`,
  `ITokenRevocationExternal`; khoá / xoá / đổi mật khẩu gọi thu hồi token theo e.huce; giữ mail tạo tài khoản, `INotificationService`.
- `RoleService`, `PermissionService`: bỏ repository, luật `EnsureNotExists / EnsureAllExistAsync / EnsureCompatibleAsync` thành hàm private.
  Dtos Auth giữ tên trường để FE chép màn user / role.
- Core: `AuditLogService`, `SystemHealthService` (bỏ AI, Redis), `SignalRService`, `BackgroundJobService` truy vấn DbContext.
  `BackgroundTaskService` bỏ phạm vi Leader dự án, người nhận = người tạo + Quản trị kho, nhận logic trạng thái từ entity.
  `NotificationService` bỏ `FindReturnedSubmissions`; `NotificationWriter` bỏ ProjectMember / Project / DocumentType;
  `NotificationTextBuilder` chỉ còn tin tác vụ nền xong / lỗi.
- Jobs `BackgroundTaskJob`, `Watchdog`, `Cleanup` dùng DbContext; chốt thành công bằng `ExecuteUpdateAsync` điều kiện `Status == Running`.
  `DevDelayHandler` chỉ chạy Development. `IBackgroundTaskHandler` giữ nguyên hợp đồng.

## infrastructure.data

- `ShDbContext` → `KhoDbContext`: chỉ cấu hình Auth / Core, khoá ghép `RolePermission` / `UserRole`, filtered index `ExclusiveKey IS NOT NULL`,
  unique `CreatedByUserId + RequestId`, default `Deleted = false`, `CreatedDate = getdate()`; override `SaveChanges`.
- `SqlServerHealthCheck` đổi kiểu context. Seeder `SeedRole` → `SeedPermission` → `SeedUser` → `SeedRolePermission`, idempotent;
  `SeedUser` đọc tài khoản từ cấu hình `Seed:Admin:*`.

## infrastructure.external

- Hangfire (bỏ queue `ai-ocr`, giữ `default`, `export`, `import`), SignalR giữ nguyên, `S3FileStorage` + `S3HealthCheck`,
  Mail (bỏ mẫu hạn dự án, đổi tên hệ thống), `SystemHealthExternal` (bỏ Redis / AI).
- csproj giữ AWSSDK.S3, Hangfire.AspNetCore + SqlServer 1.8.25; bỏ BouncyCastle, ClosedXML, Google.Apis, PDFsharp, StackExchange.Redis, Pkcs.

## api

- `Program.cs`: chuỗi `KHO_DB`, bỏ region redis và DI thi công, DataProtection `SetApplicationName("kho.be")`, `MigrateAsync` trước seeder,
  thêm middleware kiểm token thu hồi, giữ `UseRequestLocalization` ép invariant.
- `AuthorizationController`: logout thu hồi authorization + token của phiên, xoá cookie. Controller Auth / Core khác giữ, bỏ `FindReturnedSubmissions`.
- `PermissionAttribute`, `BaseController`, `HttpRequestContext`, `WebSessionCookies` giữ. `AuthWorker` bỏ `EnsureCreatedAsync`, tạo client `client-web`
  (confidential, có `client_secret`, chỉ tạo khi chưa có). Bỏ `sh-thi-cong` (chốt 11/12: kho tự import gói SIP, web thi công không gọi sang kho).
- `RecurringJobRegistrar`: Watchdog + Cleanup. Swagger nhóm Auth, Core. `launchSettings` http 5275 / https 7093. Dockerfile context `kho.be`. `UserSecretsId` mới.

## Không chép

| Thứ | Lý do |
|---|---|
| Module Construction, Operation, Ai | Nghiệp vụ thi công / OCR |
| Module Packaging, `PackageXmlBuilder`, xsd nhúng | Chỉ cần ở bước kiểm / dựng gói (KHO-14, KHO-18); lúc đó chép riêng phần đọc / kiểm METS |
| Module DigitalSignature, `SigningRunner`, Plugin | Ký số tại kho để sau |
| Redis, `TokenRevocationConst`, `RedisAiCallGate` | Đã chốt không Redis |
| DataReader, ClosedXML, Google.Apis, PDFsharp, BouncyCastle, EFCore.BulkExtensions | Base chưa cần |
| `QaReturnedDailyNotificationJob`, thông báo hạn dự án | Nghiệp vụ thi công |
| `sh.be.tests`, `tools\`, Migrations cũ | Không thuộc base; kho tạo `InitialCreate` mới |
| UnitOfWork, Repository, Query, DomainService | Đã chốt khuôn SMS / e.huce |

> **Tiếp:** [03-auth-ha-tang.md](03-auth-ha-tang.md) — auth, phân quyền, DB và hạ tầng.
