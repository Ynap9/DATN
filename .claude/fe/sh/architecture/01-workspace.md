# Workspace và build

> **Phần 1/13** · mục lục: [README.md](README.md)

## angular.json

| Project | Loại | Root | Ghi chú |
|---|---|---|---|
| `sohoa` | application | `projects/sohoa` | Web thi công số hoá. Builder `@angular/build:application`, prefix `app`, style `scss` |
| `kho` | application | `projects/kho` | Web kho lưu trữ số, xem [fe/kho](../../kho/architecture/README.md) |
| `lib-components` | library | `projects/lib-components` | UI kit `@app/ui`, entry `src/public-api.ts`, prefix `app`; **không build riêng**, hai app import thẳng mã nguồn |

`projects/shared/` không còn là project Angular, chỉ giữ `assets/` (SCSS layout, ảnh, font).

Build `sohoa`:

- copy `projects/shared/assets` ra `shared/assets` (đường dẫn ảnh trong `BaseConsts` dùng tiền tố này);
- `stylePreprocessorOptions.includePaths`: `projects/shared/assets`, `projects/shared/assets/layout`;
- style: `sohoa/src/tailwind.css` rồi `sohoa/src/styles.scss` (import `layout.scss`, `demo.scss`, `primeicons`);
- production thay `sohoa/src/environments/environment.ts` bằng `environment.prod.ts`, staging bằng `environment.staging.ts`;
- budget production: initial cảnh báo 2 MB / lỗi 3 MB; style mỗi component cảnh báo 8 kB / lỗi 16 kB.

Lưu ý: `ng build lib-components` không chạy được: `ng-packagr` chưa cài. Không cần cài — lib chỉ được dùng qua alias.

## Alias import (`tsconfig.json`)

| Alias | Trỏ tới | Dùng cho |
|---|---|---|
| `@app/ui` | `projects/lib-components/src/public-api.ts` | Component `app-*` của lib, `BaseComponent`, `DataTable`, `PageHeader`, pipe, validator, `Page`, `Utils`, hằng UI |
| `@/*` | `projects/sohoa/src/app/*` | `@/core/http/http-context`, `@/services/role.service` |
| `@env/*` | `projects/sohoa/src/environments/*` | `@env/environment` |

```typescript
import { AppTableComponent, BaseComponent, Page } from '@app/ui';
import { environment } from '@env/environment';
```

Trong cùng một tầng (cùng tính năng, cùng thư mục `core/auth`…) vẫn import tương đối `./`, `../`.
Lưu ý: Bên trong `lib-components` **không** dùng alias nào và không import `public-api` của chính nó (dễ vòng import);
import trực tiếp file, ví dụ `'../../shared/models/page'`.

## Environment

| File | `api` | Dùng khi |
|---|---|---|
| `sohoa/src/environments/environment.ts` | `http://localhost:5265` | Mặc định, dev |
| `sohoa/src/environments/environment.prod.ts` | `''` (cùng origin) | `fileReplacements` của cấu hình production |
| `sohoa/src/environments/environment.staging.ts` | `''` (cùng origin) | `npm run build:sohoa:staging` |
| `app/shared/models/environment.models.ts` | — | Interface `IEnvironment` |

Lưu ý: `IEnvironment` phải ở file riêng: bản prod thay chỗ `environment.ts`, nếu prod import `./environment` thì nó tự
import chính nó và build production lỗi `TS2724`.

## Lệnh

```bash
npm run start:sohoa       # ng serve sohoa, cổng 4200
npm run build:sohoa       # ng build sohoa, cấu hình production
npx ng build sohoa --configuration development
```

Đo ngày 2026-10-28 trên máy dev, sau khi dựng lại kiến trúc:

| Lệnh | Initial | Trước đó |
|---|---|---|
| `ng build sohoa --configuration development` | 2,16 MB | 2,33 MB (standalone), 5,95 MB (NgModule) |
| `npm run build:sohoa` | 720,58 kB, transfer ≈ 154 kB | 791,95 kB |

Đợt này bỏ `LibHelperService`, `ShComponentBase` cũ, pipe `imageResize` cùng gói `crypto-js`; chưa đo riêng từng
phần đóng góp bao nhiêu. Còn 1 cảnh báo `moment` không phải ESM — từ `utils.ts`.

> **Tiếp:** [02-app-sohoa.md](02-app-sohoa.md) — khung ứng dụng sohoa và ba tầng `core` / `shared` / `features`.
