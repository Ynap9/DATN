# Plan dựng base FE kho (projects/kho trong sh.fe)

> Trạng thái: **chờ thi công** (duyệt 2026-12-11). Là bước 11 của [plan base kho](../../../be/kho/plans/dung-base-kho/README.md).

## Input

- Workspace `sh.fe` (Angular 21 standalone, PrimeNG 21, Tailwind 4) có app `admin` và thư viện `lib-components` (`@sh/ui`).
- API kho chạy `http://localhost:5275`, client `client-web` (bước 1–10 của plan BE).
- Chốt: app `kho` dùng chung `lib-components` và `projects/shared/assets`; `core/` + `shared/` **chép** từ admin, **không sửa** code `admin`.

## Steps

1. `angular.json` thêm project `kho`: `root: projects/kho`, `sourceRoot: projects/kho/src`, prefix `app`, browser `src/main.ts`,
   `tsConfig: projects/kho/tsconfig.app.json`, polyfills zone.js, assets `projects/kho/public` + `projects/shared/assets` → `shared/assets`,
   styles `projects/kho/src/tailwind.css` + `styles.scss`, includePaths như admin, `outputPath: dist/kho`; cấu hình production / staging /
   development với `fileReplacements`; serve cổng 4300, host 0.0.0.0; bỏ test karma.
2. `projects/kho/tsconfig.app.json` extends tsconfig gốc, khai lại `paths`: `@/*` → `src/app/*` của kho, `@env/*` → `src/environments/*` của kho,
   `@sh/ui` → `lib-components/src/public-api`; thêm `references` vào tsconfig gốc. **Không sửa** alias `@/*` gốc (đang trỏ admin).
3. Environment: giữ tên trường như admin (`production`, `baseUrl`, `authGrantType`, `authClientId`, `authScope`, `appUrl`; bỏ `pluginUrl`);
   `authClientId: 'client-web'`, `authClientSecret` (như SMS Marketing); dev `baseUrl: 'http://localhost:5275'`; prod `baseUrl: ''` (nginx proxy cùng domain), `production: true`.
4. Chép từ `projects/admin/src/app/`:
   - `core/auth`, `core/error`, `core/http`, `core/layout` (đổi tiêu đề, logo; bỏ spec có route thi công), `core/realtime/realtime.service`,
     `core/notification/notification.store` (bỏ phần dự án).
   - `shared/base`, `import.shared.ts`; component breadcrumb, data-table, page-header, status-badge, tbl-action, background-task-detail-dialog.
   - Constants api-version, audit-log, auth, background-task, data-table, notification, permission (theo cây quyền kho), realtime; `shared/models`, `shared/utils` (bỏ util chỉ thi công dùng).
   - models + services user, role, audit-log, background-task, notification, shared.
   - features `auth` (login, callback, access, error, role, user) đổi tiêu đề "Kho lưu trữ số"; `core` (audit-log, background-task, notification).
5. Viết lại `core/notification/notification-action.service` (bản admin import `project.constants`, `project-ai-config.constants`,
   `returned-submissions-dialog`). Không chép `pair-import.store`, pair-import-banner, project-pair-picker, returned-submissions-dialog.
6. Viết mới `app.config.ts`, `app.routes.ts` (route gốc `/kho`), `app.menu.ts` (Tổng quan; Quản trị: người dùng, vai trò, nhật ký, tác vụ nền),
   `index.html`, `main.ts`, `styles.scss`, `tailwind.css` (giữ `@source` tương đối tới `../../lib-components`, `../../shared`), favicon.
7. `package.json` thêm `start:kho` (`ng serve kho`), `build:kho`, `build:kho:staging`, kèm pre script `scripts/copy-pdf-worker.mjs` như admin;
   không đổi script `build` hiện có.
8. `projects/kho/Dockerfile` multi-stage (`npm ci && npm run build:kho` → nginx chép `dist/kho/browser`) và `nginx.conf`: `try_files … /index.html`,
   proxy `/api/`, `/connect/`, `/hubs/` sang kho.be (header Upgrade cho SignalR).
9. Build: `npm run build:kho` và `npm run build:admin` trong `sh.fe/`.

## Expected output

- `dist/kho` build sạch; `dist/admin` vẫn build sạch, không file nào của `projects/admin` bị sửa.
- Cổng 4300: đăng nhập, đăng xuất, quản lý người dùng / vai trò / phân quyền, nhật ký, tác vụ nền, chuông thông báo realtime chạy với API kho.
- Mở admin (4200) và kho (4300) cùng lúc không đăng xuất lẫn nhau.

## Điểm cần chú ý

- Lưu ý: IDE có thể gợi ý import `@/…` sang admin vì alias gốc; tin kết quả `npm run build:kho`, không tin IDE.
- Sửa `lib-components` hoặc `projects/shared/assets` vì kho thì phải build cả hai app, và theo luật base code: chỉ thêm tuỳ chọn, mặc định giữ như cũ.
- `core/` + `shared/` là bản chép: sửa lỗi ở admin không tự sang kho; tài liệu `.claude/fe/kho/` ghi nguồn gốc để đối chiếu.
- Tài liệu FE admin (`fe/sh/architecture/01-workspace.md`) đang lệch code ở environment (`api` so với `baseUrl`, cờ `production`); sửa tài liệu trong bước 14 của plan BE.
