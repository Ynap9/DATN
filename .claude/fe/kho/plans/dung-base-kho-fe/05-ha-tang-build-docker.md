# Hạ tầng: angular.json, tsconfig, scripts, Docker

> **Phần 5/8** · trước: [04-man-va-menu.md](04-man-va-menu.md) · mục lục: [README.md](README.md)

## angular.json: thêm project `kho`

Chép khối `admin` (`angular.json:6-129`), đổi:

| Khoá | Giá trị kho |
|---|---|
| `root` / `sourceRoot` / `prefix` | `projects/kho` / `projects/kho/src` / `app` |
| `build.options.browser`, `tsConfig` | `projects/kho/src/main.ts`, `projects/kho/tsconfig.app.json` |
| `build.options.outputPath` | `dist/kho` (ghi rõ cho Dockerfile, admin đang dùng mặc định) |
| `assets` | `projects/shared/assets` → `shared/assets` như admin; favicon nhúng trong `index.html` như admin nên không cần thư mục `public` |
| `styles`, `stylePreprocessorOptions` | `projects/kho/src/tailwind.css`, `projects/kho/src/styles.scss`; `includePaths` như admin |
| `configurations.production/staging` | `fileReplacements` trỏ `projects/kho/src/environments/*`; budget như admin |
| `serve.options` | host `0.0.0.0`, port **4300**; `buildTarget` `kho:build:*` |
| `test` | Bỏ (bản nháp đã chốt bỏ karma cho kho) |

Không đổi khối `admin` và `lib-components` ở đợt A (đổi tên `sohoa` thuộc đợt B, [07](07-dot-b-cac-buoc.md)). Không thêm `defaultProject`: `npm run build` / `npm start` để nguyên,
dùng script theo app (chốt 2026-12-11).

## tsconfig

- `projects/kho/tsconfig.app.json` extends `../../tsconfig.json`, khai lại toàn bộ `paths` (khai `paths` ở file con thay hẳn của gốc, đường dẫn tính
  từ file con):

```jsonc
"paths": {
    "@/*": ["./src/app/*"],
    "@sh/ui": ["../lib-components/src/public-api.ts"],
    "@env/*": ["./src/environments/*"]
}
```

- `tsconfig.json` gốc: chỉ thêm `{ "path": "./projects/kho/tsconfig.app.json" }` vào `references`; **không** sửa `paths` gốc (admin đang dùng).

## Styles

- Chép **nguyên** `admin/src/tailwind.css` (34 dòng: `@import`, hai `@source`, `@plugin 'tailwindcss-primeui'`, `@custom-variant dark`, khối `@theme`
  đặt lại breakpoint / spacing / cỡ chữ / bo góc theo px) và `admin/src/styles.scss` (85 dòng: `@use` layout / demo / primeicons, lớp `.sk-*`, `.p-toast`).
  Cùng độ sâu thư mục với admin nên đường dẫn tương đối giữ nguyên. Thiếu khối `@theme` thì mọi lớp Tailwind co theo `html { font-size: 14px }`.

## package.json scripts

Thêm, không sửa script cũ:

```jsonc
"start:kho": "ng serve kho",
"build:kho": "ng build kho",
"build:kho:staging": "ng build kho --configuration staging"
```

Thêm luôn `prestart:kho`, `prebuild:kho`, `prebuild:kho:staging` chạy `node scripts/copy-pdf-worker.mjs` như admin (`package.json:13-18`) (chốt
2026-12-11). Worker chép vào `projects/shared/assets/pdf.worker.min.js` nên đã nằm trong `assets` của kho. Kho chưa có màn dùng pdf.js; màn đầu tiên
dùng phải tự đặt `GlobalWorkerOptions.workerSrc = '/shared/assets/pdf.worker.min.js'` như admin `template-page-canvas.component.ts:7`.

## Docker + nginx

Repo chưa có Dockerfile / nginx cho FE nào (01). Mẫu tham khảo: `SmsMarketing/sms-marketing.fe/Dockerfile` (node build → `nginx:stable-alpine`, `ARG APP_ENV`)
và `nginx.conf` (`try_files $uri $uri/ /index.html`, cache tĩnh, **không** proxy API).

- `projects/kho/Dockerfile`, context `sh.fe` (cần cả `lib-components`, `shared`, `scripts`): `ARG APP_ENV=production`; stage build `node:22-alpine` (Angular 21 cần Node ≥ 20.19 / 22.12; mẫu SMS dùng `node:20`) `npm ci` +
  `npm run build:kho -- --configuration $APP_ENV`; stage nginx chép `dist/kho/browser` vào `/usr/share/nginx/html`.
- `sh.fe/.dockerignore` mới: `node_modules`, `dist`, `.angular` (không có thì context gửi cả `node_modules`).
- `projects/kho/nginx.conf`: như SMS Marketing, chỉ SPA `try_files … /index.html` và cache file tĩnh, **không** proxy API: FE gọi thẳng
  `baseUrl` tuyệt đối (chốt 2026-12-11).
- `client_secret` nằm sẵn trong environment đã commit (chốt 2026-12-11), image không cần biến riêng.

## CORS kho.be

Dev đã đúng: `AllowedOrigins = http://localhost:4300` (`kho.be.api/appsettings.json:9`). Môi trường triển khai phải thêm origin FE thật vào
`AllowedOrigins` (FE gọi thẳng API). Cookie `SameSite=Strict` chỉ đi khi FE và API cùng site; khác site thì cookie không đi, cách xử quyết khi triển khai (03).

> **Tiếp:** [06-dot-a-cac-buoc.md](06-dot-a-cac-buoc.md) — các bước đợt A và cách kiểm.
