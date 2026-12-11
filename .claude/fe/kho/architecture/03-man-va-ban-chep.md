# Màn, menu và bản chép từ sohoa

> **Phần 3/3** · trước: [02-auth-http-realtime.md](02-auth-http-realtime.md) · mục lục: [README.md](README.md)

## Route và menu

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/auth/login`, `/auth/access` (403), `/auth/error` | Công khai | Không |
| `/kho` | Trang chủ (trống, chỉ page-header) | Đăng nhập |
| `/kho/auth/user`, `/kho/auth/role` | Người dùng (thêm, gán vai trò, xoá), Vai trò + gán quyền | `Menu.Auth` |
| `/kho/core/audit-log` | Nhật ký hệ thống | `Function.Core.AuditLog.View` |
| `/kho/core/background-task` | Tiến độ xử lý | `Function.Core.BackgroundTask.View` |
| `/kho/core/notification` | Thông báo (không có trên menu, mở từ chuông) | Đăng nhập |
| `**` | `AppNotFoundComponent` (404) | Không |

Menu (`app.menu.ts`, token `APP_MENU`) lọc theo `permission`; nhóm nghiệp vụ (`Menu.ThuNop`, `Menu.BaoQuan`, `Menu.SuDung`, `Menu.Huy`,
`Menu.DanhMuc`) chưa có màn nên chưa có trên menu và chưa có trong `permission.constants.ts`.

## Phần dùng chung qua lib

`DataTable`, `PageHeader` (kèm breadcrumb), `StatusBadge`, `TblAction`, `BaseComponent`, `SharedImports`, `IBaseResponse*`, model / hằng bảng
lấy từ `@app/ui`, không còn bản chép trong kho. Nút trang chủ của page-header theo token `APP_HOME_URL` = `/kho` khai ở `app.config.ts`.

## Phần chép hẳn, đã sửa cho kho

| Phần | Khác sohoa |
|---|---|
| `core/layout` | Tên "Kho lưu trữ số", logo về `/kho`; bỏ khung breadcrumb trên topbar (luôn trống), bỏ thành phần chết (`AppFooter`, các signal không ai đọc) |
| `core/auth`, `core/http` | Thêm `client_secret`; bỏ `postConnectAuthorize` (PKCE) và dòng code bị comment; không chép `download.service` (chưa màn nào tải file) |
| `core/realtime`, `core/notification` | Không chép `pair-import.store`; store bỏ toast và tên dự án; action service viết lại: có `backgroundTaskId` thì mở chi tiết tác vụ nền |
| `shared/constants` | `ADMIN_ROLE = KhoAdmin`; quyền chỉ 3 key đang dùng; loại tác vụ chỉ `DEV_DELAY`; loại nhật ký bỏ `Export`; URL `/kho/...`; bỏ hằng PKCE, `PAIR_IMPORT_CHANGED`, `REALTIME_POLL_INTERVAL_MS` |
| `models`, `services` | Bỏ trường dự án / loại văn bản, `isPassed`, `findReturnedSubmissions`, `changePassword`, `update` (sửa mình), `sort`; `ICreateRole` không có `id` (khớp `CreateRoleDto`) |
| `features/auth/login` | Chữ và khối giới thiệu theo kho ("từ nộp lưu đến khai thác": Nộp lưu, Bảo quản, Khai thác, Hủy tài liệu); bỏ hàm đăng nhập Google / PKCE và field không dùng |
| `features/core` | Tiến độ xử lý: bỏ lọc và cột dự án, người không phải quản trị chỉ thấy tác vụ mình tạo; Thông báo: bỏ lọc và cột dự án, một thao tác "Xem chi tiết" |

Không chép: màn thi công (`construction`, `operation`, `digital-signature`, `packaging`, `ai`, `home/*`), `callback.ts`, `plugin-agent.service`,
`*.spec.ts`, các util không ai import.
