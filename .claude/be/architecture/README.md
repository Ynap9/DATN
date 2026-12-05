# Kiến trúc Backend sh.be

> Clean Architecture + DDD, tổ chức modular monolith (module `Auth`, `Core`, `Construction`, `DigitalSignature`, `Packaging`,
> `Operation`, `Ai` — người phụ trách: thành viên Thi công). Cập nhật 2026-10-27.

.NET 9, ASP.NET Core Web API, EF Core + SQL Server, ASP.NET Identity, OpenIddict, AutoMapper, NLog.

Lưu ý: bí mật cấu hình đang chuyển sang dotnet user-secrets; máy chưa làm thì làm theo [10-bi-mat-cau-hinh.md](10-bi-mat-cau-hinh.md) trước khi chạy API.

## Sáu project

```text
sh.be.api                      Controller, PermissionAttribute, HttpRequestContext, Program.cs (composition root)
sh.be.applications             Use case: Interfaces/{Services,Queries}, Implements, Dtos, BaseService
sh.be.domain                   Lõi nghiệp vụ: Entities, Services (chỉ <Aggregate>DomainService), Repositories (interface)
sh.be.infrastructure.data      EF Core: ShDbContext, Repositories, Queries, UnitOfWork, Migrations, Seeder
sh.be.infrastructure.external  Dịch vụ ngoài theo mục: Ai (mã hoá khoá), BackgroundJob (Hangfire), Cache (Redis), DataReader, DigitalSignature, Mail, SignalR, Storage
sh.be.shared                   Shared kernel: ApiResponse, ErrorCodes, exception, hằng số, settings, utils
```

Ngoài sáu project: `sh.be/sh.be.tests` (xUnit, chạy `dotnet test sh.be/sh.be.tests/sh.be.tests.csproj`; hiện chứa test mật mã ký số, không chạm mạng và DB) và
`sh.be/tools/ky-so-corpus` (console thử ký hàng loạt trên thư mục PDF thật, kèm `kiem-pyhanko.py` kiểm chéo; không thuộc solution).

## Chiều phụ thuộc

```text
api                      → applications, infrastructure.data, infrastructure.external
infrastructure.data      → applications, domain
infrastructure.external  → applications
applications             → domain
domain                   → shared
shared                   → (không)
```

Mọi mũi tên hướng **vào trong**. Tầng ngoài implement interface do tầng trong khai báo (dependency inversion):

| Interface (tầng trong) | Implementation (tầng ngoài) |
|---|---|
| `domain/.../Repositories/IRoleRepository`… | `infrastructure.data/.../Repositories/RoleRepository`… |
| `domain/Base/IUnitOfWork` | `infrastructure.data/Base/UnitOfWork` |
| `applications/.../Interfaces/Queries/IRoleQuery`… | `infrastructure.data/.../Queries/RoleQuery`… |
| `applications/Base/Interfaces/External/<Muc>/I<Ten>External` | `infrastructure.external/<Muc>/Implements/<NhaCungCap><Ten>External` — 8 mục `Ai`, `BackgroundJob`, `Cache`, `DataReader`, `DigitalSignature`, `Mail`, `SignalR`, `Storage` (bảng đủ ở [05](05-infrastructure-external.md)) |
| `applications/Base/Interfaces/Api/IRequestContext`, `IAuthorizationStateProtector` | `api/Services/HttpRequestContext`, `AuthorizationStateProtector` |
| `applications/.../DigitalSignature/Interfaces/Services/ISigningRunner` | `applications/.../DigitalSignature/Implements/SigningRunner` (singleton, chạy nền) |
| `applications/.../Interfaces/Services/IRoleService`… | `applications/.../Implements/RoleService`… |

Chiều này do `.csproj` cưỡng chế: domain gọi `ShDbContext` là build lỗi ngay.

## Đọc tiếp

| File | Nội dung |
|---|---|
| [01-api.md](01-api.md) | Controller mỏng, `ApiResponse`, `[Permission]`, OpenIddict, composition root |
| [02-applications.md](02-applications.md) | Service điều phối, `BaseService`, Services vs Queries, DTO |
| [03-domain.md](03-domain.md) | Entity giàu hành vi, `<Aggregate>DomainService` (tên duy nhất trong `Services/`), repository interface |
| [04-infrastructure-data.md](04-infrastructure-data.md) | `ShDbContext`, repository, query, UnitOfWork, soft delete, migration, seeder |
| [05-infrastructure-external.md](05-infrastructure-external.md) | Dịch vụ ngoài theo mục, quy ước tên `External`, Hangfire, SignalR, Google Sheet, Excel, MinIO, mail |
| [06-shared.md](06-shared.md) | Mã lỗi, exception, hằng số, settings, utils |
| [07-conventions.md](07-conventions.md) | **Quy ước code bắt buộc** |
| [08-them-chuc-nang.md](08-them-chuc-nang.md) | Các bước thêm một use case hoặc một module mới |
| [09-chu-ky-so.md](09-chu-ky-so.md) | Pipeline lô ký, phiên plugin, PDF revision, CMS, TSA |
| [10-bi-mat-cau-hinh.md](10-bi-mat-cau-hinh.md) | 5 bí mật qua dotnet user-secrets; **việc agent của Quân / Ánh phải làm sau khi pull** |
| [11-health-check.md](11-health-check.md) | Health check: `/health` và `GET api/v1/core/system/health` (công khai), 4 thành phần DB / Redis / MinIO / Hangfire, mức lỗi, đệm 10 giây |
| [../db/README.md](../db/README.md) | Lệnh migration và cập nhật database |
| [../nghiep-vu/README.md](../nghiep-vu/README.md) | **Nghiệp vụ**: người dùng, phân quyền, vai trò mặc định, nhật ký hệ thống |

## Nguyên tắc không đổi

- **Nghiệp vụ nằm ở domain.** Service chỉ nạp dữ liệu, giao cho entity / domain service quyết định, rồi lưu.
- **Ghi đi qua repository + aggregate, đọc đi qua query trả thẳng DTO** (CQRS-lite, chung một DB).
- Controller **không có nghiệp vụ** — gọi service rồi bọc `ApiResponse`.
- Mọi route nghiệp vụ có version: `api/v1/<module>/...` (`[ApiVersion]`, xem [01-api.md](01-api.md#version-api)).
- Mọi REST trả **HTTP 200**; trạng thái thật nằm trong `ApiResponse.Status` (`1` ok, `0` lỗi) và `Code`. Ngoại lệ: API tải
  file (`excel-template`) trả thẳng file khi thành công, lỗi vẫn là `ApiResponse`.
- Lỗi nghiệp vụ ⇒ `throw new UserFriendlyException(ErrorCodes.X)`; controller bắt bằng `OkException(ex)`.
- Bản ghi xoá mềm bị **global query filter** ẩn đi; không viết tay `!x.Deleted`.
- Giờ trong service lấy qua `GetVietnamTime()` (dùng `TimeProvider`), không gọi `DateTime.Now`.
- Comment chỉ ở task từ trung bình trở lên, ngắn, đúng chỗ chủ chốt; không xé nhỏ hàm. Chi tiết ở [07-conventions.md](07-conventions.md).

> **Tiếp:** [01-api.md](01-api.md) — tầng ngoài cùng nhận request.
