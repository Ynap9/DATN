# Đã chốt và còn chờ chốt

> **Phần 8/8** · trước: [07-dot-b-cac-buoc.md](07-dot-b-cac-buoc.md) · mục lục: [README.md](README.md)

## Đã chốt (người dùng, 2026-12-11)

| Điểm | Chốt |
|---|---|
| Hai đợt | A dựng kho bằng chép, không sửa admin / lib; B sau khi base kho chạy: đổi `sohoa`, đổi `sh-*` → `app-*`, gộp lên lib |
| Route | Kho `/kho`; app thi công đổi toàn bộ `admin` → `sohoa` (thư mục, project, scripts, alias, route, chuỗi `/admin`, hằng BE, tài liệu, skill) |
| Link cũ | Route chuyển tiếp `admin` (kể cả đường con) → `sohoa` |
| Tên web | "Kho lưu trữ số" (thuật ngữ TT05, `TT05-2025-TT-BNV.txt:748, 767`) |
| `client_secret` | Commit thẳng ở environment FE và `kho.be.api/appsettings.json` (`AuthServer:ClientSecret`), cùng giá trị; chấp nhận lộ trên repo public |
| Token FE | Chỉ cookie HttpOnly như admin (người dùng đổi lại 2026-12-11, bỏ Bearer dự phòng); không lưu token body, không cờ chế độ token (03) |
| Client cũ trong DB | Học SMS Marketing / e.huce: `AuthWorker` chỉ tạo khi chưa có, không cập nhật (`SmsMarketing/thongbao.be/Workers/AuthWorker.cs:37-60`; e.huce `src/BE/Services/Authentication/CR.Authentication.API/HostedServices/CRAuthWorker.cs:28-61` (và `Library/CR.IdentityServerBase/Services/AuthWorkerBase.cs:25-43`)); DB dev có `client-web` cũ thì xoá dòng đó để tạo lại (06, A0) |
| Gọi API | `baseUrl` tuyệt đối, origin FE vào `AllowedOrigins`; nginx không proxy |
| Lib | Layout chép mỗi app; bảng, page-header, `BaseComponent`, model / hằng bảng lên lib ở đợt B; trang chủ page-header qua `InjectionToken` theo app |
| Đổi `sh-*` | Selector, class `Sh*` → `App*`, file / thư mục, alias `@sh/ui`, `prefix` lib → `app`, class CSS `.sh-*`, biến `--sh-*`, biến SCSS `$sh-*`, file `_sh-component-style.scss`; `--sh-shadow-lg` → `--app-shadow-lg-soft` |
| Trùng tên | `IColumn` của lib → `IAppTableColumn`; breadcrumb gộp, giữ bản admin, bỏ `ShBreadcrumbComponent` + `ShBreadcrumbService` |
| Alias | `@sh/ui` → `@app/ui` |
| Tài liệu | `02-app-admin.md` → `02-app-sohoa.md`, sửa mọi link |
| Phối hợp | Trước đợt B báo Quân / Ánh dừng; xong tự gỡ conflict rồi đồng bộ |
| Khác | pdf.js thêm ngay; đổi mật khẩu chưa làm; khoá tài khoản hoãn; `npm run build` để nguyên |
| Ranh giới `admin` → `sohoa` | Vai trò Admin giữ nguyên (`home-admin`, `ADMIN_ROLE`, `isAdmin`, `IViewAdminDashboard`, `dashboard.model`…); chỉ đổi tên app / route (07, B1) |
| Comment nhắc component lib | Đổi theo tên mới (`sh-select`, `ShBase`…, 19 dòng), nằm trong lệnh kiểm cuối phải rỗng (07) |
| Topbar kho | Bỏ `div.app-topbar-breadcrumb` rỗng (`app-topbar.html:7-9`) cùng thẻ `<sh-breadcrumb>` ở đợt A; sohoa bỏ ở B2 |
| Ngoại lệ luật chung | `quy-uoc-code-chung.md:102` (chép DataTable / layout) và `:109` (đổi tên lan khắp nơi) được miễn cho hai đợt này |
| Màn đăng nhập kho | Khối giới thiệu "Lưu trữ hồ sơ số, từ nộp lưu đến khai thác", 4 bước Nộp lưu, Bảo quản, Khai thác, Hủy tài liệu |
| Link thông báo | Có `backgroundTaskId` là có link "Xem chi tiết" (cả tin xong lẫn lỗi), ở popover chuông và trang Thông báo; chữ hiển thị "chỉ quản trị" thay "chỉ Admin" |
| Toast | Không toast cho thông báo tác vụ nền (đã có chuông và màn tiến độ) |
| Tên `SH_` còn sót (2026-12-11, khi thi công B) | `SH_NG_VALUE_ACCESSOR`, `SH_SELECT_VALUE_ACCESSOR` → `APP_*`; `@ViewChild('shTable')` → `'appTable'` |
| Test lib (2026-12-11) | Spec `data-table` / `breadcrumb` theo component lên lib; test target lib thêm `polyfills: zone.js, zone.js/testing`; các spec "should create" cũ của lib lỗi thì giữ, không sửa |
| Dọn breadcrumb topbar (2026-12-11) | Bỏ `LayoutService.breadcrumbInTopbar` (tiêu đề topbar luôn hiện), CSS `.app-topbar-breadcrumb` (`_topbar.scss`), biến `--app-breadcrumb-*` |

