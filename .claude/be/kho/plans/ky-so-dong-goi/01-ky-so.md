# 01 — BE ký số sang kho

Nguồn chép: `sh.be/.../Module/DigitalSignature` và `sh.be.infrastructure.external/DigitalSignature`. Luật: `.claude/be/sh/nghiep-vu/09`, `10`,
`.claude/be/sh/ky-so/`.

## Bảng (schema `kyso`, 1 migration)

| Bảng | Cột so với sh |
|---|---|
| `Template`, `TemplatePosition` | Y sh |
| `SigningBatch` | Bỏ `ProjectId`, `ProjectName`, `IsProjectNotified` |
| `SigningBatchFile` | Bỏ `DocumentId` (chỉ lô dự án dùng); `SourceObjectKey` luôn có; giữ `SourceSha256` |

Entity thuần dữ liệu theo kho: public setter, `[Table(Schema = DbSchemas.KySo)]`, `[Index]`, `ISoftDelted`, không FK / navigation.
Luật trạng thái đang nằm ở method entity / `SigningBatchDomainService` / `TemplateDomainService` (`Start`, `Pause`, `Cancel`,
`EnsureConfigured`, `CreateArchiveSignaturePosition`, dựng key...) chuyển vào service tương ứng, giữ y điều kiện và mã lỗi.

## Service (`kho.be.applications/Module/DigitalSignature`)

| Service | Ghi chú khi bê |
|---|---|
| `TemplateService` | Truy vấn `_khoDbContext` trực tiếp; transaction chỉ ở `Create` / `UpdateConfig` (nhiều bảng); ảnh lưu riêng tư (K-3) |
| `SigningBatchService` | Bỏ `CreateFromProject`, `FindSignableProjects`, nhánh dự án ở `Delete` / `Start`; K-1, K-2, K-4; `GetFileNames` giữ cho FE bỏ trùng tên |
| `SigningRunner` | Singleton + hosted như sh; mỗi bước mở scope lấy `KhoDbContext`; `ExecuteUpdate` thay repository (`Claim`, `MarkSigned`, `MarkFailed`, `PauseInterrupted`) |
| `SignatureToolService`, `PluginService`, `ByteBudget` | Chép gần nguyên |

Async: runner, ký, TSA / OCSP, MinIO là thư viện async nên giữ async. CRUD mẫu chữ ký, danh sách, chi tiết lô dùng đồng bộ.

## Job

| Job | Khi bê |
|---|---|
| ZIP bản ký | Handler `IBackgroundTaskHandler` kind `SIGNING_BATCH_ZIP`, `RefType = SIGNING_BATCH`, `RefId = id lô` (K-6); bỏ `FindJob` Hangfire |
| Dọn lô NEW bỏ dở 7 ngày | Recurring job qua `RecurringJobRegistrar` |

## External (`kho.be.infrastructure.external/DigitalSignature`)

Chép nguyên `Base/*` (`PdfPreparer`, `PdfRevisionReader`, `PdfAppearanceBuilder`, `PdfSignatureReader`, `CmsBuilder`...) và
`Implements/*` (`CertificateValidator`, `PdfSigner`, `Revocation`, `SignatureValidator`, `SigningEvidence`, `SigningQueue`,
`Timestamp`), chỉ đổi namespace. Kèm `PluginSetupExternal`, `SampleFileExternal`, font Times New Roman, file mẫu, thư mục setup plugin.
Gói NuGet thêm vào `kho.be.infrastructure.external.csproj` đúng bản sh đang dùng.

Lưu ý: `IFileStorageExternal` của kho không có `DownloadAsync` / `UploadAsync` công khai. Thêm `DownloadAsync` (byte) vào base
kho như sh (đã duyệt); không thêm `UploadAsync` công khai, mọi file ghi bằng `UploadPrivateAsync`.

## Hằng, cấu hình, quyền

- `kho.be.shared/Constants/DigitalSignature/*` chép từ sh, bỏ hằng dự án; mã lỗi `5xxx`.
- `DigitalSignatureSettings`, `PluginSettings` vào `kho.be.shared/Settings`, khai trong `appsettings*.json` của kho (chứng thư CA Ban Cơ yếu, TSA).
- `PermissionConstants` + `SeedPermission`: Template View / Create / Update / Delete, SigningBatch View / Create / Sign / Delete, Verify.
- Seed mẫu chữ ký mặc định (`SeedSigningTemplate`) chạy như sh.

## Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Runner giữ lô trong RAM, chạy 1 instance | Như sh; kho cũng 1 instance |
| Hai web cùng gọi một plugin trên máy | Plugin cấp phiên theo origin, không lẫn |
