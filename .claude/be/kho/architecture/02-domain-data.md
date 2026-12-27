# Domain và Data

> **Phần 2/10** · trước: [01-tong-quan.md](01-tong-quan.md) · tiếp: [03-applications.md](03-applications.md) · mục lục: [README.md](README.md)

## Entity

```csharp
[Table(nameof(GoiNop), Schema = DbSchemas.ThuNop)]
[Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(GoiNop)}")]
public class GoiNop : ISoftDelted
{
    [Key][DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    [MaxLength(250)] public string TenGoi { get; set; } = String.Empty;
    // ... CreatedBy, CreatedDate, Deleted, DeletedDate, DeletedBy (string? / DateTime? / bool)
}
```

- Thuần dữ liệu: setter public, không FK, không navigation, không method nghiệp vụ.
- `ISoftDelted` nằm ở `kho.be.shared/Interfaces`. `CreatedBy` / `DeletedBy` là `string?` vì `AppUser.Id` là chuỗi.
- Schema lấy từ `DbSchemas`: `auth`, `core`, `hangfire`, `kyso` (ký số), `donggoi` (đóng gói), `danhmuc` (danh mục), `baoquan` (bảo quản), `sudung` (sử dụng); khai sẵn
  `thunop`, `huy`.
- Bảng Identity / OpenIddict giữ `dbo` và kiểu khoá mặc định.

