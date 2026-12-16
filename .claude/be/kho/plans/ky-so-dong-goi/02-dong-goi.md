# 02 — BE đóng gói TT05 sang kho

Nguồn chép: `sh.be/.../Module/Packaging`, `sh.be.infrastructure.external/Storage/PackageArchiveExternal`, `PackageXmlBuilder`,
`DataReader/PackageFileInspectExternal`. Luật: `.claude/be/sh/nghiep-vu/16`, `32`, `33` và `.claude/be/sh/dong-goi/01`–`11`.
Không thêm, bớt hay đổi luật TT05 nào: mọi luật kiểm và cấu trúc gói giữ y sh, nguồn của từng luật đã ghi ở các file trên.

## Bảng (schema `donggoi`, 1 migration)

| Bảng | Khi bê |
|---|---|
| `PackageSchema`, `PackageSchemaField`, `PackageCodeValue` | Y sh; seed `PackagingSeedData` (20 schema, 333 trường, 82 mã) chép nguyên |
| `PackageSession`, `PackageDossier`, `PackageDocument` | Y sh, không cột nào gắn dự án |

Entity thuần dữ liệu; luật ở method entity và `PackageSchemaDomainService` / `PackageSessionDomainService` chuyển vào service.

## Service (`kho.be.applications/Module/Packaging`)

| Service | Ghi chú khi bê |
|---|---|
| `PackageConfigService` | Dropdown / phân trang / tải mẫu Excel; đồng bộ, chỉ đọc |
| `PackageSessionService` | Tạo phiên, tải file theo đợt, bắt đầu kiểm, tiến độ, kết quả, huỷ, `VerifyFromJob`; gộp luật kiểm `BuildVerifyPlan`, `ValidateRow`, `MatchSheetColumns`, `CheckUploadFile` vào service (đã chốt) |
| `PackageBuildService` | Dựng gói, tiến độ, danh sách ZIP kèm link 1 giờ, `BuildFromJob`; lấy `UserName` người dựng từ `_khoDbContext.Users` |

Khi bê sửa hai chỗ review:
- **D-1.** Đưa câu lỗi viết thẳng trong code vào `PackageSessionConst` / `PackageBuildConst`, chữ giữ nguyên.
- **D-2.** Chốt `Finish` / `FinishBuild` bằng `ExecuteUpdate ... Where Status = running`, để phiên vừa huỷ không bị ghi đè.

Lưu ý: `PackageSessionService` gộp xong dài khoảng 900 dòng. Chia theo `#region` (tải lên / kiểm / luật ô), không tách lớp.

## Job

| Job | Khi bê |
|---|---|
| `PACKAGE_VERIFY`, `PACKAGE_BUILD` | Handler `IBackgroundTaskHandler` của kho, `RefType = PACKAGE_SESSION`, `RefId = id phiên`, khoá độc quyền theo phiên như sh |
| `PackageSessionCleanupJob` | Recurring qua `RecurringJobRegistrar`, dọn phiên quá `ExpiredDate` |

## Phụ thuộc kho chưa có

| Thứ cần | Ở sh nằm | Cách bê |
|---|---|---|
| Đọc Excel (`IExcelReaderExternal`, `SheetTable`, `SheetRow`) | `DataReader/ExcelReaderExternal` + `DataReaderExternalBase` | Chép phần đọc `.xlsx` sang `kho.be.infrastructure.external/DataReader` |
| `NormalizeImportValue` | `SubmissionImportDomainService` (Construction) | Chép hàm vào `PackageSessionService` (kho không có Construction) |
| Soi PDF có chữ ký / PDF/A | `PackageFileInspectExternal` dùng `PdfSignatureReader` của ký số | Làm sau ký số để dùng chung `DigitalSignature/Base` |
| Mẫu Excel tải về | `SampleFileExternal` | Chép cùng đợt ký số |

## External

- `PackageArchiveExternal`, `PackageXmlBuilder`: dựng METS / EAD / PREMIS / `schemas/`. Chép nguyên, chỉ đổi namespace. XSD lấy từ
  `sh.be.infrastructure.external/Storage/Files/*.xsd`, chép sang kho và khai `EmbeddedResource` như sh.
- `PackagingSettings` (`SoftwareName`, `SoftwareVersion` ghi vào PREMIS agent) khai trong `appsettings` của kho. sh để
  "Thi công số hoá", kho để `Kho lưu trữ số` / `1.0.0`.

## Hằng, quyền

- `kho.be.shared/Constants/Packaging/*` chép từ sh; mã lỗi `6xxx`.
- Quyền: `Function.Packaging.Config.View`, `Function.Packaging.Package.Build`, menu `Menu.Packaging.Config`,
  `Menu.Packaging.Package`, giữ y chuỗi sh.
