# 03 — FE app `kho`, thứ tự làm, cách kiểm

Nguồn chép: `sh.fe/projects/sohoa/src/app/features/digital-signature`, `features/packaging` cùng service / model / hằng.
Khuôn: `.claude/fe/kho/architecture/` (route `/kho/...`, `core/` và `shared/` là bản riêng của kho, dùng `@app/ui`).

## Màn

| Route | Chép từ | Khi bê |
|---|---|---|
| `/kho/digital-signature/template`, `template/:id` | `template/*` (danh sách, form, cấu hình + canvas pdf.js) | Y sh; pdf.js đặt `workerSrc = '/shared/assets/pdf.worker.min.js'` |
| `/kho/digital-signature/signing-batch`, `signing-batch-list` | `signing-batch/*`, `signing-batch-list/*` | Bỏ chọn nguồn "Từ dự án", `createFromProject`, khối lô dự án; giữ chọn file / thư mục phẳng |
| `/kho/digital-signature/signature-check` | `signature-check/*` | Y sh |
| `/kho/packaging/config` | `package-config/*` | Y sh |
| `/kho/packaging/package` | `package-session/*` | Y sh |

Kèm: `plugin-setup-dialog`, `plugin-state.service`, `services/{template,signing-batch,plugin,plugin-agent,package-config,package-session}.service.ts`,
model và `shared/constants/{digital-signature,package-config,package-session}.constants.ts`; thêm `pluginUrl` vào 3 file
`environment*.ts` của kho; menu `app.menu.ts` hai nhóm Ký số, Đóng gói theo key quyền.

Lưu ý: ZIP lô ký chạy bằng khung `BackgroundTask` nhưng giữ route và DTO của sh (`POST {id}/zip`, `GET zip/{jobId}`): `jobId` là id
tác vụ nền, trạng thái đổi về 0–3 theo `SigningBatchConst.ZIP_STATUS_*`, nên `createZipJob` / `findZipJob` của FE không đổi. FE so
trạng thái bằng `ZIP_JOB_STATUS` (`digital-signature.constants`), không dùng `BACKGROUND_TASK_STATUS` (0–4).

## Plugin (`Ký số Plugin/Window/ks.plugin`, repo riêng)

Thêm `http://localhost:4300`, `https://localhost:4300` vào `OriginMacDinh` cùng `appsettings.json`, nâng phiên bản, đóng bộ
cài; thêm bản mới vào `Plugin:SupportedVersions` của cả sh và kho. Domain thật của kho thêm khi deploy.

## Thứ tự

| Bước | Việc | Kiểm |
|---|---|---|
| 1 | Hằng, mã lỗi, settings, `DbSchemas.KySo` / `DongGoi`, quyền + seed | `dotnet build` kho |
| 2 | Ký số: entity + migration `kyso`, external chép nguyên, service, runner, job, controller | build + `has-pending-model-changes`; gọi thử API mẫu chữ ký / lô |
| 3 | Đóng gói: đọc Excel, entity + migration `donggoi` + seed, service, job, external dựng gói, controller | build; chạy kiểm + dựng 1 gói mẫu, so cấu trúc với `goi-mau/` |
| 4 | FE ký số + đóng gói, menu, environment | `npm run build:kho` |
| 5 | Plugin thêm origin | Ký thật bằng token trên `localhost:4300` |
| 6 | Tài liệu `.claude/be/kho/architecture`, `.claude/fe/kho/architecture` thêm 2 module | — |

Mỗi bước xong mới sang bước sau. Không commit khi bạn chưa bảo.

## Chưa kiểm được trước

- Ký thật cần token USB và plugin bản mới (bước 5).
- Dung lượng MinIO: nếu ổ còn đầy như ghi chú cũ thì tải file / dựng gói sẽ lỗi, khi đó ghi "chờ MinIO".
