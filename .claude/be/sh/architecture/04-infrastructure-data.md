# Tầng Infrastructure Data — sh.be.infrastructure.data

> **Phần 4/9** · trước: [03-domain.md](03-domain.md) · mục lục: [README.md](README.md)

Mọi thứ dính EF Core và SQL Server. Tham chiếu `applications` (để implement query) và `domain` (để implement
repository, `IUnitOfWork`).

## Thư mục

| Thư mục | Chứa gì |
|---|---|
| `Base/UnitOfWork.cs` | `UnitOfWork` + `UnitOfWorkTransaction` bọc `IDbContextTransaction` |
| `Base/BaseQuery.cs` | Lớp cha của query: `_shDbContext`, `_mapper`. Query mới kế thừa, không tự inject |
| `Module/<TenModule>/Repositories/` | Implement `I...Repository` của domain |
| `Module/<TenModule>/Queries/` | Implement `I...Query` của applications, trả DTO |
| `Persistence/Db/ShDbContext.cs` | `IdentityUserContext<AppUser>` + `DbSet` + cấu hình model + OpenIddict |
| `Persistence/Seeder/` | `SeedRole`, `SeedPermission`, `SeedUser`, `SeedRolePermission`, `SeedPackaging` (+ dữ liệu `PackagingSeedData`), `SeedSigningTemplate` |
| `Migrations/Auth/`, `Core/`, `Construction/`, `DigitalSignature/`, `Packaging/`, `Operation/`, `Ai/` | Migration tách theo module; `ShDbContextModelSnapshot.cs` chung. Lưu ý: `SO_HOA_DB` dev là DB chung của nhóm, đừng `database update` migration chưa merge |

## Repository vs Query

| | Repository | Query |
|---|---|---|
| Trả về | Entity domain (có tracking) | DTO (`AsNoTracking`, `ProjectTo` hoặc `Select` thẳng) |
| Được join nhiều bảng | Chỉ khi phục vụ aggregate | Thoải mái, kể cả bảng `Users` |
| Lưu | Không tự `SaveChanges`; để `IUnitOfWork` | Không ghi gì |

`UserRepository` bọc `UserManager<AppUser>`, dịch `IdentityResult` lỗi sang mã `102` (tạo), `106` (sửa, cả đổi security stamp khi xoá mềm), `108` (đổi mật
khẩu). Lưu ý: `UserManager` **tự `SaveChanges`**, nên audit thêm trước `UpdateAsync`/`ChangePasswordAsync` được lưu cùng lúc — đừng
gọi thêm `SaveChanges` trong các luồng đó.

## Schema

- Bảng Auth ở schema `auth`, Core ở `core`, Construction ở `construction`, DigitalSignature ở `digitalsignature`, Packaging ở `packaging`, Operation ở `operation`, Ai ở `ai` (`[Table(..., Schema = DbSchemas.X)]` trên entity).
- Khoá ghép: `RolePermission (RoleId, PermissionKey)`, `UserRole (UserId, RoleId)`, `ProjectDocumentType (ProjectId, DocumentTypeId)`,
  `ProjectDocumentTypeDocumentField (ProjectId, DocumentTypeId, DocumentFieldId)`, `SubmissionQaLogField (SubmissionQaLogId, DocumentFieldId)`.
  FK thật ngoài Identity (`HasOne<T>().WithMany()`, `Restrict`, không navigation): `PackageSchemaField → PackageSchema`; từ migration `Add_QaAssignment`: `QaSamplingConfig` / `QaReviewerMode` / `QaTicket → Project`, `QaTicket → DocumentType`, `SubmissionUser → Submission` (`SubmissionUser.TicketId` cố ý không FK); từ `Add_OperationModule`: `ProjectMember` / `AssignmentTicket → Project, DocumentType`,
  `StaffGroupMember → StaffGroup`, `AssignmentTicketItem → AssignmentTicket` (cột `UserId` không FK tới `AspNetUsers`, như module khác). Task 12: `WageQuery` (Operation) cache khối lượng bằng `IMemoryCache` (`AddMemoryCache` ở `Program.cs`), khoá `wage:{projectId}`, 60 giây; tiền không cache; từ `Add_AiModule`: `AiModel → AiProvider`, `PromptTemplate → DocumentType`, `PromptFieldConfig → PromptTemplate, DocumentField`, `ProjectAiConfig → Project, DocumentType, AiModel` (chính + dự phòng), `PromptTemplate`.