| Entity | Ghi chú lệch khuôn |
|---|---|
| `AppUser` | Kế thừa `IdentityUser` (Id chuỗi); không query filter để còn tra tên người đã xoá |
| `Permission` | Khoá chính `Key` (chuỗi) như sh.be: FE và `RolePermission` tham chiếu theo key |
| `RolePermission`, `UserRole` | Khoá ghép, khai trong `KhoDbContext` |
| `AuditLog` | Id `long`, không xoá mềm (chỉ ghi thêm) |
| `PreservationEvent` (`baoquan`) | Sự kiện PREMIS của hồ sơ / văn bản: Id `long`, chỉ ghi thêm, không xoá mềm, `AgentUserId` null = hệ thống, `EventId` là mã sự kiện ghi trong PREMIS |
| `BackgroundTask`, `UserNotification` | Không xoá mềm, job dọn xoá cứng sau 30 ngày |
| `Template`, `TemplatePosition`, `SigningBatch`, `SigningBatchFile` (`kyso`) | `SigningBatchFile` không có `DocumentId` (chỉ lô dự án của sh dùng) |
| `PackageSchema`, `PackageSchemaField`, `PackageCodeValue` (`donggoi`) | Unique có lọc `[Deleted] = 0`, tên index khai trên entity |
| `PackageSession`, `PackageDossier`, `PackageDocument` (`donggoi`) | Phiên kiểm / dựng gói, dọn theo `PackageSessionCleanupJob` |
| `Agency`, `AgencyUser` (`danhmuc`) | Cơ quan nộp và tài khoản gắn cơ quan; `Agency.LastDueRemindedDate` ngày job nhắc hạn nộp lưu trữ lịch sử gần nhất ([10-4](10-4-thu-nop-ho-so-qua-trinh.md)); unique có lọc trên `Code` và `UserId`. Không có API xoá cơ quan |
| `Fonds`, `FondsGroup` (`baoquan`) | Phông / công trình / sưu tập và cây nhóm phân loại 3 cấp (`ParentId`, `Level`, `SortOrder`); nhóm "Chưa phân loại" `IsSystem`. Số thứ tự nhóm không lưu. Unique `Fonds.Code` có lọc `[Deleted] = 0` |
| `Accession`, `AccessionPackage` (`baoquan`) | Lần nộp và từng ZIP của nó; `Accession.RegistrationId` nối lần nộp thu nộp, gói thu nộp thêm `FromNo`/`ToNo`, `BackgroundTaskId`, `ErrorsJson`/`WarningsJson`, số hồ sơ / văn bản. `RequestId` unique (gửi lại không tạo lần mới); `AccessionNo` đếm theo cơ quan nộp, null khi mọi ZIP lỗi, unique có lọc `(AgencyId, AccessionNo) IS NOT NULL`; `ResultJson` giữ lỗi / cảnh báo từng ZIP |
| `ArchiveDossier`, `ArchiveDocument` (`baoquan`) | Hồ sơ lưu trữ (18 cột TT05, `SipObjid` OBJID gói nộp (hồ sơ nạp trước 2026-12-26 trống), `AipSha256`, `AipSealedDate`, trạng thái Đang lưu / Chờ xử lý trùng / Xem xét hủy / Không tiếp nhận / Chờ duyệt (gói thu nộp) / Đã hủy (GT-B, giữ dòng đặc tả, tệp đã xoá), `FileCode` KHÔNG unique, cờ `AipOutdated`, `AccessionPackageId` gói nguồn, `Kind` hồ sơ / gói tài liệu, `Source`) và văn bản (`DocId`, `OrderNo`, PDF trên MinIO, `Sha256`, `Warning` khi docCode lệch dạng) |
| `ArchiveDocumentData` (`baoquan`) | Giá trị từng trường của văn bản. Không xoá mềm, không query filter (sửa là xoá cứng dòng con). `ShortValue` = 450 ký tự đầu để index `(FieldId, ShortValue)` vì khoá index tối đa 1700 byte; `DateValue` / `NumberValue` cho lọc khoảng |
| `ArchiveEditLog` (`baoquan`) | Mỗi lần lưu đặc tả hồ sơ / văn bản một dòng: `Kind` Sửa / Khôi phục (`RestoreOfId`) / Chuyển nhóm / Giữ lại, `ChangesJson` giữ cả giá trị THÔ (để khôi phục) và chuỗi hiện ("01 · Vĩnh viễn", tên mã có thể đổi sau). Dòng "Giá trị ban đầu" không lưu, API dựng từ ngày tạo |
| `Topic`, `TopicDossier` (`baoquan`) | Chuyên đề và tham chiếu hồ sơ (một hồ sơ thuộc nhiều chuyên đề). Unique có lọc `[Deleted] = 0` trên `Topic.Name` và (`TopicId`, `DossierId`); `TopicDossier` không có cột Modified* (chỉ thêm / xoá mềm) |
| `DocumentFileLink` (`baoquan`) | Hồ sơ gốc của một tệp (`FondsId`, `Sha256`) có ở nhiều hồ sơ cùng phông: `OriginalDossierId`, `OriginalDocumentId`, `Reason`. Unique có lọc `[Deleted] = 0` trên (`FondsId`, `Sha256`); đổi gốc thì xoá mềm dòng cũ, thêm dòng mới (giữ lịch sử) |
| `IntegrityCheckPlan`, `IntegrityCheckRun`, `IntegrityCheckError` (`baoquan`) | Kiểm tra tài liệu TT05 Đ29: kế hoạch năm (`FondsIds` chuỗi Id cách dấu phẩy, unique có lọc `[Deleted] = 0` trên `Year`), đợt kiểm (thiết bị, số đếm, `LastDossierId` để chạy lại tiếp, `Proposal`), lỗi (Id `long`, loại 1–4, địa chỉ lưu trữ, trạng thái khắc phục; không xoá mềm) |
| `StorageMedium` (`baoquan`) | Sổ phương tiện lưu trữ: loại, mục đích, độ bền năm hoặc ngày hết, trạng thái, `ReplacedById` (Id thuần); xem [08-module-luu-tru.md](08-module-luu-tru.md) |
| `SignatureCheckItem` (`baoquan`) | Kết quả kiểm chữ ký số: mỗi chữ ký một dòng gắn `BackgroundTaskId` (một lượt = một tác vụ nền), Id `long`, không xoá mềm; xem [08-3](08-3-luu-tru-kiem-chu-ky.md) |
| `BackupRun`, `BackupIncident` (`baoquan`) | Lượt sao lưu (loại, cách chạy, trạng thái, nhịp sống `HeartbeatDate`, số đếm, thư mục / manifest / `.bak` trên bộ thứ hai, `BaseRunId`, phần biên bản, `PurgedDate`; unique có lọc `[Status] = 1 AND [Deleted] = 0` chỉ cho một lượt Đang chạy) và sự cố (nguyên nhân, lượt phục hồi, kết quả từng tệp `RestoreDetailJson`, phục hồi CSDL ngoài hệ thống); xem [08-2](08-2-luu-tru-sao-luu.md) |
| `SearchOutbox`, `DocumentPageText` (`baoquan`) | Hàng đợi hồ sơ cần cập nhật lên OpenSearch; chữ từng trang văn bản (`Source` theo `SearchIndexConst`, duy nhất theo văn bản + trang). Không xoá mềm: xong / huỷ thì xoá cứng |
| `SearchKeywordLog` (`sudung`) | Từ khoá đã tìm kèm người tìm, tách cán bộ / độc giả (`Audience`), giữ 12 tháng, xem [19](19-tim-toan-van.md) |
| `PublishRequest`, `PublishRequestDossier` (`sudung`) | Đề xuất công bố và từng hồ sơ trong đó (mức, khoanh vùng cũ / mới, kết quả áp). Xem [09-module-su-dung.md](09-module-su-dung.md) |
| `SubmissionRegistration`, `SubmissionCatalogItem`, `SubmissionStatusHistory` (`thunop`) | Đăng ký nộp, dòng mục lục, lịch sử trạng thái chung của thu nộp (Id `long`, không xoá mềm); `SubmissionAttachment` tài liệu kèm theo; `SubmissionRegistration.HandoverJson` phần nhập của biên bản thu nộp trực tiếp; `ReceivedDate` / `ReceivedBy` / `ApprovalDeadline` / `SubmittedForApprovalDate` / `ReportJson` của bước tiếp nhận; `SubmissionDocumentReview` (xoá mềm) kết quả Đạt / Không đạt từng văn bản, dòng `DocumentId` null là Không đạt cả hồ sơ; `ArchiveDossier.DuplicateDecision` lựa chọn trùng của hồ sơ Chờ duyệt; `DecisionNo` / `DecisionDate` / `ApprovedBy` / `ApprovedDate` / `ReturnObjectKey` của bước phê duyệt, `SubmissionMinutes` (xoá mềm) văn bản phê duyệt + bản ký + `InputJson`; `ReportedDate` ngày gửi báo cáo QLNN. `Code` unique có lọc `[Code] IS NOT NULL`. Xem [10-module-thu-nop.md](10-module-thu-nop.md) |
| `BusinessRule`, `HolidayRule`, `HolidayYear`, `Holiday` (`danhmuc`) | Quy tắc hạn / giới hạn (`Value` số; dòng `IsSystemSetting` nhóm `HOLIDAY` giữ cài đặt sinh lịch ở `TextValue`), quy tắc ngày lễ dương / âm, trạng thái lịch từng năm, dòng Lễ / Nghỉ bù / Làm bù (`FromDate`, `ToDate` kiểu `date`). Unique có lọc trên `BusinessRule.Code`, `HolidayYear.Year` |
| `DisposalListItem`, `DisposalProposal`, `DisposalProposalItem` (`huy`) | Danh mục hết giá trị, đề nghị huỷ và từng dòng của đề nghị; xem [11](11-module-huy.md), [11-2](11-2-huy-de-nghi.md) |
| `FormTemplate` (`danhmuc`) | 12 biểu mẫu in (4 mẫu TT05 PL VII, 8 mẫu kho soạn). Chỉ lưu ô chữ sửa được ở `TextValuesJson` (khoá theo nguồn, `FormTemplateConst.TextKeysOf`); bố cục, trường số liệu, căn cứ nằm trong code. Unique có lọc trên `Code` |
| `DocumentType`, `DocumentField` (`danhmuc`) | 32 loại văn bản theo bảng mã typeName, trường động của từng loại. Trường TT05 (`Source = 1`) chỉ giữ tên hiển thị, thứ tự, 3 cờ; kiểu / độ dài / nhóm mã / bắt buộc đọc từ `PackageSchemaField` SIP_hoso văn bản lúc trả API. `DataType`, `MaxLength` chỉ có ở trường nội bộ (`Source = 2`). Unique có lọc `[Deleted] = 0` |

