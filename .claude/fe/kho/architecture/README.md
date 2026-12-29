# Kiến trúc FE app kho (projects/kho trong sh.fe)

> Web "Kho lưu trữ số", app thứ hai của workspace `sh.fe`, gọi API `kho.be`. Đối chiếu code 2026-12-11 (đợt A và B của
> [plan dựng base](../plans/dung-base-kho-fe/README.md) đã thi công); 2026-12-15 thêm ký số, đóng gói theo
> [plan bê từ sh](../../../be/kho/plans/ky-so-dong-goi/README.md).

Angular 21 standalone, zone.js, PrimeNG 21 Aura, Tailwind 4, dùng chung `lib-components` (`@app/ui`) và `projects/shared/assets` với app
`sohoa`. Khuôn code theo màn mẫu user / role / audit-log của sohoa: service + model phẳng, `api = apiUrl(...)`, `http = inject(HttpClient)`,
`BaseComponent`, `DataTable`, `PageHeader` và component `app-*` đều lấy từ `@app/ui`.

## Mục lục

| Phần | Nội dung |
|---|---|
| [01-workspace.md](01-workspace.md) | angular.json, tsconfig, environment, scripts, Docker / nginx |
| [02-auth-http-realtime.md](02-auth-http-realtime.md) | Đăng nhập chỉ cookie, `client_secret`, interceptor, guard, SignalR, chuông |
| [03-man-va-ban-chep.md](03-man-va-ban-chep.md) | Route, menu, màn; phần chép từ sohoa và chỗ khác bản gốc |
| [04-tai-lieu-luu-tru.md](04-tai-lieu-luu-tru.md) | Dữ liệu lưu trữ (Phông → Hồ sơ → Văn bản), nạp gói, thông tin hồ sơ, so trùng, văn bản lưu trữ, sửa đặc tả + Lịch sử sửa, `pdf-viewer` |
| [05-kiem-tra-tai-lieu.md](05-kiem-tra-tai-lieu.md) | Kiểm tra tài liệu: kế hoạch năm, đợt kiểm, bảng lỗi, biên bản PL7_01 |
| [06-khai-thac.md](06-khai-thac.md) | Khai thác: màn Công bố, hộp đề xuất / hạ mức, trưng bày chuyên đề, tra cứu cho độc giả |
| [07-so-phuong-tien.md](07-so-phuong-tien.md) | Sổ phương tiện lưu trữ: bảng, lọc, cờ hạn chuyển đổi, hộp thêm / sửa, đổi trạng thái |
| [08-huy-tai-lieu.md](08-huy-tai-lieu.md) | Danh mục hết giá trị: bảng phẳng hồ sơ / tài liệu, quét, gia hạn, ghi chú, kết xuất DM_HETGT; đề nghị hủy: lập, thẩm định, quyết định, thực hiện |
| [09-doc-gia-va-phieu.md](09-doc-gia-va-phieu.md) | Đăng ký và duyệt độc giả, giỏ phiếu, phiếu đọc / sao / cung cấp thông tin, xét, duyệt đợt, cấp bản, theo dõi hạn, sổ |
| [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md) | Phê duyệt thu nộp: danh sách, chi tiết, tab Văn bản (sinh, ký); khối Kết quả của cơ quan nộp; hồ sơ quá trình; nguồn nộp đến hạn |
| [11-sao-luu.md](11-sao-luu.md) | Sao lưu và phục hồi: lượt sao lưu, tệp lỗi, biên bản, sự cố, phục hồi theo hồ sơ |
| [12-kiem-chu-ky.md](12-kiem-chu-ky.md) | Kiểm chữ ký định kỳ: số liệu lượt kiểm, gia hạn dấu thời gian, hộp Phiên bản, `pdf-dialog` |
| [13-trang-chu-so-lieu.md](13-trang-chu-so-lieu.md) | Trang chủ: thẻ số liệu, biểu đồ theo ngày, mức công bố, việc cần chú ý và link lọc sẵn, xuất Excel |

## Lệnh (chạy trong `sh.fe`)

| Lệnh | Việc |
|---|---|
| `npm run start:kho` | Dev server cổng 4300 (khớp `AllowedOrigins`, `AuthServer:AppUrl` của kho.be) |
| `npm run build:kho` | Bản production ra `dist/kho` |
| `npm run build:kho:staging` | Bản staging |

Sửa `lib-components` hoặc `projects/shared/assets` thì build **cả** `build:sohoa` và `build:kho`.

## Thư mục `projects/kho/src/app`

| Thư mục | Nội dung |
|---|---|
| `core/` | `auth` (service, guard), `http` (3 interceptor, `http-context`, `download.service`), `error`, `layout`, `notification`, `realtime` |
| `shared/` | `components/background-task-detail-dialog`, `components/pdf-viewer`, `components/pdf-dialog`, `constants`, `models/environment.models.ts`, `utils` |
| `models/`, `services/` | user, role, audit-log, background-task, notification, shared; template, signing-batch, system-signing, plugin, plugin-agent, signature-tool, package-config, package-session; archive-dossier, archive-document, archive-import (accession), preservation-event, topic, fonds; access-log; reader, usage-request, usage-info, usage-copy, usage-cart, tracking, ledger; dashboard |
| `features/` | `auth` (login, access, error, user, role), `core` (audit-log, background-task, notification, search-index), `digital-signature`, `packaging`, `archive` (fonds, dossier, document, topic), `usage` (access-log, search, publish, reader, request, my-request, tracking, ledger), `home` |

Lưu ý: `tsconfig.app.json` có `include: src/**/*.ts`, nên mọi file trong `src` đều được biên dịch dù chưa ai import; không để file
chép thừa nằm trong `src`.
