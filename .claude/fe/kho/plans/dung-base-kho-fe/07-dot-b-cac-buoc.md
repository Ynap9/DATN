# Đợt B: đổi `sohoa`, đổi `sh-*` → `app-*`, gộp lên lib

> **Phần 7/8** · trước: [06-dot-a-cac-buoc.md](06-dot-a-cac-buoc.md) · mục lục: [README.md](README.md)

Làm sau khi base kho chạy. Phối hợp (chốt 2026-12-11): trước đợt B người dùng báo Quân / Ánh **dừng**; đợt B làm liền một mạch; xong thì tự gỡ
conflict với nhánh của họ rồi đồng bộ. Mỗi bước build **cả hai** app (`build:sohoa` từ B1, `build:kho`). Ngoại lệ luật chung ghi ở [02](02-dung-lai-chep-lib.md).
Lệnh kiểm grep nằm ở khối `bash` dưới bảng (không viết trong bảng vì `|` phải thoát thành `\|`, `grep -E` hiểu sai và luôn ra rỗng).

| # | Việc | Kiểm |
|---|---|---|
| B1 | Đổi `admin` → `sohoa`: thư mục `projects/admin` → `projects/sohoa`; project trong `angular.json`; scripts `start:sohoa`, `build:sohoa`, `build:sohoa:staging` + `pre*` (`package.json:8-18`); alias `tsconfig.json:17-19`, `references`; `app.routes.ts:7,13`; 39 chuỗi bắt đầu `/admin` (`app.menu.ts` 16, hằng `*_URL` 17, `page-header`, `app-sidebar.html:2`, `access` / `error` `:19`, `notification-action.service.ts:17`, `wage-price-cell.component.ts:16`); `app.ts:10` title; 9 dòng spec; hằng BE `ProjectConfigConst.cs:18`; comment `scripts/copy-pdf-worker.mjs:7`. **Giữ** 2 route API sh.be: `dashboard.service.ts:30` (`${api}/admin` ↔ `DashboardController.cs:29`), `project.service.ts:59` (`/admin/delete/{id}` ↔ `ProjectController.cs:303`) | `build:sohoa`, `build:kho`, `dotnet build sh.be/sh.be.api/sh.be.api.sln`; lệnh B1 |
| B1b | Route chuyển tiếp `admin` → `sohoa` (bookmark, `redirect_uri` sau đăng nhập, link `ProjectConfigConst` đã gửi): trong `app.routes.ts`, **trước** `'**'`, thêm `{ path: 'admin', children: [{ path: '**', redirectTo: … }] }` với `redirectTo` dạng hàm nhận `url`, `queryParams` và trả `createUrlTree(['/sohoa', ...đường con], { queryParams })` | `/admin` về `/sohoa`; `/admin/construction/project?x=1` về `/sohoa/construction/project?x=1`; không 404 |
| B2 | Gộp breadcrumb (chốt 2026-12-11): giữ bản admin (input `items` / `home`, dùng qua page-header); xoá `ShBreadcrumbComponent`, `ShBreadcrumbService` của lib (không ai gọi `setItems`) cùng 2 thẻ `<sh-breadcrumb>` và `div.app-topbar-breadcrumb` rỗng trong layout sohoa | Hai app sạch; breadcrumb trên page-header như cũ; lệnh B2 |
| B3 | Lib và nơi dùng, **một commit** (tách thì build gãy): file / thư mục `sh-*` → `app-*` (94), class `Sh*` → `App*` (18 sau B2, gồm `ShBaseControl` 13 chỗ), selector (17 sau B2), `new Page('sh-table')`; thẻ `<sh-*>`: 120 chỗ / 50 file sohoa, 19 chỗ trong lib, bản chép kho; import class ở 51 file; SCSS chọn theo thẻ (`login.component.scss:205-206`, `_main-component.scss:74`, `sh-table-filter.scss:81`); file `_sh-component-style.scss` → `_app-component-style.scss` và `@use` ở `layout.scss:16`; comment nhắc tên component lib (vd `submission-list.component.ts:350`, `acceptance-reason.component.ts:37`, 19 dòng comment, 2 trong số đó ở `.scss`) đổi theo tên mới | Hai app sạch; lệnh B3 |
| B4 | Alias `@sh/ui` → `@app/ui` (chốt 2026-12-11) trong `tsconfig.json`, `projects/kho/tsconfig.app.json`; import ở 61 file sohoa (đếm trên admin hiện tại) và các file kho đã chép; `prefix` lib `angular.json:134` → `app` | Hai app sạch; lệnh B4 |
| B5 | CSS (chốt đổi hết): 7 class `.sh-*` (cả nơi dùng trong template: `sh-input-text.html:17`, `sh-table.html:137,238`, `sh-loading.html:1-4`); 56 biến `--sh-*` ở 12 file; 23 biến SCSS `$sh-*` (chỉ ở `variables/_theme.scss`). Trùng tên: `--sh-shadow-lg` → `--app-shadow-lg-soft` (giữ giá trị) vì `--app-shadow-lg` đã có ở `_main.scss` | Hai app sạch; lệnh B5; mở màn có bảng, loading, nút so giao diện như cũ |
| B6 | `IColumn` của bảng lib → `IAppTableColumn` (chốt 2026-12-11; 16 dòng trong lib, không tính `IColumnConfig`) | Hai app sạch |
| B7 | Lên lib: `data-table.models`, `data-table.constants`, `BaseComponent` (đổi import sang tương đối), `request-paging.base.models`, `import.shared`; sửa import sohoa; kho bỏ bản chép | Hai app sạch |
| B8 | Lên lib: `status-badge`, `tbl-action`, `data-table` (selector `app-*`); sửa import hai app | Hai app sạch; bảng Người dùng, Dự án như cũ |
| B9 | Lên lib: `page-header` + `InjectionToken` trang chủ, khai ở `app.config.ts` mỗi app | Hai app sạch; nút trang chủ về `/sohoa` và `/kho` |
| B10 | Tài liệu: đổi tên `fe/sh/architecture/02-app-admin.md` → `02-app-sohoa.md`, sửa link ở `01-workspace.md:72`, `03-lib-components.md:3`, `README.md:72`; sửa `build:admin` / `@sh/ui` / `projects/admin` / `sh-*` / `/admin` trong `fe/sh/architecture/*`, `fe/kho/architecture/*` (bỏ ghi "chép tạm chờ đợt B" của A7), `chung/quy-uoc-code-chung.md` (`:96, 102, 107, 109`, ghi ngoại lệ đã chốt), `skills/task-workflow/SKILL.md`, `be/kho/plans/dung-base-kho/{README,04-cac-buoc}.md`, `be/sh/plans/ky-so-thi-cong-4-fe-va-thu.plan.md`; đổi trạng thái plan này thành xong | Lệnh B10 |
| B11 | Đồng bộ: gỡ conflict nhánh Quân / Ánh với main sau đợt B, build lại cả hai app trên từng nhánh | Hai app sạch trên mỗi nhánh |

