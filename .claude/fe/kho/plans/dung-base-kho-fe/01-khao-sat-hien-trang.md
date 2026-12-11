# Khảo sát hiện trạng

> **Phần 1/8** · mục lục: [README.md](README.md) · tiếp: [02-dung-lai-chep-lib.md](02-dung-lai-chep-lib.md)

## Workspace sh.fe

| Chỗ | Hiện trạng |
|---|---|
| `angular.json:6-129` | Project `admin`: builder `@angular/build:application`, `browser: projects/admin/src/main.ts`, polyfills `zone.js`, không khai `outputPath` (mặc định `dist/admin`) |
| `angular.json:25-31` | Build admin chỉ chép `projects/shared/assets` → `shared/assets`; `projects/admin/public` chỉ có ở cấu hình test (`:110-114`) |
| `angular.json:57-79`, `:85-86` | production / staging dùng `fileReplacements`; `ng serve admin` host `0.0.0.0`, cổng 4200 |
| `angular.json:130-155`, `:134` | `lib-components` là library, không build riêng, admin import mã nguồn qua alias; `prefix: lib` |
| `angular.json` | Không có `defaultProject`: `npm run build` (`package.json:9`) và `npm start` (`:7`) báo "Cannot determine project" |
| `package.json:8-18` | `start:admin`, `build:admin`, `build:staging` và các `pre*` chạy `scripts/copy-pdf-worker.mjs` (`:13-18`) |
| `tsconfig.json:16-19` | `@/*` → `projects/admin/src/app/*`, `@sh/ui` → `lib-components/src/public-api.ts`, `@env/*` → admin environments |
| `projects/admin/tsconfig.app.json` | Không khai `paths`, `include: src/**/*.ts`: mọi file `.ts` trong `src` đều được biên dịch, kể cả file chưa có ai import |
| `lib-components/src` | Không import `@/` hay `@env` nên app thứ hai dùng được |
| `admin/src/tailwind.css` (34 dòng), `styles.scss` (85 dòng) | Tailwind: `@source`, `@plugin 'tailwindcss-primeui'`, `@custom-variant dark`, khối `@theme` đặt lại cỡ theo px; styles: `@use` layout / demo / primeicons, lớp `.sk-*` (skeleton), `.p-toast` |
| Docker / nginx | `sh.fe` chưa có Dockerfile, nginx, `.dockerignore` |

Lưu ý: cờ `production` của admin đang ngược: `environment.ts:4` là `true`, `environment.prod.ts:4` và `environment.staging.ts:4` là `false`.
Kho đặt đúng chiều (dev `false`, prod `true`), **không** chép theo admin.

## App admin: phần kho cần

| Nhóm | File | Ghi chú |
|---|---|---|
| Auth | `core/auth/service/auth.service.ts:21-27, 47-50, 65-72, 93-100` | Login / refresh / code không gửi `client_secret`; logout gọi `connect/logout` rồi xoá storage |
| Guard | `core/auth/guard/auth.guard.ts`, `permission.guard.ts` | `getMe` nạp vai trò + quyền; SuperAdmin luôn qua; thiếu quyền → `auth/access` |
| Http | `core/http/base-url.interceptor.ts:5`, `auth.interceptor.ts:11-29`, `http-error.interceptor.ts`, `http-context.ts` | Gắn `baseUrl` cho `/api`, `/connect`; 401 thì refresh một lần rồi gọi lại |
| Realtime | `core/realtime/realtime.service.ts:31` | Hub `environment.baseUrl + /hubs/notification`, `withCredentials` |
| Thông báo | `core/notification/notification.store.ts:98-99`, `notification-action.service.ts:11-17` | Store gán `projectName` / `documentTypeName`; action service import hằng / dialog dự án, gói, AI |
| Layout | `core/layout/*`, menu qua token `APP_MENU` (`app.config.ts:33`) | Lọc menu theo `permission` (`app-menu.ts:21-24, 55-57`); `app-layout.ts:7`, `app-topbar.ts:5` import `ShBreadcrumbComponent` |
| Shared | `shared/base`, `components/{data-table,page-header,breadcrumb,status-badge,tbl-action,background-task-detail-dialog}`, `import.shared.ts` | `page-header.component.ts:16` cứng `/admin`; `background-task-detail-dialog.component.ts:58` đọc `projectName`, `documentTypeName` |
| Vai trò | `auth.constants.ts:6` `ADMIN_ROLE = "Admin"`; `shared.service.ts:37-39` (comment nhắc `PermissionDomainService` của sh.be) | Kho là `KhoAdmin`, khớp `PermissionTreeUtils.IsAdmin` |
| Service | `services/notification.service.ts:31-32` `findReturnedSubmissions` + `IReturnedSubmission` | Kho không có API này |
| Màn | `features/auth/{login,access,error,user,role}`, `features/auth/callback.ts`, `features/core/{audit-log,background-task,notification}` | `access.component.ts:19`, `error.component.ts:19` cứng `routerLink="/admin"`; `background-task-list`, `notification-list` lọc theo dự án |

Admin **không** có màn đổi mật khẩu: `changePassword` chỉ khai ở `services/user.service.ts`.
pdf.js: chỉ `template-page-canvas.component.ts:7` (ký số) đặt `GlobalWorkerOptions.workerSrc`; kho chưa có màn dùng.

## API kho.be (đối chiếu controller thật)

| Nhóm | Route (tiền tố `api/v1/`) | Quyền |
|---|---|---|
| Token | `POST connect/token`, `POST connect/logout` (`AuthorizationController.cs:59,115`) | Không |
| User | `GET auth/user/me`; `GET paging`; `POST ""`; `PUT ""` (sửa mình); `DELETE {userId}`; `PUT change-password`; `PUT role` | `UserController.cs:27-114` |
| Role | `GET dropdown`, `GET {id}`, `GET paging`, `GET {id}/tree`, `PUT permission`, `POST`, `DELETE {id}`, `PUT {id}` | `RoleController.cs:28-130` |
| Permission | `GET auth/permission` | View hoặc AssignPermission |
| Audit log | `GET core/audit-log/paging`, `GET core/audit-log/{id}` | `Function.Core.AuditLog.View` |
| Tác vụ nền | `GET core/background-task/paging`, `GET {id}`; `POST dev-delay` chỉ Development | `Function.Core.BackgroundTask.View` |
| Thông báo | `GET core/notification/my/paging`, `my/unread-count`, `POST {id}/read`, `POST my/read-all` | Đăng nhập |
| Hub | `/hubs/notification`, sự kiện `NotificationCreated`, `NotificationRead`, `BackgroundTaskUpdated` (`SignalRConst.cs:5-11`) | Cookie, header hoặc query `access_token` |

DTO kho không có `projectId` / `projectName` / `documentTypeName` (`ViewNotificationDto.cs`, `ViewBackgroundTaskDto.cs`); chỉ hai loại thông báo
`BACKGROUND_TASK_DONE` / `FAILED` (`NotificationConst.cs:5-6`); không có sự kiện `PairImportChanged`.

## Lệch tài liệu

`fe/sh/architecture/01-workspace.md` mục Environment ghi trường `api`, prod `''`; code là `baseUrl`, mọi file `http://localhost:5265`, `authClientId: 'client-web2'`.
Mục Lệnh ghi `npm start` chạy admin mặc định, nhưng `angular.json` không có `defaultProject`.

> **Tiếp:** [02-dung-lai-chep-lib.md](02-dung-lai-chep-lib.md) — chép, không chép, đưa lên lib.
