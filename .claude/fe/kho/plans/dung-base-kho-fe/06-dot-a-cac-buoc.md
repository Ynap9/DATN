# Đợt A: dựng base kho bằng chép

> **Phần 6/8** · trước: [05-ha-tang-build-docker.md](05-ha-tang-build-docker.md) · mục lục: [README.md](README.md)

Không sửa file nào trong `projects/admin`, `projects/lib-components`, `projects/shared`. Kho.be chạy ở 5275.

Lưu ý: `tsconfig.app.json` có `include: src/**/*.ts`, nên mọi file đã chép đều được biên dịch dù chưa ai import. Vì vậy mỗi bước chỉ chép
file mà mọi import của nó đã có sẵn từ bước trước. Chuỗi import thật (grep 2026-12-11):

- `shared/`, `models/`, `services/`, `core/` import chéo nhau (`services/user.service.ts:1` → `core/http/http-context`; `core/auth` →
  `services/shared.service`; layout → `core/notification` → `services/notification.service`), nên chép cùng bước A2. Không file nào trong bốn
  thư mục này import `features/`.
- Màn trong `features/auth`, `features/core` chỉ import `shared/`, `models/`, `services/`, `core/`, `@sh/ui`, `@env`; riêng hai file route
  import màn: `features/auth/auth.routes.ts:7-8` (`RoleListComponent`, `UserListComponent`, dùng ở `AUTH_ROUTES` `:17-20`) và
  `features/core/core.routes.ts:4-6` (3 màn core). Nên A3 chỉ viết phần `AUTH_PUBLIC_ROUTES`; A4 mới thêm `AUTH_ROUTES`, `core.routes.ts` cùng màn.

| # | Việc | Kiểm |
|---|---|---|
| A0 | BE đi kèm (sửa code, làm khi thi công): **điền giá trị** khoá `AuthServer:ClientSecret` đang rỗng ở `kho.be.api/appsettings.json:17`, trùng giá trị environment FE (chốt 2026-12-11); xoá khoá đó khỏi user-secrets máy dev; `AuthWorker` giữ kiểu chỉ tạo khi chưa có (08); DB dev đã có `client-web` cũ thì xoá dòng client đó để `AuthWorker` tạo lại | `dotnet build kho.be/kho.be.api/kho.be.api.sln`; `connect/token` với secret mới trả token |
| A1 | `angular.json` project `kho` (cổng 4300, `outputPath: dist/kho`), `projects/kho/tsconfig.app.json`, `references`; scripts `start:kho`, `build:kho`, `build:kho:staging` + `pre*` pdf (05). Khung app: `index.html` tiêu đề "Kho lưu trữ số", `main.ts`, `app.ts` (title `signal('kho')`), `app.config.ts` tối thiểu, `app.routes.ts` chỉ `**` → `ShNotFoundComponent`, `tailwind.css` + `styles.scss` chép nguyên, environments + `shared/models/environment.models.ts` (03) | `npm run build:admin` và `npm run build:kho` sạch; `start:kho` 4300 ra 404 có style |
| A2 | Chép một lượt `shared/`, `models/`, `services/`, `core/` kèm mọi sửa ở bảng 02 | `build:kho` sạch; lệnh kiểm dưới bảng rỗng |
| A3 | `features/auth/{login,access,error}`; `features/auth/auth.routes.ts` **chỉ** `AUTH_PUBLIC_ROUTES`; `features/home/home.component.ts` trống; `app.routes.ts` có `auth` public và `kho` (layout, chỉ con `''` trang chủ); menu; `app.config.ts` đủ interceptor (04) | `build:kho` sạch; đăng nhập 4300, F5 giữ phiên, đăng xuất xoá cookie; chạy admin 4200 cùng lúc không bị đăng xuất |
| A4 | `features/auth/{user,role}` + thêm `AUTH_ROUTES` vào `auth.routes.ts`; `features/core/{audit-log,background-task,notification}` + `core.routes.ts`; thêm con `auth`, `core` vào `app.routes.ts` (đoạn đủ ở 04) | `build:kho` sạch; thêm user, gán vai trò, xoá, sửa quyền vai trò; gọi `dev-delay` thấy tiến độ realtime và chuông (cách gọi dưới bảng) |
| A5 | 403 / 404 | User không có `Menu.Auth` vào `/kho/auth/user` ra 403; đường lạ ra 404 |
| A6 | `projects/kho/Dockerfile` (`node:22-alpine`), `nginx.conf` (không proxy), `sh.fe/.dockerignore` (05) | `docker build -f projects/kho/Dockerfile .` trong `sh.fe` đạt |
| A7 | Tài liệu: viết `.claude/fe/kho/architecture/` (ghi rõ phần chép tạm chờ đợt B); sửa tài liệu BE cho khớp secret commit (`be/kho/architecture/05-ha-tang.md:10`, `04-api-auth.md:45`, `01-tong-quan.md:43`, `be/kho/plans/dung-base-kho/README.md:60`, `02-chep-tu-sh.md:59` đang ghi "PKCE, không secret"); sửa link trỏ stub `dung-base-kho-fe.plan.md` (`skills/task-workflow/SKILL.md:29`, `be/kho/plans/dung-base-kho/README.md:15,43`, `04-cac-buoc.md:19`) | Checklist write-markdown |

