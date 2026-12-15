# Phân quyền

> **Phần 2/22** · trước: [01-nguoi-dung.md](01-nguoi-dung.md) · mục lục: [README.md](README.md)

Quyền là một **cây** định danh bằng `Key`. Vai trò giữ một tập key; user có quyền = hợp quyền của các vai trò còn hoạt động. Hằng số key nằm ở `PermissionConstants` (shared); cây được seed bởi `SeedPermission`.

## Cây quyền hiện tại

```text
Menu.Auth                          Menu quản trị hệ thống
├── Menu.Auth.User                 Menu quản lý người dùng
│   ├── Function.Auth.User.View
│   ├── Function.Auth.User.Create
│   ├── Function.Auth.User.Update
│   └── Function.Auth.User.Delete
├── Menu.Auth.Role                 Menu quản lý vai trò
│   ├── Function.Auth.Role.View
│   ├── Function.Auth.Role.Create
│   ├── Function.Auth.Role.Update
│   ├── Function.Auth.Role.Delete
│   └── Function.Auth.Role.AssignPermission
└── Menu.Auth.Permission           Menu quản lý quyền
    └── Function.Auth.Permission.View

Menu.Core                          Menu hệ thống
├── Menu.Core.AuditLog             Menu nhật ký hệ thống
│   └── Function.Core.AuditLog.View
└── Function.Core.BackgroundTask.View

Menu.Construction                  Menu nghiệp vụ xây dựng
├── Menu.Construction.DocumentType Menu quản lý loại văn bản
│   ├── Function.Construction.DocumentType.View
│   ├── Function.Construction.DocumentType.Create
│   ├── Function.Construction.DocumentType.Update
│   └── Function.Construction.DocumentType.Delete
├── Menu.Construction.DocumentField Menu quản lý trường của loại văn bản
│   ├── Function.Construction.DocumentField.View
│   ├── Function.Construction.DocumentField.Create
│   ├── Function.Construction.DocumentField.Update
│   └── Function.Construction.DocumentField.Delete
├── Menu.Construction.Project      Menu quản lý dự án
│   ├── Function.Construction.Project.View
│   ├── Function.Construction.Project.Create
│   ├── Function.Construction.Project.Update
│   ├── Function.Construction.Project.Delete
│   ├── Function.Construction.Project.Deadline  (hạn dự án, chạy job kiểm tra hạn, lịch sử mail)
│   └── Function.Construction.Project.Accept    (bắt đầu / hoàn tất nghiệm thu, trả về đang triển khai — Task 23)
├── Menu.Construction.ProjectConfig Menu cấu hình dự án
│   ├── Function.Construction.ProjectConfig.View     (gồm xem cấu hình chấm mẫu và chế độ chấm QA)
│   ├── Function.Construction.ProjectConfig.Create
│   ├── Function.Construction.ProjectConfig.Update   (gồm lấy link xác thực Google, sửa cấu hình chấm mẫu, đặt chế độ chấm QA)
│   └── Function.Construction.ProjectConfig.Delete
└── Menu.Construction.Submission   Menu quản lý văn bản
    ├── Function.Construction.Submission.View     (danh sách, chi tiết, đếm, lịch sử, xem file PDF qua proxy, màn QA, lịch sử QA)
    ├── Function.Construction.Submission.Import   (6 API verify / import)
    ├── Function.Construction.Submission.Check    (kiểm tra và sửa dữ liệu văn bản)
    ├── Function.Construction.Submission.Qa       (đánh giá QA Đạt / Không đạt)
    ├── Function.Construction.Submission.QaStats  (thống kê QA theo trường, người nhập)
    ├── Function.Construction.Submission.ProgressStats (tiến độ kiểm / QA đạt theo ngày — Task 46A; năng suất theo người — Task 70)
    ├── Function.Construction.Submission.Delete   (xoá mềm văn bản)
    ├── Function.Construction.Submission.Export   (xuất Excel / Google Sheet theo bộ lọc)
    └── Function.Construction.Submission.AssignQa (giao phiếu QA — Task 18C)

Menu.DigitalSignature              Menu ký số
├── Menu.DigitalSignature.Template Menu quản lý mẫu chữ ký
│   ├── Function.DigitalSignature.Template.View
│   ├── Function.DigitalSignature.Template.Create
│   ├── Function.DigitalSignature.Template.Update   (gồm ghi cấu hình ký)
│   └── Function.DigitalSignature.Template.Delete
├── Menu.DigitalSignature.SigningBatch Menu lô ký số
│   ├── Function.DigitalSignature.SigningBatch.View     (lô đang dở, danh sách file, tiến độ, link bản ký)
│   ├── Function.DigitalSignature.SigningBatch.Create   (tạo lô, tải file lên)
│   ├── Function.DigitalSignature.SigningBatch.Sign     (phiên ký, bắt đầu / tạm dừng / huỷ, đưa thư plugin)
│   └── Function.DigitalSignature.SigningBatch.Delete   (xoá file khỏi lô, xoá lô)
└── Function.DigitalSignature.Verify   (kiểm chữ ký một PDF, chẩn đoán dịch vụ ký; thẳng dưới Menu.DigitalSignature, chỉ Admin)

Menu.Packaging                     Menu đóng gói
└── Menu.Packaging.Config          Menu cấu hình metadata đóng gói
    └── Function.Packaging.Config.View   (xem cấu hình metadata và tải Excel mẫu)

Menu.Operation                     Menu vận hành (Task 9; API ở Task 10–15) → Function.Operation.Dashboard.View (trang chủ Admin, Task 85)
├── Menu.Operation.StaffGroup      → Function.Operation.StaffGroup.Manage
├── Menu.Operation.ProjectMember   → Function.Operation.ProjectMember.Manage, .Price.ManageCompany (chỉ Admin), .Price.ManageActual
└── Menu.Operation.Assignment      → Function.Operation.Assignment.Manage (giao / thu hồi / chuyển), .Assignment.ViewOwn (phiếu của
                                     mình), .Assignment.ViewAllSubmission (mọi văn bản, Task 15), .BonusPool.View (quỹ KPI), .Wage.View (thống kê tiền công, Task 12)
Menu.Ai                            Menu AI (Task 19)
├── Menu.Ai.Provider               → Function.Ai.Provider.View, .Create, .Update, .Delete, .DownloadApiKey (Task 19; model AI dùng lại View / Update)
└── Menu.Ai.PromptTemplate         → Function.Ai.PromptTemplate.View, .Update (lưu / khôi phục / bỏ nháp), .Publish (Task 21); ngay dưới Menu.Ai: Function.Ai.ProjectConfig.View, .Update, Function.Ai.Ocr.Preview, .Run
```

