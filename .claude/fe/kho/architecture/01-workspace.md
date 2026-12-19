# Workspace, build, triển khai

> **Phần 1/6** · mục lục: [README.md](README.md) · tiếp: [02-auth-http-realtime.md](02-auth-http-realtime.md)

## angular.json, tsconfig, scripts

| Chỗ | Kho |
|---|---|
| `angular.json` project `kho` | `root projects/kho`, `prefix app`, `outputPath dist/kho`, assets `projects/shared/assets` → `shared/assets`, serve `0.0.0.0:4300`, không có `test` |
| `projects/kho/tsconfig.app.json` | Khai lại toàn bộ `paths`: `@/*` → `./src/app/*`, `@env/*` → `./src/environments/*`, `@app/ui` → lib |
| `tsconfig.json` gốc | Chỉ thêm `references` tới `projects/kho/tsconfig.app.json`; `paths` gốc vẫn trỏ sohoa |
| `package.json` | `start:kho`, `build:kho`, `build:kho:staging` + 3 `pre*` chạy `scripts/copy-pdf-worker.mjs` như sohoa |
| Styles | `tailwind.css`, `styles.scss` chép nguyên của sohoa (cùng độ sâu thư mục nên đường dẫn tương đối giữ nguyên) |

Bẫy: alias `@/*`, `@env/*` của `tsconfig.json` gốc trỏ sohoa; IDE có thể gợi ý import sang sohoa. Tin `npm run build:kho`, không tin IDE.

pdf.js: worker đã chép sẵn vào `shared/assets`; màn đầu tiên dùng pdf.js phải tự đặt
`GlobalWorkerOptions.workerSrc = '/shared/assets/pdf.worker.min.js'` như sohoa.

## Environment

| Trường | Giá trị |
|---|---|
| `production` | dev `false`; prod và staging `true` (đúng chiều, khác sohoa đang ngược) |
| `baseUrl` | `http://localhost:5275` cả ba file; prod / staging đổi khi triển khai |
| `authClientId` / `authClientSecret` | `client-web` / trùng `AuthServer:ClientSecret` trong `kho.be.api/appsettings.json` (commit, chấp nhận lộ) |
| `authGrantType`, `authScope`, `appUrl` | `password`, `openid offline_access`, `http://localhost:4300` |

`pluginUrl` = `http://127.0.0.1:17739` (plugin ký số trên máy người ký), như sohoa. Plugin phải có origin `localhost:4300` (từ 3.2.0).

## Docker, nginx

- `projects/kho/Dockerfile`, context là `sh.fe` (cần `lib-components`, `projects/shared`, `scripts`): `docker build -f projects/kho/Dockerfile .`,
  `--build-arg APP_ENV=staging` để ra bản staging. Stage build `node:22-alpine` (Angular 21 cần Node ≥ 20.19), stage chạy `nginx:stable-alpine`
  chép `dist/kho/browser`.
- `projects/kho/nginx.conf`: SPA `try_files … /index.html`, cache file tĩnh 6 tháng, **không** proxy API: FE gọi thẳng `baseUrl` tuyệt đối.
- `sh.fe/.dockerignore` có sẵn (`node_modules`, `dist`, `.angular`…), dùng chung.
- Môi trường triển khai phải thêm origin FE vào `AllowedOrigins` của kho.be và xem bẫy cookie ở [02](02-auth-http-realtime.md).

> **Tiếp:** [02-auth-http-realtime.md](02-auth-http-realtime.md) — đăng nhập, interceptor, realtime.