- Index khai bằng `[Index(..., Name = "IX_<Bang>_<Cot>")]` trên entity (không `HasIndex`): `AuditLog` (`CreatedDate`, `UserId`, `ActionType`),
  `Permission.Key` (unique), `UserRole.RoleId`, `DocumentType.Name`, `Submission.FileName`, `DocumentField (DocumentTypeId, Field)` và `(DocumentTypeId, OrderTableView)`, `Project.Name`, `ProjectConfig.Name`,
  `ProjectDocumentType.DocumentTypeId`, `ProjectDocumentTypeDocumentField.DocumentFieldId`, `SubmissionData (ProjectId, DocumentTypeId, DocumentFieldId)`, `TemplatePosition.TemplateId`,
  `SigningBatchFile (SigningBatchId, Status, Order)` (runner lấy file kế tiếp liên tục theo lô + trạng thái + thứ tự), `Submission (ProjectId, DocumentTypeId, StatusCheck)` và `(..., StatusQa)` (hồ sơ liền kề theo keyset `Id` và đếm theo trạng thái là seek thuần), `Submission (ProjectId, DocumentTypeId, Box, ProfileRange)` (cây Hộp → Hồ sơ của chia phiếu), `SubmissionLog` / `SubmissionQaLog (SubmissionId, CreatedDate)`, `SubmissionLog (ProjectId, DocumentTypeId, CreatedDate)` (lịch sử kiểm tra cả dự án).
  Cột chuỗi có index thành `nvarchar(450)` — giá trị dài hơn sẽ lỗi khi lưu.
- Unique index có filter: attribute khai index + `IsUnique`, `OnModelCreating` gọi `HasIndex([...], <tên>).HasFilter("[Deleted] = 0")` theo
  **cùng tên** (hằng `Submission.UniqueKeyIndexName`, `SubmissionData.UniqueFieldIndexName`, `PackageSchema.UniqueTypeIndexName`,
  `PackageSchemaField.UniqueElementIndexName`, `PackageCodeValue.UniqueCodeIndexName`, `QaSamplingConfig.UniqueProjectIndexName`, `QaReviewerMode.UniqueReviewerIndexName`, `StaffGroup.UniqueOwnerNameIndexName`, `ProjectMember.UniqueMemberIndexName`, `AiProvider` / `AiModel.UniqueCodeIndexName`, `PromptFieldConfig.UniqueFieldIndexName` / `UniqueOutputKeyIndexName`, `ProjectAiConfig.UniqueProjectDocumentTypeIndexName` — filter để gỡ thành viên / xoá nhóm rồi thêm lại không vướng bản ghi đã xoá mềm; `ProjectDeadlineNotification.UniqueSentIndexName` lọc `[IsSuccess] = 1 AND [Deleted] = 0`, `SubmissionUser.UniqueRoleIndexName` lọc `[Deleted] = 0` (Task 29); `PromptTemplate.UniqueVersionIndexName` **không** filter vì số phiên bản không dùng lại; `PromptTemplate.UniquePublishedIndexName` lọc `[Status] = 'PUBLISHED' AND [Deleted] = 0` — mỗi loại văn bản một bản đang dùng). Lưu ý: Khoá index nonclustered tối đa 1700 byte:
  `Submission (ProjectId, DocumentTypeId, FileName 255, ProfileRange 100, Box 100)` ≈ 918 byte; đừng nới các cột này lên `nvarchar(500)`.
- `Deleted` mặc định `0`, `CreatedDate` mặc định `getdate()` (cấu hình trong `OnModelCreating`).
- EF map được setter/constructor `private` của entity, nên entity giàu hành vi không đổi schema.

