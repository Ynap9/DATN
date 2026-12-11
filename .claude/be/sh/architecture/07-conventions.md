# Quy ước code bắt buộc

> **Phần 7/9** · trước: [06-shared.md](06-shared.md) · mục lục: [README.md](README.md)

Áp dụng cho mọi thay đổi trong `sh.be`. Vi phạm một dòng ở đây coi như chưa xong việc.

## Phạm vi thay đổi

- **Chỉ sửa chỗ cần thiết** cho yêu cầu. Không tiện tay đổi tên, dọn `using`, format lại, refactor ngoài lề.
- Comment chỉ ở chỗ mục [Comment](#comment) cho phép; tách hàm theo mục [Đặt tên, tách hàm](#đặt-tên-tách-hàm).
- Giữ nguyên chữ ký public của service, DTO, route mà FE đang dùng, trừ khi được duyệt đổi.
- Không commit khi người dùng chưa yêu cầu.

## Đặt đúng tầng

| Muốn viết | Đặt ở |
|---|---|
| Quy tắc chỉ cần dữ liệu một entity | Method trong `domain/.../Entities/` |
| Quy tắc cần tra dữ liệu khác | Method của `<Aggregate>DomainService` trong `domain/.../Services/` |
| Phép tính thuần (cây quyền, so khớp) | Method `static` của **cùng** `<Aggregate>DomainService` — không tạo `*Policy` |
| Lưu / nạp aggregate | Interface `domain/.../Repositories/` + implement `infrastructure.data/.../Repositories/` |
| Màn hình danh sách, chi tiết, dropdown | Interface `applications/.../Interfaces/Queries/` + implement `infrastructure.data/.../Queries/` |
| Luồng use case, transaction, audit | `applications/.../Implements/` |
| Gọi dịch vụ ngoài | `I<Ten>External` ở `applications/Base/Interfaces/External/<Muc>/` + implement ở `infrastructure.external/<Muc>/Implements/` |
| Nhận HTTP, kiểm quyền | `api/Controllers`, `[Permission]` |

## Comment

Theo [../../chung/quy-uoc-code-chung.md](../../../chung/quy-uoc-code-chung.md): chỉ comment luật nghiệp vụ hoặc lý do kỹ thuật của đúng khối
code; cấm số task / case, ngày chốt, lịch sử sửa, trỏ tài liệu, `TODO`; method `Implements/`, `Repositories/` có 1 dòng `//`.
Sửa base code (`BaseService`, `BaseQuery`, `ApiResponse`, pipeline) theo mục Sửa base code của cùng file.

## Đặt tên, tách hàm

- Tên phải **dễ hiểu, dễ đọc, sát nghiệp vụ**: đọc tên là biết làm gì (`EnsureAllExistAsync(roleIds)`, `currentUserId` — không `Check(list)`, `data2`, `x`).
  Tên tiếng Anh dài / khó hiểu ⇒ **được đặt tiếng Việt không dấu** (`soLanBiTraTheoNguoiGiu`, `DuaVanBanVePoolAsync`) kèm comment 1 dòng nghĩa nghiệp vụ.
- Dùng đúng thuật ngữ đã có trong code và tài liệu; một khái niệm một tên, không lúc `Role` lúc `Group`.
- Method bắt đầu bằng động từ (`Create`, `Assign`, `Ensure`, `Resolve`, `Find`); biến `bool` đọc như câu hỏi
  (`isRandomPassword`, `hasRole`); danh sách dùng số nhiều (`roleIds`, `userRoles`).
- Không viết tắt khó đoán (`usrRl`, `pmsKey`); chỉ giữ viết tắt phổ biến (`id`, `dto`, `ex`).
- **Xét trước khi viết hàm mới**: đã có hàm làm việc này chưa, và theo bảng [Đặt đúng tầng](#đặt-đúng-tầng) nó thuộc đâu.
- Tách hàm, kiểu tập hợp, hằng, thứ tự thành phần trong class: theo [../../chung/quy-uoc-code-chung.md](../../../chung/quy-uoc-code-chung.md).

## Tên và namespace

- Namespace **khớp đường dẫn thư mục**: `sh.be.domain.Module.Auth.Entities`, `sh.be.applications.Module.Auth.Interfaces.Queries`…
- Interface tiền tố `I`; implement cùng tên bỏ `I` (`IRoleQuery` → `RoleQuery`).
- Repository: `I<Aggregate>Repository`. Query: `I<Aggregate>Query`. Domain service: `<Aggregate>DomainService` — tên **duy nhất** trong
  `domain/.../Services/` ([03](03-domain.md#entity-hay-domain-service)).
  Cổng ra bên thứ ba: `I<Ten>External` → `<NhaCungCap><Ten>External`, field `_<ten>External` (không dùng `Service`, `Client`, `Writer`…).
- Factory entity: `static Create(...)`. Đổi trạng thái: động từ nghiệp vụ (`Delete`, `AssignRoles`).
- Field private dạng `_camelCase`. Method async có hậu tố `Async` ở repository / domain service.
- Lưu ý: `BaseService.getCurrentUserId()` viết thường chữ đầu (quy ước cũ). Giữ nguyên, đừng đổi tên lan khắp nơi.

## Entity

- Setter `private set`, constructor `private`, tạo bằng `Create`. Không inject gì vào entity; thời điểm và người thao tác truyền qua tham số.
- Không thêm navigation property hay đổi attribute EF khi chưa được duyệt đổi schema.

## Service

- Kế thừa `BaseService`; dependency qua constructor; đăng ký DI trong `Program.cs`.
- Log đầu method: `_logger.LogInformation($"{nameof(Method)}, ...")`.
- Không có `if` nghiệp vụ; lỗi "không tìm thấy" dùng `?? throw new UserFriendlyException(ErrorCodes.X)`.
- Ghi nhiều bước hoặc cần khoá dòng ⇒ `BeginTransactionAsync` + `try / CommitAsync / catch RollbackAsync; throw`. Ghi một lần ⇒ chỉ
  `SaveChangesAsync` (luật Transaction ở [quy-uoc-code-chung.md](../../../chung/quy-uoc-code-chung.md)).
- Thời gian: `GetVietnamTime()`; người thao tác: `getCurrentUserId()`.

## Truy vấn

- Không viết `!x.Deleted` (đã có global query filter). Cần bản ghi đã xoá ⇒ `IgnoreQueryFilters()`.
- Query đọc dùng `AsNoTracking()` rồi chiếu thẳng ra DTO trong SQL: `ProjectTo<TDto>(_mapper.ConfigurationProvider)`
  với map khai trong `MappingProfile` (module mới, từ `DocumentType`), hoặc `Select` tay (module cũ). Đặt sau `.Paging(dto)`.
  Query mới kế thừa `BaseQuery` để có `_shDbContext`, `_mapper`; service đã có `_mapper` từ `BaseService`.
- AutoMapper **chỉ** dùng chiều entity → DTO. DTO → entity luôn qua `Create`/`Update` của entity (setter `private`).
- Không trả `IQueryable` ra khỏi infrastructure.

## Lỗi và response

- Lỗi nghiệp vụ: `UserFriendlyException(ErrorCodes.X)` hoặc kèm message tiếng Việt; không trả HTTP code khác 200 (trừ `401`/`403` từ auth).
- Controller: `try { return new(data); } catch (Exception ex) { return OkException(ex); }`.

## Kiểm trước khi báo xong

```bash
dotnet build sh.be/sh.be.api/sh.be.api.sln
dotnet ef migrations has-pending-model-changes --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api
```

Build 0 lỗi, không thêm warning mới; lệnh EF trả "No changes" nếu không chủ đích đổi schema.

> **Tiếp:** [08-them-chuc-nang.md](08-them-chuc-nang.md) — các bước thêm use case, module mới.
