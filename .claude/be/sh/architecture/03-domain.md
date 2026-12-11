# Tầng Domain — sh.be.domain

> **Phần 3/9** · trước: [02-applications.md](02-applications.md) · mục lục: [README.md](README.md)

Lõi nghiệp vụ. Chỉ tham chiếu `sh.be.shared`. Mọi quy tắc nghiệp vụ nằm ở đây.

## Thư mục

```text
Base/IUnitOfWork.cs             IUnitOfWork, IUnitOfWorkTransaction
Module/<TenModule>/
  Entities/                     dữ liệu + hành vi của chính entity
  Services/                     chỉ <Aggregate>DomainService: method cần repository + hàm thuần static + record trung gian cùng file
  Repositories/                 interface repository — implement ở infrastructure.data
Module/{Construction,Ai}/<NghiepVu>/ module lớn: gom theo nghiệp vụ trước, vai trò sau
  DocumentTypes/ DocumentFields/ Projects/ Submissions/ QaAssignments/ · Ai: Providers/ Models/ Prompts/ ProjectConfigs/   mỗi thư mục có Entities/ Repositories/ Services/
```

Lưu ý: Thư mục nghiệp vụ đặt tên **số nhiều** (`Submissions/`, không `Submission/`): namespace `...Construction.Submission`
sẽ che entity `Submission` trong code domain (CS0118).

## Entity giàu hành vi

- Setter `private set`, constructor `private`; tạo bằng factory `static Create(...)`.
- Thay đổi trạng thái chỉ qua method: `Update`, `Delete`, `AssignPermissions`, `AssignRoles`, `Sync`…
- Thời điểm và người thao tác truyền **vào** method (`modifiedBy`, `modifiedDate`); entity không tự lấy giờ.