Quy ước đặt key: `Menu.<Module>.<Tên>` cho mục menu, `Function.<Module>.<Tên>.<Hành động>` cho thao tác.

## Luật chọn quyền cho vai trò

`PermissionDomainService.ResolveGrantedKeys` nhận danh sách key được tick và trả về tập key thực sự được cấp:

- Trạng thái tick được đồng bộ qua cây bằng `TreeUtils.SyncChecked`, nên chọn cha và con theo cùng một quy tắc lan truyền.
- Kết quả là tập key đã chọn; `Role.AssignPermissions` chỉ tạo `RolePermission` cho các key trong tập này.
- Hàm này là hàm thuần (không I/O), có thể kiểm thử độc lập.

## Luật kiểm quyền khi gọi API

`[Permission(key1, key2, ...)]` trên action (cơ chế attribute và cách truy vấn DB: [../architecture/01-api.md](../architecture/01-api.md)):

1. Chưa đăng nhập → `401`.
2. Vai trò có `SuperAdmin` → qua, không xét quyền (`PermissionDomainService.IsSuperAdmin`).
3. Còn lại: user có **ít nhất một** key trong danh sách → qua (`HasAnyPermission`); không có → `403`.

## Bảng endpoint → key yêu cầu

| Endpoint | Key yêu cầu |
|---|---|
| `GET api/auth/user/paging`, `POST` / `PUT api/auth/user`, `DELETE .../{userid}`, `PUT .../role` | `Menu.Auth` |
| `GET api/auth/user/me`, `PUT api/auth/user/change-password` | — (chỉ cần đăng nhập) |
| `GET api/auth/role/paging` | `Menu.Auth` |
| `GET api/auth/role/dropdown`, `GET .../{id}`, `GET .../{id}/tree` | `Function.Auth.Role.View` |
| `POST api/auth/role` | `Function.Auth.Role.Create` |
| `PUT api/auth/role/{id}` | `Function.Auth.Role.Update` |
| `DELETE api/auth/role/{id}` | `Function.Auth.Role.Delete` |
| `PUT api/auth/role/permission` | `Function.Auth.Role.AssignPermission` |
| `GET api/auth/permission` | `Menu.Auth` |
| `GET api/core/audit-log/paging`, `GET .../{id}` | `Function.Core.AuditLog.View` |
| `GET api/core/notification/my/paging`, `.../my/unread-count`, `.../my/read-all`, `.../{id}/read`, `.../{id}/returned-submissions`, `POST .../dev-notify` (chỉ Development) | — (chỉ cần đăng nhập; chỉ dòng của mình, khác → `214`, [37](37-thong-bao.md#api)) |
| `GET api/core/background-task/paging`, `GET .../{id}`, `POST .../dev-delay` (chỉ Development) | `Function.Core.BackgroundTask.View` (Admin + Leader; Leader chỉ tác vụ dự án mình — `213`, [36](36-tac-vu-nen.md#api)) |
| `GET api/construction/document-type/paging`, `GET .../{id}`, `GET .../{id}/document-fields` | `Function.Construction.DocumentType.View` |
| `POST api/construction/document-type` | `Function.Construction.DocumentType.Create` |
| `PUT api/construction/document-type/{id}` | `Function.Construction.DocumentType.Update` |
| `DELETE api/construction/document-type/{id}` | `Function.Construction.DocumentType.Delete` |
| `GET api/construction/document-field/paging`, `GET .../dropdown`, `GET .../{id}` | `Function.Construction.DocumentField.View` |
| `POST api/construction/document-field`, `POST .../quick-create`, `GET .../sheet-header` | `Function.Construction.DocumentField.Create` |
| `PUT api/construction/document-field/{id}`, `PUT .../{id}/setting`, `PUT .../{id}/order-table-view`, `PUT .../{id}/order-list-view` | `Function.Construction.DocumentField.Update` |
| `DELETE api/construction/document-field/{id}`, `DELETE .../quick-delete` | `Function.Construction.DocumentField.Delete` |
| `GET api/construction/project/{id}`, `GET .../{id:int}/acceptance`, `GET .../{id:int}/acceptance/report` | `Function.Construction.Project.View` (`report`: chỉ Admin / Leader đang hoạt động của dự án — `337`, kiểm ở service, [22](22-nghiem-thu-du-an.md)) |
| `POST api/construction/project/{id:int}/acceptance/start`, `.../finish`, `.../reopen` | `Function.Construction.Project.Accept` (Leader chỉ dự án mình là Leader — `337`; `reopen` chỉ Admin — kiểm ở service, [22](22-nghiem-thu-du-an.md)) |
| `POST api/construction/project` | `Function.Construction.Project.Create` |
| `PUT api/construction/project/{id}` | `Function.Construction.Project.Update` |
| `DELETE api/construction/project/{id}`, `DELETE .../admin/delete/{id:int}` | `Function.Construction.Project.Delete` (`admin/delete` chỉ Admin — kiểm ở service, `400`, [25](25-xoa-du-an-danh-sach-cap.md)) |
| `GET api/construction/project/deadline`, `POST .../deadline-check/run`, `GET .../deadline-check/status`, `GET .../deadline-notification/paging` | `Function.Construction.Project.Deadline` |
| `GET api/construction/project-config`, `GET .../{id}` | `Function.Construction.ProjectConfig.View` |
| `POST` / `PUT {id}` / `DELETE {id}` `api/construction/project-config` | `...ProjectConfig.Create` / `.Update` / `.Delete` |
| `GET api/construction/project-config/google-authorization-url` | `Function.Construction.ProjectConfig.Update` |
| `GET api/construction/project-config/google-callback` | — (không cần token, kiểm `state` đã ký) |
| `GET api/construction/qa-assignment/config`, `GET .../reviewer-mode` | `Function.Construction.ProjectConfig.View` |
| `PUT api/construction/qa-assignment/config`, `PUT .../reviewer-mode` | `Function.Construction.ProjectConfig.Update` |
| `GET api/construction/qa-assignment/ticket/paging`, `GET .../ticket/{id}` | `...Submission.AssignQa`; xem phiếu thì `AssignQa` hoặc `Qa`. Leader còn bị lọc theo `ProjectMember` (`337` / `327`), QA chỉ thấy phiếu mình ([18](18-qa-cham-mau.md#18c--phiếu-qa)) |
| `POST api/construction/submission/import/{append\|blank\|overwrite}` và `.../verify`, `GET .../import/sheet-headers`, `POST .../import/field-mapping/match`, `PUT .../import/field-mapping` | `Function.Construction.Submission.Import` (Leader chỉ dự án mình — `337`, [11](11-ho-so-import.md), [30](30-import-ghep-truong.md)) |
| `GET api/construction/submission/proxy-file`, `GET .../paging`, `GET .../count`, `GET .../{id}`, `GET .../{id}/next`, `GET .../{id}/previous`, `GET .../{id}/signed-url`, `GET .../{id}/logs`, `GET .../qa/paging`, `GET .../{id}/qa`, `GET .../{id}/qa-logs`, `GET .../field-values`, `GET .../tree`, `GET .../logs`, `GET .../summary`, `GET .../{id}/timeline`, `GET .../latest-working` | `Function.Construction.Submission.View` (`proxy-file` còn kiểm người gọi xem được hồ sơ gắn file — `820`, [11](11-ho-so-import.md#xem-file--proxy)) |
| `PUT api/construction/submission/check` (id trong body) | `Function.Construction.Submission.Check` |
| `PUT api/construction/submission/qa` (id trong body) | `Function.Construction.Submission.Qa` |
| `DELETE api/construction/submission` (ids trong body) | `Function.Construction.Submission.Delete`, chỉ Admin / SuperAdmin (`400`, Task 32, [14](14-ho-so-xoa-xuat.md#xoá-hồ-sơ)) |
| `GET api/construction/submission/export-excel`, `POST .../export-excel/job`, `GET .../export-excel/job/{jobId}`, `GET .../export-sheet/sheet-names`, `POST .../export-sheet/job`, `GET .../export-sheet/job/{jobId}` | `Function.Construction.Submission.Export` (Leader chỉ dự án mình — `337`, [14](14-ho-so-xoa-xuat.md), [29](29-xuat-google-sheet.md)) |
| `GET api/construction/submission/qa-stats/summary`, `GET .../qa-stats/fields`, `GET .../qa-stats/entry-users` | `Function.Construction.Submission.QaStats` |
| `GET api/construction/submission/progress-stats/daily`, `.../progress-stats/users` | `Function.Construction.Submission.ProgressStats` (Admin có qua seeder, Leader gán tay — [17](17-thong-ke-qa.md#tiến-độ-theo-ngày--progress-statsdaily-task-46a)) |
| `GET api/digital-signature/template/paging`, `GET .../{id}`, `GET .../sample-file` | `Function.DigitalSignature.Template.View` |
| `POST` / `PUT {id}` + `PUT {id}/config` / `DELETE {id}` `api/digital-signature/template` | `...Template.Create` / `.Update` / `.Delete` |
| `GET api/digital-signature/signing-batch/running`, `.../paging`, `.../{id}`, `.../{id}/files`, `.../{id}/progress`, `.../{id}/files/{fileId}/signed-url`, `POST .../{id}/zip`, `GET .../zip/{jobId}` | `Function.DigitalSignature.SigningBatch.View` |
| `POST api/digital-signature/verify`, `GET api/digital-signature/diagnostics` | `Function.DigitalSignature.Verify` |
| `POST` / `DELETE .../{id}/session`, `POST .../{id}/start` / `pause` / `cancel`, `GET .../{id}/requests`, `POST .../{id}/signatures` | `...SigningBatch.Sign` |
| `POST api/digital-signature/signing-batch`, `GET .../project`, `POST .../project`, `POST .../{id}/files` / `DELETE .../{id}/files/{fileId}` / `DELETE .../{id}` | `...SigningBatch.Create` / `.Delete` / `.Delete` |
| `GET api/packaging/config/dropdown`, `GET .../paging`, `GET .../excel-template` | `Function.Packaging.Config.View` |
| `GET api/digital-signature/plugin/version`, `.../setup`, `.../setup/content` | — (chỉ cần đăng nhập) |
| `api/operation/staff-group`: `GET paging`, `GET candidates`, `GET owners`, `GET` / `PUT` / `DELETE {id}`, `POST`, `POST` / `DELETE {id}/members` | `Function.Operation.StaffGroup.Manage` (Leader còn bị lọc theo chủ nhóm ở service, [19](19-nhom-nhan-vien.md)) |
| `api/operation/project/{projectId}`: `GET member/paging`, `GET member/candidates`, `POST leader`, `POST member`, `PUT` / `DELETE member/{memberId}` | `Function.Operation.ProjectMember.Manage` (Leader chỉ trong cặp mình là Leader đang hoạt động, mọi Data / QA của cặp; `POST leader` chỉ Admin — kiểm ở service, [21](21-thanh-vien-du-an.md)) |
| `api/operation/project/{projectId}/document-type/{documentTypeId}`: `GET assignment-tree`, `GET assignment-tree/profiles`, `POST assignment/preview`, `POST assignment`, `GET assignment/{ticketId}`, `POST assignment/revoke`, `POST assignment/transfer`, `POST assignment/qa/revoke`, `POST assignment/qa/transfer`, `GET assignment/ticket/paging`; `GET api/operation/my-assignment` | `Function.Operation.Assignment.Manage` (Leader chỉ cặp mình là Leader, giao / thu / chuyển / xem phiếu mọi Data / QA của cặp); `my-assignment` cần `.Assignment.ViewOwn` ([23](23-chia-phieu.md), [26](26-thu-hoi-chuyen-phieu.md)) |
| `api/operation/project/{projectId}`: `PUT member/price` | `Function.Operation.Price.ManageActual` (Admin đặt cả hai giá; Leader chỉ `ActualPrice` của Data / QA cặp mình, [24](24-don-gia-tien-cong.md)) |
| `api/operation/project/{projectId}`: `GET wage/paging` | `Function.Operation.Wage.View` (phạm vi xem theo vai trò, [24](24-don-gia-tien-cong.md)) |
| `api/operation/dashboard`: `GET admin` / `GET leader` / `GET data`, `GET qa` | `Function.Operation.Dashboard.View` / `.Assignment.Manage` / `.Assignment.ViewOwn`, kèm đúng vai trò kiểm ở service ([39](39-trang-chu-theo-vai.md)) |
| `api/ai/prompt-template`: `GET document-type/{id}`, `.../versions`, `GET {id}/preview` / `PUT document-type/{id}/draft`, `POST {id}/restore`, `DELETE {id}` / `POST {id}/publish`; `api/ai/project-config`, `api/ai/project-budget`, `POST api/ai/ocr/submission/{id}/preview`, `POST api/ai/ocr/project/{id}/run` | `Function.Ai.PromptTemplate.View` / `.Update` / `.Publish` ([27](27-ai-prompt.md)); `Function.Ai.ProjectConfig.View` / `.Update`, `Function.Ai.Ocr.Preview` ([43](43-ai-cau-hinh-du-an.md)), `.Run` ([44](44-ai-ocr-ca-du-an.md)) |

## Quyền người dùng: đang lệch so với cây
Lưu ý: **Bốn key `Function.Auth.User.*` đã được seed nhưng không controller nào dùng.** Mọi thao tác user (tạo, sửa, xoá, gán vai trò,
danh sách) kiểm bằng `Menu.Auth`: ai có `Menu.Auth` (ví dụ `Admin`) làm được hết, kể cả xoá, không tách được quyền xem / tạo / xoá.
Cách sửa là đổi key trong `[Permission]` sang `Function.Auth.User.*` — **đổi hành vi phân quyền**, phải hỏi trước, kèm gán key mới cho vai trò đang có: `SeedRolePermission` chỉ cấp quyền đầy đủ cho `SuperAdmin` và `Admin`, các vai trò khác phải gán tay.

## Đừng đổi tên key đã seed
Lưu ý: `SeedPermission` chạy mỗi lần khởi động: key nào **không có** trong `DefaultPermissions` bị xoá cứng **kèm mọi `RolePermission`
gắn key đó** — đổi tên một hằng trong `PermissionConstants` làm mất quyền đã gán cho vai trò, không báo lỗi. Muốn đổi tên: thêm key mới,
gán lại cho vai trò, rồi mới bỏ key cũ khỏi `DefaultPermissions` — nên hỏi trước vì đây là thay đổi dữ liệu đang chạy.

> **Tiếp:** [03-vai-tro-mac-dinh.md](03-vai-tro-mac-dinh.md) — các vai trò và luật tạo / xoá vai trò.