Lệnh kiểm A2 (chạy trong `sh.fe` sau A2 và lặp lại sau A3, A4, phải rỗng; chạy thử 2026-12-11 trên đúng các file admin sẽ chép ở A2–A4 ra 43 dòng):

```bash
grep -rnE 'projects/admin|ProjectService|IProjectDropdown|projectName|/admin|pluginUrl|PAIR_IMPORT|findReturnedSubmissions|FUNCTION_PROJECT_VIEW|DATA_TRANSFER_URL|removeSessionStorage|PKCE|Thi công|thi công' projects/kho/src
```

Gọi `dev-delay` ở A4: mở Swagger / Scalar của kho.be (`http://localhost:5275`, chỉ bật ở Development) sau khi đăng nhập FE ở 4300, gọi
`POST api/v1/core/background-task/dev-delay` (`BackgroundTaskController.cs:15,55-56`, `[DevelopmentOnly]`). Cookie không tách theo cổng nên cookie `kho_access_token` của
`localhost` đi kèm, cùng site nên `SameSite=Strict` không chặn.

Chốt A: `build:admin` + `build:kho` sạch; `git status` chỉ có `angular.json`, `package.json`, `tsconfig.json`, `.dockerignore`, `projects/kho/`,
`kho.be.api/appsettings.json` và các file `.claude/` của A7. Không làm: khoá tài khoản (hoãn), đổi mật khẩu. Không commit khi chưa duyệt.

## Bẫy đợt A

- Bẫy: user-secrets đè `appsettings.json` khi chạy Development. Máy đã đặt `AuthServer:ClientSecret` trong user-secrets mà khác giá trị commit thì FE
  đăng nhập lỗi `invalid_client`; xoá khoá đó trong user-secrets.
- Bẫy: `AuthWorker.cs:30` chỉ tạo client khi chưa có, nên DB đã có `client-web` (secret cũ hoặc dạng public) thì đổi cấu hình không có tác dụng.
- SMS Marketing và e.huce cũng chỉ tạo, không cập nhật, nên không sửa `AuthWorker`; đổi secret về sau cũng xoá dòng client rồi chạy lại. Căn cứ:
  `SmsMarketing/thongbao.be/Workers/AuthWorker.cs:37-60`; e.huce `src/BE/Services/Authentication/CR.Authentication.API/HostedServices/CRAuthWorker.cs:28-61`;
  e.huce `src/BE/Library/CR.IdentityServerBase/Services/AuthWorkerBase.cs:25-43`.

## Việc phụ phát hiện khi review (chờ người dùng giao)

- Sửa `fe/sh/architecture/01-workspace.md` mục Environment và Lệnh cho khớp code (01).
- Comment và tài liệu kho.be lệch quyết định (08, mục Lệch BE).

> **Tiếp:** [07-dot-b-cac-buoc.md](07-dot-b-cac-buoc.md) — đợt B: đổi `sohoa`, đổi `sh-*` → `app-*`, gộp lên lib.
