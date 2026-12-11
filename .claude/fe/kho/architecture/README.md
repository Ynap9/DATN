# Kiến trúc FE app kho (projects/kho trong sh.fe)

> Web "Kho lưu trữ số", app thứ hai của workspace `sh.fe`, gọi API `kho.be`. Đối chiếu code 2026-12-11 (đợt A của
> [plan dựng base](../plans/dung-base-kho-fe/README.md) đã thi công, chưa commit; đợt B chưa làm).

Angular 21 standalone, zone.js, PrimeNG 21 Aura, Tailwind 4, dùng chung `lib-components` (`@sh/ui`) và `projects/shared/assets` với app
`admin`. Khuôn code theo màn mẫu user / role / audit-log của admin: service + model phẳng, `api = apiUrl(...)`, `http = inject(HttpClient)`,
`BaseComponent`, `DataTable`, component `sh-*`.

## Mục lục

| Phần | Nội dung |
|---|---|
| [01-workspace.md](01-workspace.md) | angular.json, tsconfig, environment, scripts, Docker / nginx |
| [02-auth-http-realtime.md](02-auth-http-realtime.md) | Đăng nhập chỉ cookie, `client_secret`, interceptor, guard, SignalR, chuông |
| [03-man-va-ban-chep.md](03-man-va-ban-chep.md) | Route, menu, màn; phần chép từ admin và chỗ khác bản gốc (chờ đợt B) |

## Lệnh (chạy trong `sh.fe`)

| Lệnh | Việc |
|---|---|
| `npm run start:kho` | Dev server cổng 4300 (khớp `AllowedOrigins`, `AuthServer:AppUrl` của kho.be) |
| `npm run build:kho` | Bản production ra `dist/kho` |
| `npm run build:kho:staging` | Bản staging |

Sửa `lib-components` hoặc `projects/shared/assets` thì build **cả** `build:admin` và `build:kho`.

## Thư mục `projects/kho/src/app`

| Thư mục | Nội dung |
|---|---|
| `core/` | `auth` (service, guard), `http` (3 interceptor, `http-context`), `error`, `layout`, `notification`, `realtime` |
| `shared/` | `base`, `components` (`data-table`, `page-header`, `breadcrumb`, `status-badge`, `tbl-action`, `background-task-detail-dialog`), `constants`, `models`, `utils` |
| `models/`, `services/` | user, role, audit-log, background-task, notification, shared |
| `features/` | `auth` (login, access, error, user, role), `core` (audit-log, background-task, notification), `home` |

Lưu ý: `tsconfig.app.json` có `include: src/**/*.ts`, nên mọi file trong `src` đều được biên dịch dù chưa ai import; không để file
chép thừa nằm trong `src`.
