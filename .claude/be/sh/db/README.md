# Lệnh migration và cập nhật database

> Chạy ở thư mục gốc repo. Đổi schema phải hỏi trước (skill `task-workflow`). Chi tiết: [architecture/04-infrastructure-data.md](../architecture/04-infrastructure-data.md).

```bash
dotnet ef migrations add <Ten> --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api --output-dir Migrations/<Auth|Core|Construction|DigitalSignature|Packaging|Operation|Ai>
dotnet ef migrations has-pending-model-changes --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api
dotnet ef database update --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api
dotnet ef migrations remove --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api
```

Thứ tự: `add` → xem lại file sinh ra → `database update` (dùng connection string `SO_HOA_DB` của `sh.be.api`); `remove` chỉ gỡ migration **chưa** update vào DB.

Lưu ý: `migrations remove` nối vào database để kiểm migration đã áp chưa; máy không tới được SQL Server thì lệnh treo tới hết thời gian chờ. Migration vừa `add` mà sai (chưa update DB) thì xoá tay hai file `.cs` / `.Designer.cs` và `git checkout` `ShDbContextModelSnapshot.cs`, rồi `add` lại.

Cần `dotnet-ef` đúng bản EF của dự án: `dotnet tool install --global dotnet-ef --version 9.0.8`.

`Add_OperationModule` (`Migrations/Operation/`, Task 9) phải chạy **sau** `Add_QaAssignment` (bảng `SubmissionUser`): tạo schema `operation`,
7 bảng và đúng 1 index `IX_Submission_ProjectId_DocumentTypeId_Box_ProfileRange` trên `construction.Submission`, không thêm cột.
Hồ sơ cũ không có dòng `SubmissionUser` = chưa giao, không cần script dữ liệu.

`Update_ProjectMember_Price` (`Migrations/Operation/`, Task 12) chạy sau `Add_OperationModule`: thêm `CompanyPrice` / `ActualPrice`
`decimal(18,2)` NULL vào `operation.ProjectMember`, bỏ `operation.ProjectMemberPrice` và `operation.ProjectPriceDefault`. Dữ liệu trong hai bảng cũ bị mất khi migrate.

`Add_SoftDelete_ProjectDependents` (`Migrations/Construction/`, Task 29) chạy sau `Update_ProjectMember_Price`: thêm `Deleted` (mặc định `0`) /
`DeletedBy` / `DeletedDate` cho `SubmissionUser`, `ProjectDeadlineNotification`, `AssignmentTicket`, `AssignmentTicketItem`; index unique
`SubmissionUser (SubmissionId, Role)` và index mail đã gửi lọc thêm `[Deleted] = 0`. Dòng cũ nhận `Deleted = 0`, không cần script dữ liệu.

`Update_PromptFieldConfig_OutputKey` (`Migrations/Ai/`, Task 21) chạy sau `Add_AiModule`: nới `ai.PromptFieldConfig.OutputKey` từ `nvarchar(100)`
lên `nvarchar(450)` (trần khoá index SQL Server), EF xoá rồi tạo lại index unique `(PromptTemplateId, OutputKey)`. Không mất dữ liệu; `Down` thu hẹp lại thì có thể cắt chữ.

`Add_SubmissionLog_ChangedDatas` (`Migrations/Construction/`, Task 43A) chạy sau `Update_PromptFieldConfig_OutputKey`: chỉ thêm cột
`construction.SubmissionLog.ChangedDatas` `nvarchar(max)` NULL. Log cũ giữ `null` (không backfill), không cần script dữ liệu.

`Add_Submission_PageCount` (`Migrations/Construction/`, Task 62) chạy sau `Add_SubmissionLog_ChangedDatas`: chỉ thêm cột `construction.Submission.PageCount` `int` NULL
(`null` = chưa có số trang, có số thì từ 1 đến 100000; ghi khi import Thêm mới có cột Số trang, Task 62). Văn bản cũ giữ `null`, không cần script dữ liệu.

