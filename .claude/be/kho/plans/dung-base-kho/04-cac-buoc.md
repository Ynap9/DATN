# Các bước thi công, rủi ro, điểm mở

> **Phần 4/4** · trước: [03-auth-ha-tang.md](03-auth-ha-tang.md) · mục lục: [README.md](README.md)

## Các bước

| # | Việc | Xong khi | Giờ |
|---|---|---|---|
| 1 | Solution `kho.be\kho.be.api\kho.be.api.sln` + 6 project, tham chiếu theo phần 1, NuGet cùng phiên bản sh.be | Build project rỗng 0 lỗi | 1 |
| 2 | shared: Constants, HttpRequest, Settings, Utils, `PagingResult`, `ISoftDelted`, `PermissionTreeUtils` | Build 0 lỗi | 3 |
| 3 | domain: entity Auth / Core theo khuôn SMS | Build 0 lỗi | 2 |
| 4 | `KhoDbContext` + override audit + `SqlServerHealthCheck` | Build 0 lỗi | 3 |
| 5 | applications Base: `BaseService`, `MappingProfile`, interface External | Build 0 lỗi | 2 |
| 6 | Service Auth viết lại (User, Role, Permission, thu hồi token) | Build 0 lỗi | 6 |
| 7 | Service Core viết lại (AuditLog, BackgroundTask, Notification, SystemHealth, Jobs) | Build 0 lỗi | 6 |
| 8 | external: Hangfire, SignalR, S3, Mail, Health | Build 0 lỗi | 2 |
| 9 | api: Program.cs, controller, attribute, middleware thu hồi, AuthWorker, jobs định kỳ, Swagger, nlog, launchSettings | Build 0 lỗi, 0 warning mới | 5 |
| 10 | Seeder + user-secrets + migration `InitialCreate` + database update | Đăng nhập `connect/token` được, `/health` Healthy, EF "No changes", đăng xuất rồi token cũ bị 401 | 3 |
| 11 | FE `projects/kho` ([plan FE](../../../../fe/kho/plans/dung-base-kho-fe/README.md)) | `build:kho` + `build:admin` sạch; đăng nhập, người dùng / vai trò / quyền / nhật ký / tác vụ nền chạy trên 4300 | 8 |
| 12 | Module thử khung: thu nộp gói SIP (**làm sau khi base được duyệt**) | Tải zip, có bản ghi, tác vụ nền xong, thông báo realtime | 8 |
| 13 | Dockerfile API + FE, nginx, compose | `docker build` cả hai đạt | 2 |
| 14 | Tài liệu `.claude/be/kho/architecture/`, `.claude/fe/kho/`, sửa skill `task-workflow` / `write-markdown`, `.gitignore` | Theo checklist write-markdown | 3 |
| 15 | Chốt: build `kho.be.api.sln`, build `sh.be.api.sln` (không bị đụng), `build:admin`, `build:kho`; báo phần chưa kiểm | Sạch; người dùng duyệt rồi mới commit | 1 |

Đợt này: bước 1–11, 13–15, khoảng 47 giờ.

## Module thu nộp gói SIP (bước 12, làm sau)

- Entity `thunop.GoiNop`: MaGoi, TenGoi, CoQuanNop, ObjectKey, KichThuoc, Sha256, TrangThai (Mới tải / Đang kiểm / Hợp lệ sơ bộ / Lỗi),
  KetQuaKiemJson, BackgroundTaskId, audit field.
- API `POST api/v1/thu-nop/goi-nop` (multipart, stream thẳng MinIO `sip/{yyyy}/{guid}.zip`, tính SHA-256 khi stream), paging, chi tiết, xoá.
- Tác vụ nền kiểm cấu trúc (queue `import`): mở zip dạng stream, chặn zip-slip và zip bomb (trần tổng giải nén, trần số entry), có `METS.xml` ở gốc.
- FE danh sách + dialog tải lên + chi tiết kết quả, dùng data-table và background-task-detail-dialog.
- Mục đích: thử đủ khung (entity khuôn mới, migration thứ hai, quyền, MinIO, Hangfire, SignalR, AuditLog). Kiểm METS / XSD / EAD đầy đủ là KHO-14,
  làm theo 5 bước bắt buộc của [dong-goi/README.md](../../../sh/dong-goi/README.md).

## Rủi ro và bẫy

| Mã | Bẫy | Cách chặn |
|---|---|---|
| B1 | Cookie trùng tên admin / kho trên localhost → đăng xuất lẫn nhau | Tên cookie riêng; đừng dùng lại hằng sh.be |
| B2 | Hangfire chung DB với sh.be → tranh job | DB riêng |
| B3 | Alias `@/*` của tsconfig gốc trỏ admin → IDE gợi ý import nhầm | Kiểm bằng `npm run build:kho`, không tin IDE |
| B4 | Sửa `lib-components` / `projects/shared/assets` cho kho làm hỏng admin | Build cả hai app trước khi báo xong |
| B5 | Chép nguyên `SeedUser` / `AuthWorker` là chép mật khẩu / secret cứng | Đọc từ cấu hình |
| B6 | Log ghi vào thư mục trong repo | Ghi ra ngoài repo hoặc `${basedir}/Logs`, thêm vào `.gitignore` |
| B7 | `EnsureCreatedAsync` xung đột migration | Dùng `MigrateAsync` |
| B8 | Giữ `HasQueryFilter` thì xoá cứng theo khoá ghép cũng bị lọc | Xoá cứng `RolePermission` / `UserRole` gọi `IgnoreQueryFilters()` |
| B9 | `AppUser.Id` là string, e.huce để `CreatedBy` int | `CreatedBy` / `DeletedBy` kiểu string |
| B10 | Bỏ `UseRequestLocalization` invariant → parse số / ngày lệch theo máy chủ | Giữ nguyên |
| B11 | Gói SIP 87 MB–1 GB | Tăng `MaxRequestBodySize`, stream, trần qua cấu hình (bước 12) |
| B12 | Hai bản code trôi khác nhau theo thời gian | Tài liệu kho ghi nguồn gốc từng phần |

## Điểm mở (không chặn base)

- Ký số tại kho (KHO-22).
- Bỏ hẳn client `sh-thi-cong` và nút "Nộp vào kho" (KHO-13), chốt 11/12: gói SIP nghiệm thu xong giao cho kho, kho tự import.
- Quét virus gói nộp (ClamAV, KHO-14).
- Phạm vi nghiệp vụ kho cho mốc 17/01/2027 (mục M3-G04 của báo cáo tiến độ) vẫn chưa chốt.