## KhoDbContext

- Kế thừa `IdentityUserContext<AppUser>`, gọi `modelBuilder.UseOpenIddict()`.
- Entity có xoá mềm: `HasQueryFilter(e => !e.Deleted)`, `Deleted` mặc định `false`, `CreatedDate` mặc định `getdate()`.
- `BackgroundTask.ExclusiveKey`: unique có lọc `[ExclusiveKey] IS NOT NULL`.
- Override `SaveChanges(bool)` / `SaveChangesAsync(bool, ct)`: thêm mới thì điền `CreatedBy` / `CreatedDate`; đổi `Deleted = true` thì
  điền `DeletedBy` / `DeletedDate`. Người làm lấy từ claim của request (`IHttpContextAccessor`), chỉ điền chỗ còn trống.

Bẫy: xoá cứng hay thêm lại dòng khoá ghép (`RolePermission`, `UserRole`) phải dùng `IgnoreQueryFilters()`. Dòng đã xoá mềm vẫn giữ
khoá, bỏ qua thì lần thêm sau báo trùng khoá chính.

Bẫy: `IgnoreQueryFilters()` bỏ lọc của **cả câu truy vấn**, không chỉ bảng gọi nó. Gắn vào một bảng join thì bảng chính cũng hiện
lại dòng đã xoá mềm (danh sách lô ký từng ra lô đã xoá, bảng hồ sơ của chuyên đề từng ra tham chiếu đã bỏ). Cần đọc dòng đã xoá
của bảng phụ thì tách truy vấn riêng, hoặc lọc tường minh `!x.Deleted` cho mọi bảng còn lại trong câu.

