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

- Mặc định **không comment**: ý nghĩa đọc được từ tên class, method, biến. Không `TODO`, không comment thuật lại từng dòng.
- **Được comment** ở task độ khó trung bình trở lên, đúng chỗ code không tự nói hết: luật nghiệp vụ nhiều nhánh, thuật toán,
  thứ tự bước có lý do, đánh đổi transaction / hiệu năng. Ngắn (1–2 dòng), bám phần chủ chốt, mô tả **chính xác** khối code
  ngay dưới làm gì và vì sao; không lặp lại tên hàm, không kể lịch sử sửa. Sửa code thì sửa comment cùng lúc.
- Comment **đã có sẵn** trong code cũ thì giữ nguyên, không xoá, không sửa khi không liên quan yêu cầu.
- **Bắt buộc** (2026-11-12): method trong `Implements/` và `Repositories/` có **một dòng `//`** ngay trên tóm tắt hàm làm gì, ngắn đủ ý; method mới / đang sửa.

## Đặt tên, tách hàm

- Tên phải **dễ hiểu, dễ đọc, sát nghiệp vụ**: đọc tên là biết làm gì (`EnsureAllExistAsync(roleIds)`, `currentUserId` — không `Check(list)`, `data2`, `x`).
  Tên tiếng Anh dài / khó hiểu ⇒ **được đặt tiếng Việt không dấu** (`soLanBiTraTheoNguoiGiu`, `DuaVanBanVePoolAsync`) kèm comment 1 dòng nghĩa nghiệp vụ.
- Dùng đúng thuật ngữ đã có trong code và tài liệu; một khái niệm một tên, không lúc `Role` lúc `Group`.
- Method bắt đầu bằng động từ (`Create`, `Assign`, `Ensure`, `Resolve`, `Find`); biến `bool` đọc như câu hỏi
  (`isRandomPassword`, `hasRole`); danh sách dùng số nhiều (`roleIds`, `userRoles`).
- Không viết tắt khó đoán (`usrRl`, `pmsKey`); chỉ giữ viết tắt phổ biến (`id`, `dto`, `ex`).
- **Xét trước khi viết hàm mới**: đã có hàm làm việc này chưa, và theo bảng [Đặt đúng tầng](#đặt-đúng-tầng) nó thuộc đâu.
- **Không xé nhỏ hàm**: một use case viết liền mạch trong một method để dev đọc một mạch; không tách bước thành hàm
  private chỉ cho "gọn". Chỉ tách khi được gọi từ **≥ 2 nơi**, hoặc đó là luật nghiệp vụ thì đưa về entity /
  `<Aggregate>DomainService`. Không đặt tên chung chung (`Handle`, `Process`, `Helper`, `Step1`). Áp cho **toàn bộ code**
  BE và FE: sửa method nào thì gộp luôn hàm private chỉ một chỗ gọi mà method đó dùng — ngoại lệ của luật "chỉ sửa chỗ cần thiết".
- **Kiểu tập hợp dùng thẳng kiểu cụ thể** nơi gọi đang truyền (`List<string>`, `List<Permission>`, `Dictionary<,>`, `string[]`), không
  bọc `IEnumerable` / `IReadOnlyCollection` / `IReadOnlyList`. Chỉ dùng kiểu trừu tượng khi các nơi gọi truyền kiểu **không nhất quán**
  hoặc nguồn vốn đã là kiểu đó (`SheetTable.Rows`, `PluginConst.DEFAULT_SUPPORTED_VERSIONS`). Đã áp cho mọi `*DomainService`; code cũ sửa dần.

- **Hằng đặt ở `sh.be.shared/Constants/`**, không khai `private const` / `private static readonly` giá trị cố định trong service, query,
  repository, external, controller — kể cả chữ hiển thị (tên trạng thái, tiêu đề cột Excel) và SQL viết tay. Đặt vào Const của
  module (`SubmissionConst`, `PackageBuildConst`…) hoặc Const chung (`SqlServerConst`, `HttpConst`, `SpreadsheetConst`); trùng giá
  trị ở 2 nơi thì dùng chung một hằng. Mã / câu lỗi của bên thứ 3 vào `ExternalErrorCodes` / `ExternalErrorMessages`. Được giữ
  `private static readonly` chỉ cho **đối tượng dựng sẵn để dùng lại**, không phải giá trị: `Regex` compiled, `JsonSerializerOptions`,
  `Lazy<>` đọc file nhúng, kiểu của thư viện ngoài mà `shared` không tham chiếu (`XPen`, `Asn1Tag`, trạng thái Hangfire, scope Google);
  dữ liệu seed giữ trong `Seeder/`.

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
- Ghi nhiều bước ⇒ `BeginTransactionAsync` + `try / CommitAsync / catch RollbackAsync; throw`.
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
