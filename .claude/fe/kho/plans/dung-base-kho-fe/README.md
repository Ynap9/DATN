# Plan dựng base FE kho (projects/kho trong sh.fe)

> Trạng thái: **đợt A đã thi công** (đã commit, chưa build image Docker); **đợt B xong** (2026-12-11, đã vào main PR #233, 3 nhánh đồng bộ); chưa kiểm trên trình duyệt. Kiến trúc kho đã viết ở
> [architecture/](../../architecture/README.md). Còn điểm quyết khi triển khai ở [08](08-da-chot-va-cho-chot.md).
> Là bước 11 của [plan base kho](../../../../be/kho/plans/dung-base-kho/README.md).

## Đã chốt (tóm tắt, đủ ở 08)

| Điểm | Chốt |
|---|---|
| Vị trí | App mới `projects/kho` trong `sh.fe`, dùng chung `lib-components` và `projects/shared/assets` |
| Hai đợt | **A** (đợt này): dựng kho bằng chép, không sửa admin / lib. **B** (sau khi base kho chạy): đổi `admin` → `sohoa`, đổi mọi `sh-*` → `app-*`, gộp bảng / page-header / `BaseComponent` lên lib |
| Tên | Kho `/kho`, tên web "Kho lưu trữ số"; app thi công `sohoa` (route `/sohoa`, có chuyển tiếp từ `/admin`) |
| Auth | Client `client-web` confidential; `client_secret` commit thẳng ở FE và `appsettings.json` kho.be; chỉ cookie HttpOnly `kho_*` như admin; `AuthWorker` chỉ tạo client khi chưa có (như SMS Marketing / e.huce) |
| Gọi API | `baseUrl` tuyệt đối, origin FE vào `AllowedOrigins`; nginx không proxy; pdf.js thêm ngay; đổi mật khẩu và khoá tài khoản không làm |
| Cổng dev | 4300 (khớp `AuthServer:AppUrl` và `AllowedOrigins`, `kho.be.api/appsettings.json:9,15`) |

## Mục lục

| Phần | Nội dung |
|---|---|
| [01-khao-sat-hien-trang.md](01-khao-sat-hien-trang.md) | angular.json, scripts, tsconfig, cấu trúc admin, API kho.be thật, lệch tài liệu |
| [02-dung-lai-chep-lib.md](02-dung-lai-chep-lib.md) | Ngoại lệ luật chung; đợt A chép gì và sửa gì khi chép; đợt B đưa gì lên lib |
| [03-auth-http-realtime.md](03-auth-http-realtime.md) | Environment, cookie, interceptor, CORS, bẫy triển khai, SignalR |
| [04-man-va-menu.md](04-man-va-menu.md) | Route, menu theo quyền, các màn tối thiểu |
| [05-ha-tang-build-docker.md](05-ha-tang-build-docker.md) | angular.json, tsconfig, styles, scripts + pdf.js, Dockerfile, nginx, `.dockerignore` |
| [06-dot-a-cac-buoc.md](06-dot-a-cac-buoc.md) | Đợt A: 8 bước (A0 BE đi kèm, A1–A7) và cách kiểm |
| [07-dot-b-cac-buoc.md](07-dot-b-cac-buoc.md) | Đợt B: 12 bước (B1–B11, B1b) đổi `sohoa`, đổi `sh-*`, lên lib, tài liệu, đồng bộ nhánh |
| [08-da-chot-va-cho-chot.md](08-da-chot-va-cho-chot.md) | Bảng đã chốt, điểm quyết khi triển khai, lệch BE |

## Input

- `sh.fe`: Angular 21 standalone, zone.js, PrimeNG 21 Aura, Tailwind 4; hai project `admin`, `lib-components` (`angular.json:6-155`).
- `kho.be` bước 1–10 xong: API `http://localhost:5275`, `connect/token` + `connect/logout`, hub `/hubs/notification`, cookie `kho_access_token` / `kho_refresh_token`.
- Code mẫu chuẩn: màn user / role / audit-log của `projects/admin` (tài liệu lệch code thì theo code mẫu).

## Expected output

- Đợt A: `npm run build:kho` sạch ra `dist/kho`; `npm run build:admin` vẫn sạch; không file nào trong `projects/admin`, `lib-components`, `projects/shared` bị sửa.
  Cổng 4300: đăng nhập / đăng xuất, trang chủ trống, Người dùng (thêm, gán vai trò, xoá), Vai trò + gán quyền, Nhật ký, Tiến độ xử lý, chuông realtime, 403 / 404.
  Chạy app thi công (4200) và kho (4300) cùng lúc không đăng xuất lẫn nhau.
- Đợt B: `build:sohoa` + `build:kho` sạch; không còn `sh-*`, `@sh/ui`, đường `/admin` (trừ 2 route API sh.be); giao diện hai app như cũ.

## Điểm cần chú ý

- Lưu ý: alias `@/*`, `@env/*` gốc (`tsconfig.json:17-19`) trỏ admin; kho khai lại `paths` trong `projects/kho/tsconfig.app.json`. IDE có thể gợi ý
  import sang admin; tin `npm run build:kho`, không tin IDE.
- `client_secret` nằm trong bundle JS và trên repo public: người dùng biết và chấp nhận (2026-12-11).
- Bản chép (auth, http, layout, DataTable, page-header tạm) không tự nhận bản vá của admin; ghi nguồn gốc ở `.claude/fe/kho/architecture/`.
- Bẫy: cookie `SameSite=Strict` chỉ đi khi FE và API cùng site; khác site thì cookie không đi, quyết khi triển khai (03).

> **Tiếp:** [01-khao-sat-hien-trang.md](01-khao-sat-hien-trang.md) — hiện trạng workspace, admin và API kho.be.
