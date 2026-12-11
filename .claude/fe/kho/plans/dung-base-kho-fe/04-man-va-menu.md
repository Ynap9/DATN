# Màn và menu

> **Phần 4/8** · trước: [03-auth-http-realtime.md](03-auth-http-realtime.md) · mục lục: [README.md](README.md)

## Route (`app.routes.ts`, theo khuôn `admin/app.routes.ts:6-28`)

Đoạn dưới là trạng thái sau A4. Ở A3 con của `kho` chỉ có `''` (trang chủ); A4 mới thêm `auth`, `core` vì `auth.routes.ts` / `core.routes.ts`
import các màn user / role / core (06).

```typescript
export const routes: Routes = [
    { path: '', redirectTo: 'kho', pathMatch: 'full' },              // tiền tố /kho (chốt 2026-12-11)
    { path: 'auth', loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_PUBLIC_ROUTES) },
    {
        path: 'kho', component: AppLayout, canActivate: [authGuard],
        children: [
            { path: '', loadComponent: () => import('./features/home/home.component').then((m) => m.HomeComponent) },
            { path: 'auth', loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES) },
            { path: 'core', loadChildren: () => import('./features/core/core.routes').then((m) => m.CORE_ROUTES) },
        ],
    },
    { path: '**', component: ShNotFoundComponent },                   // 404 dùng lại từ @sh/ui
];
```

`AUTH_PUBLIC_ROUTES` (login, access = 403, error) và `CORE_ROUTES` (notification, audit-log, background-task) chép như admin
(`features/auth/auth.routes.ts:10-20`, `features/core/core.routes.ts`). Không chép `callback.ts` vì luồng code + PKCE chưa dùng.

## Menu (`app.menu.ts`)

| Nhóm | Mục | `permission` |
|---|---|---|
| Tổng quan | Trang chủ `/kho` | không |
| Quản trị | Người dùng `/kho/auth/user` | `Menu.Auth` (như admin `app.menu.ts:101-107`) |
| Quản trị | Vai trò và phân quyền `/kho/auth/role` | `Menu.Auth` |
| Quản trị | Nhật ký hệ thống `/kho/core/audit-log` | `Function.Core.AuditLog.View` |
| Hệ thống | Tiến độ xử lý `/kho/core/background-task` | `Function.Core.BackgroundTask.View` |

Nhóm nghiệp vụ (`Menu.ThuNop`, `Menu.BaoQuan`, `Menu.SuDung`, `Menu.Huy`, `Menu.DanhMuc`, `PermissionConstants.cs:35-48`) chưa có màn nên chưa
đưa vào menu. Hằng FE `permission.constants.ts` của kho chỉ chứa key kho thật có.

## Màn tối thiểu (đợt A)

| Màn | Nguồn | Khác admin |
|---|---|---|
| Đăng nhập | `features/auth/login` | Tên "Kho lưu trữ số" (thay chữ thi công); `auth.service` gửi `client_secret`; bỏ hàm đăng nhập Google / PKCE chết (02) |
| Layout, sidebar, topbar, chuông | `core/layout` (chép, không lên lib) | Tên "Kho lưu trữ số"; `routerLink` `/kho`; bỏ 2 thẻ `<sh-breadcrumb>` luôn trống và `div.app-topbar-breadcrumb` rỗng |
| Trang chủ | Viết mới `features/home/home.component.ts` | Trống, chỉ page-header (bản chép, cứng `/kho` tới đợt B) |
| Người dùng | `features/auth/user` (`user-list`, `user-form`, `user-role-form`) | Chép nguyên: thêm, gán vai trò, xoá; **không** có khoá / mở khoá |
| Vai trò + gán quyền | `features/auth/role` | Giữ; cây quyền từ `GET auth/role/{id}/tree` |
| Nhật ký hệ thống | `features/core/audit-log` | Giữ |
| Tiến độ xử lý | `features/core/background-task` | Bỏ lọc dự án; loại tác vụ chỉ của kho (hiện `DEV_DELAY`) |
| Thông báo | `features/core/notification` | Bỏ lọc dự án; nhóm loại chỉ tác vụ nền |
| 403 / 404 | `features/auth/access`, `ShNotFoundComponent` | `access` / `error` về `/kho` |

Không làm đợt này: đổi mật khẩu (chốt 2026-12-11; lúc làm nhớ kho.be thu hồi mọi phiên sau khi đổi, `UserService.cs:243`) và khoá / mở khoá
người dùng (hoãn cùng [plan khoá](../../../../be/kho/plans/khoa-tai-khoan.md); cột Trạng thái `isLocked` đã có sẵn từ `paging`).

> **Tiếp:** [05-ha-tang-build-docker.md](05-ha-tang-build-docker.md) — angular.json, tsconfig, scripts, Docker, nginx.