Bẫy: `ExecuteUpdate` / `ExecuteDelete` chạy thẳng xuống DB, không qua `SaveChanges`, nên không được điền audit field.

## Migration

```bash
dotnet ef migrations add <Ten> --project kho.be/kho.be.infrastructure.data --startup-project kho.be/kho.be.api
dotnet ef database update --project kho.be/kho.be.infrastructure.data --startup-project kho.be/kho.be.api
dotnet ef migrations has-pending-model-changes --project kho.be/kho.be.infrastructure.data --startup-project kho.be/kho.be.api
```

Khởi động API gọi `Database.MigrateAsync()` rồi mới seed. Không dùng `EnsureCreated`.

Lưu ý: gỡ conflict migration lúc gộp nhánh chỉ được gộp `KhoDbContextModelSnapshot.cs`, không xoá / tạo lại migration đã commit →
lần gộp 21/12 thay `20261221090116_Add_UsageInfoRequest` + `20261221093207_Add_TrackingReminder` bằng bản gộp
`20261221165625_Add_UsageInfoRequest_TrackingReminder` (cùng 16 thao tác) nên DB đã áp 2 bản cũ không khởi động được
("Column names … 'CatalogFields' … specified more than once") → DB nào đã áp 2 bản cũ thì chạy một lần đoạn dưới rồi mới chạy API:

```sql
IF EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = '20261221090116_Add_UsageInfoRequest')
   AND EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = '20261221093207_Add_TrackingReminder')
   AND NOT EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = '20261221165625_Add_UsageInfoRequest_TrackingReminder')
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    SELECT '20261221165625_Add_UsageInfoRequest_TrackingReminder', ProductVersion
    FROM __EFMigrationsHistory WHERE MigrationId = '20261221093207_Add_TrackingReminder';
    DELETE FROM __EFMigrationsHistory
    WHERE MigrationId IN ('20261221090116_Add_UsageInfoRequest', '20261221093207_Add_TrackingReminder');
END
```

## Seeder (`Persistence/Seeder`)

| Seeder | Việc |
|---|---|
| `SeedRole` | Thêm `SuperAdmin`, `KhoAdmin` (`IsSystem = 1`) và 6 vai trò nghiệp vụ còn thiếu; trả tên vai trò vừa thêm |
| `SeedPermission` | Đồng bộ bảng `Permission` theo danh sách trong code: thêm, sửa, xoá cứng key lỗi thời; trả key vừa thêm |
| `SeedUser` | Tạo admin từ `Seed:Admin:*`, gắn `SuperAdmin`; đã có thì giữ nguyên, không đổi mật khẩu |
| `SeedRolePermission` | `SuperAdmin` và `KhoAdmin` nhận mọi quyền còn thiếu; vai trò nghiệp vụ nhận quyền mặc định theo luật |
| `SeedSigningTemplate` | Tạo mẫu chữ ký TT05 khi chưa có, đồng bộ lại vị trí mẫu TT05 |
| `SeedPackaging` | Nạp lược đồ trường và bảng mã đóng gói từ `PackagingSeedData` |
| `SeedDocumentType` | Chạy sau `SeedPackaging`: thêm loại văn bản còn thiếu theo bảng mã typeName, mỗi loại đủ 21 trường văn bản SIP_hoso, thứ tự / cờ mặc định ở `DocumentTypeConst`; không sửa cái quản trị đã đổi |
| `SeedFormTemplate` | Thêm mẫu còn thiếu theo `FormTemplateConst.DEFINITIONS`, ô chữ lấy `TEXT_DEFAULTS` (họ tên người ký để trống); không sửa mẫu quản trị đã đổi |
| `SeedBusinessRule` | 13 quy tắc + 3 cài đặt sinh lịch thêm theo mã còn thiếu; 8 quy tắc ngày lễ chỉ nạp khi bảng còn trống (quản trị đổi tên thì không còn khoá để so) |

Thêm quyền mới: khai key ở `PermissionConstants`, thêm dòng vào `SeedPermission.DefaultPermissions`. Lần khởi động sau, quyền tự vào
DB, tự cấp cho hai vai trò quản trị, và cấp cho vai trò nghiệp vụ nào có luật khớp key đó.

Lưu ý: vai trò nghiệp vụ chỉ nhận quyền mặc định một lần (khi vai trò vừa tạo hoặc key vừa thêm). Quản trị gỡ quyền ở màn Vai trò thì
lần khởi động sau không cấp lại; đừng "sửa" thành cấp mọi lần, sẽ đè lựa chọn của quản trị.