## Còn chờ chốt

Không còn câu nào cho đợt A / B. Chờ khi triển khai: nơi đặt FE / API thật (cùng site thì cookie `SameSite=Strict` đi được; khác site thì
cookie không đi, quyết cách xử lúc đó), origin thêm vào `AllowedOrigins`, và có cần `UseForwardedHeaders` (03).

## Lệch BE phát hiện khi review (ghi nhận, người dùng đang sửa dở nên không sửa)

| Chỗ | Lệch |
|---|---|
| `AuthWorker.cs:29` | Comment nói client công khai, không secret; code tạo `Confidential` + `ClientSecret` (`:35-36`) |
| `WebSessionCookies.cs:10`, `Program.cs:197` | Comment còn `kho-web` và "bỏ token khỏi body"; code dùng `client-web`, giữ token trong body |
| `WebSessionCookies.cs:52-54` | Ba dòng xoá token khỏi body để comment lại: luật chung cấm code bị comment |
| `AuthServerConstants.cs:17` | `CLIENT_SECRET_MISSING_MESSAGE` có `{0}` chưa điền, nói khoá `AuthServer:Clients:{0}:Secret`; khoá thật `AuthServer:ClientSecret` |
| `AuthServerConstants.cs:10-12`, `AuthWorker.cs:54-74`, `AuthorizationController.cs:57,67-76`, `Program.cs:149,156` | Khối `sh-thi-cong` / client credentials để comment |
| `be/kho/architecture/01-tong-quan.md:43` | Ghi "`client-web` nhận token qua cookie, không qua body", trái quyết định body trả token |
| `be/kho/plans/dung-base-kho/02-chep-tu-sh.md:59` | Ghi `client-web` "PKCE, không secret", trái quyết định 11/12 |
| `be/kho/architecture/05-ha-tang.md:10`, `04-api-auth.md:45`, `be/kho/plans/dung-base-kho/README.md:60` | Ghi client secret chỉ ở user-secrets; nay commit trong `appsettings.json` (sửa ở A7) |
| `AuthServerSettings.cs:11-19` | Khối `AuthClientsSettings` / `AuthClientSettings` để comment |
| `AuthServerConstants.cs:18` | Hằng `SH_THI_CONG_SECRET_MISSING_MESSAGE` để comment |
| `UserService.cs:196`, `:104` | Xoá không chặn tự xoá mình / xoá SuperAdmin; `IsLocked` chỉ xét `LockoutEnd` |