Ranh giới B1 (chốt 2026-12-11): vai trò Admin **giữ nguyên** (`features/home/home-admin`, `ADMIN_ROLE`, `isAdmin`, `IViewAdminDashboard`,
`dashboard.model`, `WAGE_VIEW_MODE.ADMIN`…); B1 chỉ đổi tên app và route.

Lệnh kiểm (chạy trong `sh.fe`; "trước" là số dòng chạy thử 2026-12-11 trên code hiện tại với `projects/admin` thay cho `projects/sohoa`):

```bash
# B1: rỗng (trước: 47, gồm spec). Hai route API dùng ${api}/admin nên không khớp.
grep -rnE "[\"'\`]/admin(/|[\"'\`])" projects/sohoa/src
# B1: chỉ còn 2 dòng API dashboard.service.ts:30, project.service.ts:59 (trước: đúng 2)
grep -rn 'admin' projects/sohoa/src/app/services
# B2: rỗng (trước: 14)
grep -rn 'ShBreadcrumb' projects
# B3: rỗng (trước: 413 và 7)
grep -rnE '<sh-|\bSh[A-Z]' projects
grep -rnE '(^|[^-.$[:alnum:]_])sh-[a-z]' --include='*.scss' projects
# B4: rỗng (trước: 61)
grep -rn '@sh/ui' projects
# B5: rỗng (trước: 219)
grep -rnE '\.sh-|--sh-|\$sh-' projects
# Chốt B: cả ba rỗng, tính cả comment (trước: 335, 186, 274)
grep -rnE '(^|[^[:alnum:]_-])sh-[a-z]' projects --include='*.ts' --include='*.html' --include='*.scss' --include='*.css'
grep -rn -e '--sh-' projects
grep -rnE '\bSh[A-Z]' projects
# B10 (chạy ở gốc repo): rỗng trừ dòng lịch sử có chủ ý, gồm chính plan này (trước: 67)
grep -rnE 'build:admin|@sh/ui|projects/admin|02-app-admin' .claude
```

Thứ tự có lý do: đổi tên (B1–B6) trước khi chuyển component lên lib (B7–B9) để file lên lib mang luôn tên mới, không đổi hai lần.

## Xung đột tên đã khảo sát (grep 2026-12-11)

- Class `App*` mới không trùng class admin (`AppMenu`, `AppTopbar`, `AppSidebar`, `AppLayout`, `AppFooter`, `AppMenuitem`, `AppNotificationBell`, `App`).
- Selector: chỉ `app-breadcrumb` trùng (xử ở B2).
- Biến CSS: chỉ `--sh-shadow-lg` ↔ `--app-shadow-lg` trùng (xử ở B5). Biến SCSS `$app-*`: không có sẵn, không trùng.

> **Tiếp:** [08-da-chot-va-cho-chot.md](08-da-chot-va-cho-chot.md) — bảng đã chốt, điểm quyết khi triển khai, lệch BE.
