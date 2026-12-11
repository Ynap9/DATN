# Khảo sát khuôn và cấu trúc kho.be

> **Phần 1/4** · mục lục: [README.md](README.md)

## So sánh khuôn và khuôn chốt

| Hạng mục | sh.be | SMS / Syll / Traobang / e.huce | Chốt cho kho.be |
|---|---|---|---|
| Entity | Setter private, factory `Create`, method nghiệp vụ | Setter public, `[Table(nameof(X), Schema=…)]`, `[Index(nameof(Id))]`, Id int identity, `ISoftDelted`, không FK | Theo SMS / e.huce. `AppUser` kế thừa `IdentityUser` nên Id string; bảng Identity / OpenIddict giữ kiểu |
| Xoá mềm | `ISoftDeleted` chỉ get + `HasQueryFilter` | `ISoftDelted` setter public, service tự viết `!x.Deleted` | `ISoftDelted` setter public, `CreatedBy` / `DeletedBy` kiểu `string?`; giữ `HasQueryFilter` |
| Truy vấn | Repository + Query + UnitOfWork | Service dùng DbContext | Service dùng `_khoDbContext` |
| Luật nghiệp vụ | DomainService | Trong service | Trong service; luật thuần dùng chung (giải cây quyền) ở `kho.be.shared/Utils` |
| Phân trang | `BaseResponsePagingDto<T>` + `PagingExtension` | e.huce `PagingResult<View…Dto>` (`Items`, `TotalItems`, `CustomData`) | `PagingResult<T>`, LINQ `select new View…Dto` + `.Paging(dto)` |
| Transaction | `IUnitOfWork` | `SaveChanges` thẳng | Mặc định chỉ `SaveChangesAsync`; `_khoDbContext.Database.BeginTransactionAsync()` chỉ khi nhiều bước phải cùng thành công hoặc cần khoá dòng ([luật chung](../../../../chung/quy-uoc-code-chung.md)) |
| Async | Async mọi tầng | e.huce "hạn chế async/await" | Đồng bộ khi làm được; async chỉ khi thư viện chỉ có async (UserManager, OpenIddict, S3, mail) ([luật chung](../../../../chung/quy-uoc-code-chung.md)) |
| Audit field | Entity gán qua factory | e.huce `CheckAudit()` trong `SaveChanges` | Override `KhoDbContext.SaveChanges[Async]` điền Created / Deleted từ `IHttpContextAccessor` |
| Nhật ký | `BaseService.AddAuditLog` qua repository | Không có | Giữ `AddAuditLog`, ghi thẳng `_khoDbContext.AuditLogs` |
| Controller | `BaseController.OkException`, `[Permission]`, route có version | `try / new() / OkException` | Chép `BaseController` + `PermissionAttribute` của sh.be |
| Quyền | Cây `Permission (Key, ParentKey, Module)` + `RolePermission` | SMS RoleClaims; e.huce cây | Giữ cây quyền sh.be (dùng lại màn `role-permission` của FE) |
| Mapping / Log | AutoMapper, NLog | AutoMapper, NLog | AutoMapper profile riêng (Auth / Core); NLog ghi ra ngoài repo |
| Thu hồi token | Redis | SMS không có; e.huce middleware + bảng token OpenIddict | Theo e.huce ([03](03-auth-ha-tang.md#thu-hồi-token)) |

Lưu ý: tài liệu FE admin `01-workspace` ghi environment có field `api`, prod `''`; code thật dùng `baseUrl`, cả 3 file `http://localhost:5265`,
`environment.prod.ts` có `production: false` còn `environment.ts` `production: true`. Kho làm đúng từ đầu; chỉ sửa tài liệu admin, không sửa code admin.

## Cây thư mục

```text
ĐATN\kho.be\
  kho.be.api\                      Program.cs, Controllers, Attributes, Base, Services, Worker, Swagger; kho.be.api.sln
    Controllers\Module\Auth\       Authorization, User, Role, Permission
    Controllers\Module\Core\       AuditLog, BackgroundTask, Notification, SystemHealth
  kho.be.applications\             Base (BaseService, MappingProfile, Interfaces/External, Dtos); Module\Auth, Module\Core
  kho.be.infrastructure.data\      Persistence\Db\KhoDbContext, Seeder, Migrations, SqlServerHealthCheck
  kho.be.infrastructure.external\  BackgroundJob (Hangfire), SignalR, Storage (S3), Mail, Health
  kho.be.domain\                   Module\Auth|Core\Entities (ISoftDelted đặt ở kho.be.shared\Interfaces)
  kho.be.shared\                   Constants, HttpRequest, Settings, Utils
  docker-compose.yml, .gitignore
```

## Chiều tham chiếu

```text
kho.be.api                      → applications, infrastructure.data, infrastructure.external
kho.be.applications             → infrastructure.data, domain, shared
kho.be.infrastructure.data      → domain, shared
kho.be.infrastructure.external  → applications, shared
kho.be.domain                   → shared
```

Khác sh.be: sh.be có `data → applications` vì data hiện thực `I…Query`. Kho bỏ tầng Query nên đảo thành `applications → data` như SMS,
để service thấy `KhoDbContext`. `external → applications` giữ như sh.be (interface `I…External` khai ở applications). Không có vòng.

## Tên, schema, mã lỗi

- Namespace `kho.be.<tầng>`; thư mục `Ultils` của sh.be đổi đúng thành `Utils` khi chép.
- `KhoDbContext : IdentityUserContext<AppUser>` + `UseOpenIddict()`; bảng Identity / OpenIddict để `dbo` như sh.be.
- Schema base: `auth`, `core`, `hangfire`. Khai sẵn hằng `thunop`, `baoquan`, `sudung`, `huy`, `danhmuc`; tạo bảng khi có module.

| Dải mã lỗi | Nhóm |
|---|---|
| 1–99, 400–500 | Căn bản (chép phần căn bản của `ErrorCodes` sh.be) |
| 101–199 | Auth (giữ số như sh.be để FE dùng chung ý nghĩa) |
| 201–299 | Core (bỏ mã dính dự án) |
| 1001–1999 / 2001–2999 / 3001–3999 / 4001–4999 | Thu nộp / Bảo quản / Sử dụng / Huỷ, danh mục, báo cáo |

> **Tiếp:** [02-chep-tu-sh.md](02-chep-tu-sh.md) — chép gì từ sh.be, sửa gì, thứ không chép.