`Add_BackgroundTask` (`Migrations/Core/`, Task 90) chạy sau `Add_DocumentEnum`: chỉ tạo bảng `core.BackgroundTask` (21 cột, không FK) và 2 index unique —
`(CreatedByUserId, RequestId)` chống gửi trùng, `ExclusiveKey` lọc `[ExclusiveKey] IS NOT NULL` (khoá độc quyền chỉ giữ khi tác vụ chưa xong). Không đụng bảng cũ.
`Add_UserNotification` (`Migrations/Core/`, Task 91) chạy sau `Add_BackgroundTask`: chỉ tạo bảng `core.UserNotification` (13 cột, không FK) và index
`(UserId, IsRead, CreatedDate)` cho danh sách / đếm chưa đọc của từng người. Không đụng bảng cũ.

`Add_Signing_Evidence` (`Migrations/DigitalSignature/`) chạy sau `Add_DigitalSignature`: thêm `Template.Kind` `int` NOT NULL mặc định `2` (mẫu cũ thành "Văn bản thường");
`SigningBatch.CertificateSerialNumber` / `CertificateSubject` / `CertificateIssuer` (NULL, ghi khi mở phiên); `SigningBatchFile.SourceSha256` / `SignedSha256` `char(64)` NULL (HOA),
`OcspProducedAt` `datetime2` NULL, `PadesLevel` `nvarchar(10)` NULL. File đã có trước migration giữ `null`, không cần script dữ liệu.

`Add_Submission_SignedFile` (`Migrations/Construction/`, KS-13) chạy sau `Add_Signing_Evidence`: chỉ thêm 3 cột NULL trên `construction.Submission`: `SignedObjectKey nvarchar(1000)`,
`SignedDate datetime2`, `SigningBatchId int` (không khoá ngoại). Văn bản cũ giữ `null` (chưa ký), không cần script dữ liệu.

`Limit_SubmissionData_Data_Add_Log_UserId_Index` (`Migrations/Construction/`) chạy sau `AddAiProjectBudget`: đổi `construction.SubmissionData.Data` từ `nvarchar(max)` về
`nvarchar(4000)` và thêm 2 index `IX_SubmissionLog_UserId_CreatedDate`, `IX_SubmissionQaLog_UserId_CreatedDate` (`INCLUDE (SubmissionId) WHERE [Deleted] = 0`).
Trước khi update kiểm `SELECT MAX(LEN(Data)) FROM construction.SubmissionData` ≤ 4000: còn giá trị dài hơn thì `ALTER COLUMN` báo lỗi và dừng (không cắt ngầm).
Đổi kiểu viết lại cả bảng nên bảng lớn chạy lâu và khoá bảng — chạy lúc vắng. DB dev ngày 10/12 dài nhất 146 ký tự.

## Dữ liệu test hồ sơ (DB dev)

`test-data-ho-so.sql` tạo 15 hồ sơ + 1 hồ sơ khác loại văn bản (dự án 3, loại văn bản 3/4), 5 trường (`Ghi chú` cố ý không cấu hình
cho dự án), user `tester` (role QA, được cấp tạm `Submission.View` + `Check` + `Qa`) và `viewer` (role User, không quyền), mật khẩu như
`admin`. Mọi dòng gắn `CreatedBy = 'TESTDATA'`; `test-data-ho-so-xoa.sql` xoá sạch, kể cả log kiểm tra, log QA và quyền cấp tạm.

```bash
sqlcmd -C -I -f 65001 -S 127.0.0.1,14330 -U sa -P <mật khẩu> -d SO_HOA_DB -i .claude/be/sh/db/test-data-ho-so.sql
```

Lưu ý: Thiếu `-f 65001` thì `sqlcmd` đọc file theo bảng mã ANSI, tiếng Việt lưu vào DB bị lỗi font.
Lưu ý: Vừa `migrations add` xong mà chạy `database update` / `has-pending-model-changes` với `--no-build` thì DLL chưa có migration mới, EF báo "pending changes" sai. Build lại trước rồi mới dùng `--no-build`.

DB demo bảo vệ đồ án (`SO_HOA_DEMO`, dựng bằng script gọi API, script đã gỡ khỏi repo): xem [demo.md](demo.md).