Bẫy: cột `int` có `HasDefaultValue(x)` thì EF bỏ qua giá trị bằng `0` (giá trị mặc định CLR) khi insert, nên DB tự
điền `x` → gán `0` thành `x`. `DocumentType.DefaultView` vì vậy dùng `HasDefaultValue(1).HasSentinel(-1)`. Cột `bool` default `true` cũng vậy:
`DocumentField.IsShowTableView` / `IsShowListView`, `Project.IsQaEnabled` dùng `HasDefaultValue(true).HasSentinel(true)`. Đừng bỏ `HasSentinel`.
`Template` cũng vậy: các cột số có default dùng `HasSentinel(-1)` (`WetSignatureStrokeWidth = 0` là hợp lệ), `IsShowDigitalSignature` dùng `HasSentinel(true)`; `WetSignatureColor` **không** có default (`null` = giữ màu mực ảnh gốc).

`DocumentTypeRepository.LockAsync` khoá dòng loại văn bản (`UPDLOCK, HOLDLOCK`) để tuần tự hoá việc ghi thứ tự trường;
chỉ có tác dụng **bên trong transaction** (xem [../nghiep-vu/06-truong-van-ban.md](../nghiep-vu/06-truong-van-ban.md)).
`ProjectRepository.TryLockDeadlineCheckAsync` dùng `sp_getapplock` mức **phiên** (tự mở connection, chờ 0 ms; nhả + đóng ở `ReleaseDeadlineCheckLockAsync`) để khoá giữ qua nhiều transaction. `SubmissionRepository.LockImportAsync` khoá dòng `ProjectDocumentType` bằng `UPDLOCK, HOLDLOCK` (`SET LOCK_TIMEOUT` 5 giây, lỗi `1222` → `310`); `AssignmentRepository.LockPairAsync` (Task 13) khoá **cùng dòng** đó (lỗi `1222` → `812`) nên giao phiếu và import cùng cặp chạy lần lượt; `ProjectRepository.LockAsync` khoá dòng `Project` cùng cách (không timeout) để tự chuyển nghiệm thu đếm sau khi request QA song song commit, và để chấm QA Không đạt với Hoàn tất nghiệm thu chạy lần lượt — DB bật `READ_COMMITTED_SNAPSHOT` nên đếm không khoá sẽ không thấy nhau; bulk (`EFCore.BulkExtensions`) chạy trên cùng `ShDbContext` nên tự vào transaction của `UnitOfWork`.
Lưu ý: Bulk và đọc cột `nvarchar(max)` số lượng lớn: dùng API **sync**, connection string **tắt MARS** — lý do và số đo ở [../nghiep-vu/11-ho-so-import.md](../nghiep-vu/11-ho-so-import.md#hiệu-năng--sheet-20000-dòng--30-trường-600000-dữ-liệu).
Lưu ý: So hộp / hồ sơ trong SQL dựa collation CI của DB, trong C# dùng `AssignmentDomainService.ToNodeKey` (trim + upper) — đừng so `==` thô; khoá hiển thị lấy `MIN(... COLLATE Latin1_General_BIN2)`. Chốt chặn cuối khi hai người giao trùng là unique index `SubmissionUser` + `BulkInsert` (`2601`/`2627` → `812`).
Lưu ý: Bảng có filtered index (`Submission`, `SubmissionData`) chỉ ghi được khi `QUOTED_IDENTIFIER ON` (EF bật sẵn); `sqlcmd` tắt → `Msg 1934`, dùng `sqlcmd -I`.

## Xoá mềm — global query filter

`Role`, `Permission`, `UserRole`, `RolePermission`, `DocumentType`, `DocumentField`, `Project`, `ProjectConfig`, `ProjectDocumentType`, `ProjectDocumentTypeDocumentField`,
`Submission`, `SubmissionData`, `SubmissionLog`, `SubmissionQaLog`, `SubmissionQaLogField`, `QaSamplingConfig`, `QaReviewerMode`, `QaTicket`, `Template`, `TemplatePosition`, `SigningBatch`, `SigningBatchFile`,
`PackageSchema`, `PackageSchemaField`, `PackageCodeValue`, `StaffGroup`, `ProjectMember`, `AiProvider`, `AiModel`, `PromptTemplate`, `PromptFieldConfig`, `ProjectAiConfig`, `SubmissionUser`, `ProjectDeadlineNotification`, `AssignmentTicket`, `AssignmentTicketItem` (Task 29) có `HasQueryFilter(e => !e.Deleted)` trong `ShDbContext`.
Mọi truy vấn LINQ (kể cả `join`, subquery, `Any`, `Count`) tự loại bản ghi đã xoá mềm.

- **Không** viết tay `!x.Deleted` nữa.
- Cần thấy cả bản ghi đã xoá ⇒ `.IgnoreQueryFilters()`. Hiện dùng ở: `ReplacePermissionsAsync`, `TemplateRepository.ReplacePositionsAsync`,
  `DeleteUserRolesAsync` (xoá cứng theo khoá ghép), `DocumentFieldRepository.GetMaxOrderAsync` (thứ tự mới tính cả trường đã xoá), `SigningBatchRepository.GetLastFileOrderAsync` (key nguồn MinIO theo thứ tự, không được dùng lại; các hàm runner `ClaimFilesAsync` / `MarkFile*Async` / `PauseInterruptedAsync` ghi bằng `ExecuteUpdate`, không qua UnitOfWork), `SeedPermission` (khôi phục quyền), `SeedRolePermission`, `SeedUser` (kiểm cặp khoá đã có).

Bẫy: `ExecuteDeleteAsync` cũng bị filter lọc. Xoá cứng mà quên `IgnoreQueryFilters()` thì bản ghi xoá mềm
còn nằm lại và lần `Add` sau trùng khoá ghép. Đừng "sửa" bằng cách bỏ filter khỏi entity. Ngược lại `ExecuteUpdateAsync` bị lọc là **có chủ đích**
ở `ProjectRepository.SoftDeleteDependentsAsync` (xoá mềm 16 bảng, kể cả Operation / Ai, cùng mốc): dòng đã xoá từ trước giữ mốc cũ.
Bẫy: `IgnoreQueryFilters()` gỡ filter của **cả câu**, không riêng một bảng join — cần dòng đã xoá của một bảng thì tách câu riêng.

## Migration

Đổi entity hoặc `OnModelCreating` là **đổi schema** — phải hỏi trước (skill `task-workflow`). Khi đã được duyệt:

Lệnh `migrations add` / `has-pending-model-changes` / `database update` / `migrations remove`: xem [../db/README.md](../db/README.md). Refactor không định đổi schema thì `has-pending-model-changes` **phải** trả "No changes have been made to the model…".

## Seeder

Chạy mỗi lần khởi động (từ `Program.cs`), idempotent: chỉ thêm cái còn thiếu và ghi `AuditLog` khi có thay đổi.

| Seeder | Làm gì |
|---|---|
| `SeedRole` | Thêm các role mặc định trong `RoleConstants` còn thiếu |
| `SeedPermission` | Đồng bộ cây quyền với danh sách cứng: thêm mới, `Sync` cái đã có, xoá cứng cái thừa |
| `SeedUser` | Tạo role `SuperAdmin`, tài khoản `admin`, gán role |
| `SeedRolePermission` | Gán đủ mọi quyền cho `SuperAdmin`, `Admin` |
| `SeedPackaging` | Thêm mã, schema, trường đóng gói còn thiếu từ `PackagingSeedData`; **không sửa** bản ghi đã có ([../nghiep-vu/16-dong-goi-cau-hinh.md](../nghiep-vu/16-dong-goi-cau-hinh.md)) |
| `SeedSigningTemplate` | Thêm mẫu chữ ký "Ký số TT05" khi chưa có; đặt lại khối chữ ký của mẫu TT05 đã lưu lệch vị trí chuẩn ([../nghiep-vu/09-mau-chu-ky.md](../nghiep-vu/09-mau-chu-ky.md)) |

Thêm quyền mới = thêm hằng trong `PermissionConstants` + một dòng `Permission.Create(...)` trong `SeedPermission`. Seeder là class tĩnh nên dùng `DateTimeUtils.GetVietnamTime()` thay vì `TimeProvider`.

> **Tiếp:** [05-infrastructure-external.md](05-infrastructure-external.md) — dịch vụ bên ngoài.
