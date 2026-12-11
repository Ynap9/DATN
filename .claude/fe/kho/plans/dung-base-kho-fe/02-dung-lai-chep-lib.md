# Chép, không chép, đưa lên lib

> **Phần 2/8** · trước: [01-khao-sat-hien-trang.md](01-khao-sat-hien-trang.md) · mục lục: [README.md](README.md)

Chốt 2026-12-11: **đợt A** dựng kho bằng chép, không sửa `projects/admin`, `lib-components`, `projects/shared` ([06](06-dot-a-cac-buoc.md)).
**Đợt B** (sau khi base kho chạy) đổi `admin` → `sohoa`, đổi mọi `sh-*` sang `app-*`, gộp phần dùng chung lên lib ([07](07-dot-b-cac-buoc.md)).

Ngoại lệ luật chung (người dùng chốt 2026-12-11): `quy-uoc-code-chung.md:102` cấm chép `DataTable` / layout và `:109` cấm đổi tên lan khắp nơi.
Đợt A được chép `DataTable`, `page-header` (bản tạm, gộp ở đợt B) và layout (chép hẳn, mỗi app một bản); đợt B được đổi tên hàng loạt.
File luật sửa theo ở bước B10.

## Đợt A: dùng nguyên

`lib-components` (`@sh/ui`, selector `sh-*` như hiện tại), `projects/shared/assets`, `scripts/copy-pdf-worker.mjs`, gói npm chung.

## Đợt A: chép từ `projects/admin/src/app` sang `projects/kho/src/app`

| Nguồn | Sửa khi chép |
|---|---|
| `core/auth/*` | `auth.service`: thêm `client_secret` ở login và refresh (03); chỉ cookie như admin. **Bỏ** (luật chung cấm code chết / code comment): 2 dòng `// Utils.removeSessionStorage(...)` (`auth.service.ts:38,85`) và `postConnectAuthorize` (`:65-91`, luồng code không gửi secret nên client confidential sẽ lỗi) |
| `core/http/*` | Giữ như admin |
| `core/error/*` | Giữ |
| `core/layout/*` (bỏ spec) | Tên "Kho lưu trữ số", `routerLink` `/kho` (`app-sidebar.html:2`); **bỏ** 2 thẻ `<sh-breadcrumb>` luôn trống, import `ShBreadcrumbComponent` (`app-layout.ts:7`, `app-topbar.ts:5`) và `div.app-topbar-breadcrumb` rỗng (`app-topbar.html:7-9`, chốt 2026-12-11); `app-sidebar.html:11` `<h1>` "Thi công số hoá" → "Kho lưu trữ số" |
| `core/realtime/realtime.service.ts` | Giữ `withCredentials` như admin; không chép `pair-import.store*` |
| `core/notification/notification.store.ts` | Bỏ `projectName`, `documentTypeName` (`:98-99`) cho khớp model kho |
| `core/notification/notification-action.service.ts` | Viết lại gọn: chỉ mở chi tiết tác vụ nền, bỏ import dự án / gói / AI / trả lại văn bản (`:11-13`, `:15`; giữ `openBackgroundTaskDetail` `:14`) và hằng `DATA_TRANSFER_URL` (`:17`) |
| `shared/base`, `shared/import.shared.ts`, `shared/models/*` | `environment.models.ts`: thêm `authClientSecret`, bỏ `pluginUrl` |
| `shared/components/{data-table,status-badge,tbl-action,breadcrumb,page-header}` | Bản chép tạm; `page-header.component.ts:16` cứng `/kho` |
| `shared/components/background-task-detail-dialog` | `ADMIN_ROLE` → `KhoAdmin`; `subtitle` bỏ `projectName`, `documentTypeName` (`:58`) |
| `shared/constants/{api-version,audit-log,auth,data-table,realtime,background-task,notification,permission}` | `ADMIN_ROLE = 'KhoAdmin'`; bỏ `PAIR_IMPORT_CHANGED` (`realtime.constants.ts:24`); chỉ loại kho có; `BACKGROUND_TASK_URL` (`background-task.constants.ts:41`), `NOTIFICATION_PAGE_URL` (`notification.constants.ts:166`) đổi `/admin` → `/kho`; key quyền chỉ của kho (bỏ `FUNCTION_PROJECT_VIEW` `permission.constants.ts:16`); `auth.constants` bỏ 2 hằng PKCE (`:2-3`) |
| `shared/utils/*` cần dùng | Chỉ chép cái được import thật |
| `models/`, `services/` của user, role, audit-log, background-task, notification, shared (admin không có `permission.service` / `permission.model`; cây quyền qua `role.service`) | Không chép `plugin-agent.service.ts` (dùng `pluginUrl`, `:16`). Bỏ `projectId`, `projectName`, `documentTypeId`, `documentTypeName`; `notification.service` bỏ `findReturnedSubmissions` + `IReturnedSubmission` (`:31-32`); `shared.service.ts:37` comment đổi thành `PermissionTreeUtils.IsAdmin` của kho |
| `features/auth/{login,access,error,user,role}` | Tên web, thay chữ thi công ở `login.component.html:13,18,67`; `access.component.ts:19`, `error.component.ts:19` `routerLink="/kho"`; **bỏ** `redirectBackendAuthorize` và `loginMs` (`login.component.ts:75-100`: cứng `localhost:4200`, gọi `/login/google` kho không có, dẫn `/auth/callback` không chép; HTML không gọi); `auth.routes.ts` chia bước như 06 |
| `features/core/*` | Bỏ lọc dự án (`ProjectService`, `IProjectDropdown`; `notification-list.component.ts:62` `canViewProjects` theo `FUNCTION_PROJECT_VIEW` và ô chọn dự án ở `.html:30-35`) |
| `app.ts` | `signal('admin')` (`:10`) → `signal('kho')` |

Không chép `features/auth/callback.ts` (luồng code chưa dùng, 04).

## Không chép

Màn và component thi công (`construction`, `operation`, `digital-signature`, `packaging`, `ai`, `home/*`, `pair-import-banner`,
`project-pair-picker`, `returned-submissions-dialog`, `pair-import.store*`), `*.spec.ts`. Trang chủ kho viết mới, trống.

## Đợt B: đưa lên lib

| Nhóm | Phụ thuộc phải tháo | File admin đang import |
|---|---|---|
| `data-table.models`, `data-table.constants` | Không | 55, 32 |
| `BaseComponent`, `request-paging.base.models`, `import.shared` | `BaseComponent` import `@/shared/models/request-paging.base.models` → đổi sang đường dẫn tương đối trong lib | 91, 77, 88 |
| `status-badge`, `tbl-action`, `data-table` (3 component) | `@sh/ui`, `@/shared/...` → import tương đối (lib không dùng alias) | 11, 4, 30 |
| `page-header` + breadcrumb đã gộp | `/admin` cứng → `InjectionToken` trang chủ, mỗi app khai ở `app.config.ts` | 28 |

`IColumn` của bảng trùng `IColumn` lib (`sh-table.interface.ts:5`): đổi tên bên lib thành `IAppTableColumn` (chốt 2026-12-11), 16 dòng trong lib (không tính `IColumnConfig`). Layout không lên lib.

> **Tiếp:** [03-auth-http-realtime.md](03-auth-http-realtime.md) — environment, cookie, CORS, SignalR.