| Entity | Module | Hành vi chính |
|---|---|---|
| `Role` | Auth | `Create` (luôn `IsSystem = 1`), `Update`, `Delete` (xoá mềm), `AssignPermissions` |
| `Permission` | Auth | `Create`, `Sync` (trả `false` nếu không đổi, khôi phục nếu đã xoá) |
| `RolePermission` | Auth | `Create` |
| `UserRole` | Auth | `Create`, `Delete` (xoá mềm) |
| `AppUser : IdentityUser` | Auth | `Create` (`EmailConfirmed = true`), `UpdateProfile`, `AssignRoles`, `Delete` (xoá mềm, không query filter) |
| `AuditLog` | Core | `Create` (tự serialize `oldData`/`newData` sang JSON) |
| `DocumentType` | Construction | `Create` (`DefaultView` mặc định `1`), `Update`, `Delete` (xoá mềm); `Name` duy nhất qua `DocumentTypeDomainService.EnsureUniqueNameAsync`; `EnsureAllExistAsync` (thiếu id nào → `301`), `EnsureNotUsedByProjectAsync` (còn dự án chưa xoá dùng → `346`) |
| `Project` | Construction | `Create` (`Status = DOING`, `GoogleSheetName = Name`, `IsQaEnabled` chỉ đặt ở đây, kiểm `StartedAt ≤ EndedAt`), `EnsureQaEnabled` (không QA → `345`), `Update` (kiểm thêm `Status` thuộc `ProjectConst.STATUSES`; vào / ra `ACCEPTING`, sang `DONE` → `342`), `StartAcceptance` / `FinishAcceptance` / `ReopenFromAcceptance` (sai trạng thái nguồn → `342`), `LinkGoogleSheet`, `Expire(today, …)` (đang hoạt động và `EndedAt` < hôm nay → `EXPIRED`, trả `bool`), `EnsureImportable` (`ACCEPTING` → `341`, `DONE` → `313`, `EXPIRED` → `323`), `EnsureEditable(isSuperAdmin)` (không phải SuperAdmin: `DONE` → `316`, `EXPIRED` → `323`), `EnsureAcceptanceReportable` (không `ACCEPTING` / `DONE` → `400`, Task 34), `Delete` (xoá mềm, `ISoftDeleted`), `AssignDocumentTypes` (dựng `ProjectDocumentType`, gọi sau khi đã có `Id`); `Name` duy nhất qua `ProjectDomainService.EnsureUniqueNameAsync`; nghiệm thu: `EnsureCanAcceptAsync` (Leader ngoài dự án → `337`), `EnsureCanReopen` / `EnsureAcceptanceAllowed` / `NormalizeAcceptanceReason` (static, `340` / `400`), `TryStartAcceptanceAsync` (tự chuyển, khoá dòng `Project`, đếm theo `IsQaEnabled`) ([../nghiep-vu/22-nghiem-thu-du-an.md](../nghiep-vu/22-nghiem-thu-du-an.md)); phạm vi xem: `EnsureViewableAsync` (ngoài dự án → `303`, trả người xem tổng, [../nghiep-vu/07-du-an.md](../nghiep-vu/07-du-an.md#phạm-vi-xem--task-30)); static `EnsureCanDeleteWithDependents` (không Admin → `400`, [../nghiep-vu/25-xoa-du-an-danh-sach-cap.md](../nghiep-vu/25-xoa-du-an-danh-sach-cap.md)) |
| `ProjectConfig` | Construction | Key-value: `Create`, `Update` (giữ secret cũ khi gửi `******`), `ChangeValue`, `Delete`, `IsSecret`; `ProjectConfigDomainService`: `Name` duy nhất, `GetRequiredValuesAsync` (thiếu → `304`), `SaveValueAsync` (có thì sửa, chưa có thì tạo), `GetDeadlineSettingsAsync` (2 key hạn dự án, thiếu thì mặc định) |
| `ProjectDeadlineNotification` | Construction | Nhật ký mail báo hạn, không xoá mềm, migration `Add_ProjectDeadlineNotification`: `Create` (`IsSuccess = true`), `MarkFailed` (lỗi cắt 2000 ký tự) |
| `ProjectDocumentType` | Construction | Bảng nối dự án – loại văn bản, khoá ghép `(ProjectId, DocumentTypeId)`: `Create`, `Restore`, `AssignDocumentFields` (chép trường của loại kèm cờ Tính tiền, `OrderFieldImport` từ 1), `AppendDocumentFields`, `RestoreDocumentFields`; dòng trường `ProjectDocumentTypeDocumentField` có `ChangeChargeable` (cờ theo dự án), `Restore` |
| `ProjectDocumentTypeDocumentField` | Construction | Trường văn bản theo dự án, khoá ghép `(ProjectId, DocumentTypeId, DocumentFieldId)`, thêm `FieldImport`, `OrderFieldImport`: `Create`, `UpdateFieldImport` (trả `bool` có đổi, Task 63A), `Delete` (xoá mềm) |
| `Submission` | Construction | Hồ sơ = một dòng Google Sheet; gốc của `SubmissionData`, `SubmissionLog`, `SubmissionQaLog`; cột QA `StatusQa`, `QaReason`, `QaBy`, `QaDate` (migration `Add_SubmissionQa`). `Create` (trim, `Name = FileName`, một link gán cho cả `FileUrlS3Object` / `FileUrlGoogleDrive` / `FileUrlGstore`, `StatusCheck = SubmissionConst.NOT_CHECKED`), `CreateData` (sinh `SubmissionData` lấy `ProjectId`, `DocumentTypeId` từ hồ sơ), `IsChecked`, `Check` (luôn sang `CHECKED`, trả `SubmissionLog` "kiểm tra" / "tái kiểm tra" / "kiểm tra lại hồ sơ bị trả lại" — hồ sơ `RETURNED` thì `StatusQa` về `0`, ghi chú ≤ 1000 ký tự), `ReviewQa` (chỉ hồ sơ `CHECKED` → `320`; Đạt → `QA_PASSED`; Không đạt bắt buộc lý do → `321` và ≥ 1 trường sai thuộc cấu hình → `324` / `318` / `311`, sang `QA_FAILED` + `RETURNED`; trả `SubmissionQaLog`), `EnsureBelongsTo` (`319`), `Delete` (xoá mềm) |
| `SubmissionData` | Construction | Giá trị một trường của hồ sơ, không có navigation: `Create` (public cho bulk insert; chỉ gọi qua `Submission.CreateData` hoặc `SubmissionImportDomainService`), `AssignSubmission` (gán `Id` thật sau bulk insert), `FillIfBlank` / `Overwrite` (trả `false` nếu không đổi gì), `ChangeData` (người kiểm tra sửa tay, cho phép xoá trắng, không đổi `IndexGoogleSheet`), `Delete` (xoá mềm) |
| `SubmissionLog` | Construction | Một lần kiểm tra hồ sơ, migration `Add_SubmissionLog`: `Create` (chỉ gọi từ `Submission.Check`), lưu `UserId`, trạng thái cũ / mới, mô tả, ghi chú, số ô đã sửa; `ChangedDatas` JSON cũ → mới từng ô (migration `Add_SubmissionLog_ChangedDatas`, Task 43A) |
| `SubmissionQaLog` | Construction | Một lần chấm QA, migration `Add_SubmissionQa`: `Create` (chỉ gọi từ `Submission.ReviewQa`), lưu `UserId`, `StatusQa` và `StatusCheck` cũ / mới, lý do, mô tả; `CreateWrongFields` (gọi sau khi đã có `Id`, chỉ sinh khi Không đạt) dựng `SubmissionQaLogField` — trường sai, khoá ghép `(SubmissionQaLogId, DocumentFieldId)`, migration `Add_SubmissionQaLogField` |
| `SubmissionUser` | Construction | Người được giao của văn bản, một dòng / `(SubmissionId, Role)`, migration `Add_QaAssignment`: chỉ `Create` (role ngoài `Data` / `QA` → `400`); không xoá mềm, thu hồi = xoá cứng ([../nghiep-vu/18-qa-cham-mau.md](../nghiep-vu/18-qa-cham-mau.md)) |
| `QaSamplingConfig`, `QaReviewerMode`, `QaTicket` | Construction | Thư mục `QaAssignments/`, migration `Add_QaAssignment`: `QaSamplingConfig.Default` (không lưu DB) / `Create` / `Update` (kiểm cỡ mẫu, ngưỡng); `QaReviewerMode.Create` / `ChangeMode` (mode ngoài `MODES` → `400`); `QaTicket`: `Create` (phiếu SAMPLE, 18D), `CreateFull`, `AssignSubmissions` (sinh dòng `SubmissionUser` Role `QA`), `IsAssignedTo`, `IsOpen`, `Pass` / `Cancel` (sai trạng thái → `335`). `QaAssignmentDomainService`: `GetConfigOrDefaultAsync`, `GetModeAsync` (chưa đặt = `FULL`), `EnsureQaReviewerAsync` (`103`, không role QA → `400`), `EnsureQaMemberAsync` (Task 11: QA không là thành viên đang hoạt động của cặp `338`, Leader giao cho QA không do mình quản lý `339`), `GetAccessAsync` / `EnsureManagesPair` (`337`) / `CanSeeTicket` / `EnsureVisibleTicketAsync` (`327`) cho phạm vi Leader, `SelectAssignableAsync` (`400` / `328` / `329` / `331`), `EnsureReviewableAsync` (`334` / `332`), `TryPassFullTicketAsync`, `EnsureDeletableAsync` (`336`, gọi giữa `SubmissionDomainService.GetSubmissionsToDeleteAsync` và `EnsureCheckedDeletable`), static `CalculateSampleSize`, `ValidateStrategy` (kiểm mã + tham số thuật toán, 18D sửa thẳng hàm này); record `QaCandidate`, `QaTicketNode`, `QaAccess`, `QaMember` cùng file |
| `DocumentField` | Construction | `Create` (`FieldType = "string"`, hai cờ hiển thị `true`), `Update` (không đổi `DocumentTypeId`, không đổi thứ tự), `UpdateSetting` (chỉ `IsShow`, `IsChargeable`, `IsFieldOcr`, `FieldNameOcr`; tắt OCR thì giữ `FieldNameOcr` cũ), `ChangeOrderTableView` / `ChangeOrderListView` (mỗi method một cột), `Delete` (xoá mềm, giữ nguyên thứ tự); `DocumentFieldDomainService` kiểm loại văn bản tồn tại, `Field` duy nhất, thứ tự không trùng (tạo = lớn nhất của cả hai cột kể cả trường đã xoá + 1, kéo thả từng cột thì dịch `±1` các trường ở giữa, xoá không đổi thứ tự) |
| `StaffGroup`, `StaffGroupMember`, `ProjectMember`, `AssignmentTicket`, `AssignmentTicketItem` | Operation | Thư mục `StaffGroups/`, `ProjectMembers/`, `Assignments/`, migration `Add_OperationModule` (Task 9). `StaffGroup` `Create` / `Update` / `Delete` / `IsOwnedBy`; `ProjectMember` `Create` (role ngoài `Leader`/`Data`/`QA` → `804`; cột `ManagedByUserId` còn nhưng không ghi / đọc), `ChangeRole`, `Activate` / `Deactivate`, `Remove`; Task 12: `ChangePrice(companyPrice?, actualPrice?, …)` (null = giữ giá cũ, gọi `ProjectMemberDomainService.EnsureValidPrice` → `808`: giá nào có thì 0..100.000.000, thực nhận ≤ công ty khi có cả hai; trả `false` nếu không đổi); `AssignmentTicket.CreateManual` (`Data` / `QA`), `AddDocuments`, `DecreaseDocuments` (về 0 → `CANCELLED`), `Cancel`, `MarkDone`, `EnsureActive` (`816`). Task 13: `AssignmentDomainService` (`PlanAsync` → `AssignmentPlan`, `ResolveBlockErrors`, `ToNodeKey` không phân biệt hoa thường, `CompareNatural`; Task 15 thêm `ResolveRestrictedUserIdAsync`, `EnsureCanViewAsync` / `EnsureCanCheckAsync` (`820` / `826`), `ResolveQaOwnerForCheckedAsync`, `ApplyQaResultAsync` → `QaResultOnEntry`, `TryMarkDoneAsync`); `QaTicket.AddDocuments` dồn vào đợt QA mở. `SubmissionUser` thêm `CreateEntry`, `IncreaseReturnAndShouldRelease` (> 2 lần → về pool), `ChangeTicket`. Task 11: `ProjectMemberDomainService` (`EnsureCanManageAsync` → `OperationAccess(Project, DocumentType, IsAdmin, LeaderUserId)`, mã `303` / `301` / `312` / `818` / `805`; `EnsureCanTouchMember` → `821` khi Leader chạm dòng Leader, Task 13–15 dùng lại; `ResolveSkipReason`, `ResolveGroupMemberRole`, `RevokeHeldDocumentsAsync` thu hồi khi gỡ, lặp luật huỷ phiếu QA 18C vì Operation không gọi domain service Construction) |
| `AiProvider`, `AiModel`, `PromptTemplate`, `PromptFieldConfig`, `ProjectAiConfig` | Ai | Schema `ai`, migration `Add_AiModule` (Task 19). `AiProvider`: `Create` (chuẩn hoá + kiểm R1–R6, R12 → `400`), `Update` (không đổi `Code`), `SetApiKey` / `ClearApiKey`, `GetApiKeyEncrypted` (chưa có key → `906`), `Delete` (xoá luôn key); `AiProviderDomainService`: `EnsureUniqueCodeAsync` (`902`), `EnsureProtocolChangeAllowedAsync` (`904`), `EnsureCanDeactivateAsync` (`905`), `EnsureDeletableAsync` (`903`). `AiModel` (Task 117): `Create` / `Update` kiểm M2–M7 theo giao thức nhà cung cấp truyền vào, `Delete`; `AiModelDomainService`: `EnsureUniqueCodeAsync` (`916`), `EnsureCanDeactivateAsync` / `EnsureDeletableAsync` (`917`). `PromptTemplate.Create` luôn `DRAFT`, `ProjectAiConfig` chỉ `Create` + `Delete`, hành vi thêm ở Task 20–22 ([../nghiep-vu/20-ai-nha-cung-cap.md](../nghiep-vu/20-ai-nha-cung-cap.md)) |
| `Template` | DigitalSignature | Mẫu cấu hình chữ ký (port từ `kssm.be`), migration `Add_DigitalSignature`: `Create`, `Update` (chỉ `Name`, trim), `UpdateConfig` (kẹp độ đậm `40–250`, độ dày nét `0–200`, cỡ chữ `6–24`; màu chuẩn hoá `#RRGGBB`, sai → mặc định / `null`; font ngoài `TemplateConst.DIGITAL_SIGNATURE_FONTS` → `Times New Roman`; `AllowSigningSignedPdf` = cho ký lên PDF đã có chữ ký), `ChangeStampImage` / `RemoveStampImage`, `ChangeWetSignatureImage` / `RemoveWetSignatureImage`, `Delete` (xoá mềm + bỏ link ảnh), `CreatePosition` |
| `TemplatePosition` | DigitalSignature | Khối đặt trên trang PDF, toạ độ theo tỉ lệ `0–1`: `Create` (`Kind` thuộc `TemplatePositionConst.KINDS`, `PageNumber ≥ 1`, khối nằm trọn trong trang, kích thước `> 0`, sai → `602` / `603`), `Delete` (xoá mềm). Chỉ tạo qua `Template.CreatePosition` |
| `SigningBatch` | DigitalSignature | Lô ký (port từ `LoKy` của `kssm.be`), migration `Add_DigitalSignature`, trạng thái `SigningBatchConst`: `Create` (`NEW`), `NameSignedFolder` (bỏ `/`, `\`, ký tự điều khiển, trim; rỗng → `605`), `EnsureOwnedBy` (khác `CreatedBy` → `616`), `LinkProject`, `EnsureAcceptUpload` (lô dự án → `606`), `CreateFile(order, …)` (chỉ khi `NEW`, không thì `607`; `Order` do service truyền = lớn nhất của lô kể cả file đã xoá + 1), `RemoveFile` (lô `SIGNING` → `608`, trừ bộ đếm), `ChangeCertificate` (ngoài `NEW`/`PAUSED`/`FAILED` → `618`), `RequeueFailedFiles`, `Start(sessionThumbprint, pendingFiles)` (`618`/`609`/`619`/`620`/`621`), `Pause` (chỉ `SIGNING` → `622`), `Cancel` (đã `DONE`/`CANCELLED` → `623`), `Complete` (còn file lỗi → `Fail`, không thì `Finish`), `Fail` (chỉ `SIGNING`), `MarkProjectNotified`, `Delete` |
| `SigningBatchFile` | DigitalSignature | Một file trong lô, trạng thái `SigningBatchFileConst`: `Create` (`PENDING`), `StartSigning`, `MarkSigned` (ghi `SignedObjectKey` — bản đã ký lưu trên MinIO, không lên Google Drive như kssm), `MarkFailed`, `ReturnToQueue`, `Retry` (xoá lỗi và kết quả kiểm chữ ký), `GetSignedObjectKey` (chưa `DONE` → `624`), `Delete` (chỉ `PENDING`/`FAILED`, không thì `611`). Chỉ tạo qua `SigningBatch.CreateFile` |
| `PackageSchema` | Packaging | Một cặp (loại gói `PackageConst`, loại metadata `PackageSchemaConst`), migration `Init_Packaging`: chỉ `Create`; `Name` ≤ 31 ký tự vì làm tên sheet Excel |
| `PackageSchemaField` | Packaging | Một phần tử XML trong `<simpledc>` của schema, đúng thứ tự `SortOrder`; kiểu, độ dài, `Requirement` (`REQUIRED`/`OPTIONAL`/`CONDITIONAL` + phần tử, mã điều kiện), `CodeGroup`: chỉ `Create` |
| `PackageCodeValue` | Packaging | Giá trị hợp lệ của trường mã theo `CodeGroup` (`maintenance`, `typeName`…): chỉ `Create`. Cả 3 entity chỉ do seeder ghi, chưa có repository; đọc qua `PackageConfigQuery` ([16](../nghiep-vu/16-dong-goi-cau-hinh.md)). `PackageSession` / `PackageDossier` / `PackageDocument` (Task 65): phiên kiểm, gói, file; `IPackageSessionRepository`, luật thuần ở `PackageSessionDomainService` ([32](../nghiep-vu/32-dong-goi-phien-kiem.md)) |

**Vì sao hành vi nằm trong entity:** setter `private` chỉ có nghĩa khi entity tự cung cấp cách thay đổi. Tách các method này ra class khác
thì setter phải mở `public` — entity thành anemic model, ai cũng gán được `role.Deleted = true` mà quên `DeletedBy`.

## Aggregate

- `Role` là gốc của `RolePermission`; `AppUser` là gốc của `UserRole`.
- Aggregate **không** giữ collection con (không có navigation property, để khỏi đổi schema). Method gốc **sinh ra**
  danh sách con hợp lệ, repository lưu danh sách đó (`ReplacePermissionsAsync`, `AddUserRoles`).

Lưu ý: `RolePermission.Create` / `UserRole.Create` là `public`, nên vẫn tạo được con mà không qua gốc. Quy ước: chỉ
gọi chúng bên trong method của aggregate gốc hoặc seeder; đừng gọi từ service.

## Entity hay domain service?

| Quy tắc cần | Đặt ở | Ví dụ |
|---|---|---|
| Chỉ dữ liệu của chính entity | Method của entity | `Role.Update`, `AppUser.UpdateProfile` |
| Tra cứu dữ liệu khác (qua repository) | Method thường của `<Aggregate>DomainService` | `UserDomainService.EnsureUniqueAsync`, `RoleDomainService.EnsureAllExistAsync` |
| Phép tính thuần, không I/O | Method `static` của **cùng** `<Aggregate>DomainService` | `PermissionDomainService.IsAdmin`, `ProjectDomainService.ClassifyDeadline`, `ProjectMemberDomainService.EnsureValidPrice` (`808`) |

**Một tên duy nhất** (2026-11-10): `Services/` chỉ chứa `<Aggregate>DomainService` — không `*Policy`, `Models/`, `Import/`, `Check/`; tìm luật của X
chỉ mở entity `X` hoặc `XDomainService`. Hàm static gộp vào đặt tên đủ nghĩa (`IsFieldImportMatch`, `CalculateSampleSize`), record trung gian để cùng
file sau class; class chỉ có hàm thuần là `static class`, không đăng ký DI. Không ngoại lệ: kể cả điểm móc thuật toán QA cũng là method `ValidateStrategy`.
`SubmissionImportDomainService` thuần, chạy song song an toàn, dựng `Append/Blank/OverwriteImportPlan` dùng chung verify và import; giữ cả luật file Excel import (đuôi / dung lượng, dựng và kiểm `fileKey` theo người tải, ≤ 100.000 dòng) và luật ghép trường (`MatchFieldHeaders`, `EnsureValidFieldMappingChoices`, `EnsureAllFieldsMapped`, `ApplyStartColumn`, `NormalizeImportValue`, `ResolveOverwriteColumn` — Task 63A / 67, [30](../nghiep-vu/30-import-ghep-truong.md)).
`SubmissionDomainService.BuildCheckPlan` dựng plan kiểm tra hồ sơ (`318` / `311`), static `EnsureCanDelete` (không Admin → `400`, Task 32), `NormalizeExportColumns` chuẩn hoá cột xuất Excel (`400`); `SheetTable`, `SheetRow` ở `domain/Base/Models` (dùng chung mọi module).
Entity **không** giữ repository; domain service nhận repository qua constructor, đăng ký DI dạng class cụ thể.

## Repository interface

- Một repository cho mỗi aggregate; tên method mang nghĩa nghiệp vụ (`GetRoleNamesByUserIdAsync`,
  `CountActiveAsync`), **không** dùng generic repository, **không** lộ `IQueryable`.
- Interface ở domain vì domain service cần tra dữ liệu mà không được biết EF. Implementation ở
  [04-infrastructure-data.md](04-infrastructure-data.md).
- Lưu thay đổi qua `IUnitOfWork.SaveChangesAsync()`; repository không tự `SaveChanges` (ngoại lệ:
  `UserRepository` đi qua `UserManager`, vốn tự lưu).

## Lỗi nghiệp vụ

Domain ném `UserFriendlyException(ErrorCodes.X)` từ shared. Lưu ý: Mã lỗi này cũng là mã API trả về, nên domain
đang biết mã của tầng ngoài — thoả hiệp đã biết; muốn tách thì thêm `DomainException` và map ở api.

> **Tiếp:** [04-infrastructure-data.md](04-infrastructure-data.md) — implement repository, query bằng EF Core.
