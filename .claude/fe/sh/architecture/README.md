# Kiến trúc Frontend sh.fe

> Angular 21 standalone, zone.js, PrimeNG 21 (theme Aura), Tailwind 4. Phân tầng gọn theo tinh thần clean,
> chia tính năng theo module BE. Đối chiếu code 2026-12-06.

Các màn đã có (theo `features/<module>/<module>.routes.ts`), cùng layout (gốc Sakai), đăng nhập gọi API, guard / interceptor, UI kit `@app/ui` (Prompt OCR là tab của màn Metadata):

| Module | Màn |
|---|---|
| `auth` | Đăng nhập, Người dùng, Vai trò |
| `home` | Trang chủ Admin (`/sohoa`) |
| `core` | Thông báo, Nhật ký, Tiến độ xử lý (tác vụ nền) |
| `construction` | Dự án, Báo cáo tiến độ (`project/:id`), Danh sách văn bản, Nhập liệu, QA, Metadata, Nhập / Xuất dữ liệu, Cấu hình, Hạn dự án |
| `operation` | Chia phiếu, Thành viên dự án, Nhóm nhân viên, Tiền công, Chi phí |
| `digital-signature` | Ký số, Lịch sử ký số, Kiểm tra chữ ký, Mẫu chữ ký |
| `packaging` | Cấu hình đóng gói, Kiểm tra & đóng gói |
| `ai` | Nhà cung cấp AI (danh sách, chi tiết có tab Model và Header thêm), Cấu hình OCR dự án |

## Các tầng

```text
projects/sohoa/src/app/
  core/       Hạ tầng toàn app, mỗi thứ một instance: http, error, layout
  shared/     Dùng chung giữa các màn hình của app: hằng, utils, model environment, dialog / picker riêng app
  models/     Interface DTO, phẳng, mỗi file ứng với một controller BE
  services/   Gọi API BE, phẳng, mỗi file ứng với một controller BE
  features/   Màn hình theo module BE: auth, core, construction, digital-signature, packaging, operation, ai
projects/lib-components   UI kit @app/ui: component app-*, BaseComponent, DataTable, PageHeader, pipe, validator, Page, Utils — không biết gì về app
projects/shared/assets    Chỉ còn tài nguyên tĩnh: SCSS layout, ảnh, font
```

## Chiều phụ thuộc

```text
features  →  services, models, shared, core, @app/ui
services  →  models, core/http, shared/constants, shared/utils
shared    →  core, models, @app/ui
core      →  @app/ui
```

| Tầng | Được import | Không được import |
|---|---|---|
| `@app/ui` | Angular, PrimeNG, thư viện ngoài | Bất cứ gì trong app (`@/*`, `@env/*`) |
| `core` | `@app/ui`, `@env/*` | `shared`, `models`, `services`, `features` |
| `models` | `models` khác | Mọi tầng khác |
| `services` | `models`, `core/http`, `shared/constants`, `shared/utils` | Phần còn lại của `shared`, `features` |
| `shared` | `core`, `models`, `@app/ui` | `services`, `features` |
| `features/<a>` | `services`, `models`, `shared`, `core`, `@app/ui` | `HttpClient` trực tiếp, `features/<b>` khác |

Vì sao: `@app/ui` tách khỏi app để component dùng lại không kéo theo token, router, API. `core` đứng dưới
`features` để một tính năng hỏng không kéo theo hạ tầng; hai tính năng không gọi chéo để xoá / sửa một module
không làm gãy module khác — giống luật module BE không tham chiếu chéo.

## Khởi động và route

```text
main.ts → bootstrapApplication(App, appConfig)
/auth/login            features/auth (AUTH_PUBLIC_ROUTES)
/sohoa                 AppLayout
   ''                  HomeComponent (lazy, loadComponent)
   auth | core | construction | digital-signature | packaging | operation | ai   → <module>.routes.ts (lazy)
/admin/**              chuyển sang /sohoa/** (link cũ, giữ query)
**                     AppNotFoundComponent
```

URL FE `/sohoa/<module>/...` trùng tên module BE `api/v1/<module>/...` để tra hai đầu cùng tên.

## Đọc tiếp

| File | Nội dung |
|---|---|
| [01-workspace.md](01-workspace.md) | `angular.json`, alias import, environment, lệnh build, số đo |
| [02-app-sohoa.md](02-app-sohoa.md) | `app.config.ts`, routing, `core/` (layout, error), `shared/`, `features/` |
| [03-lib-components.md](03-lib-components.md) | UI kit `@app/ui`: component, pipe, validator, `Page`, `Utils` |
| [04-http-auth.md](04-http-auth.md) | `core/auth` (đăng nhập, guard) và `core/http` (interceptor, tải file) |
| [05-conventions.md](05-conventions.md) | **Quy ước code bắt buộc**, bảng "đặt đúng chỗ" |
| [06-them-man-hinh.md](06-them-man-hinh.md) | Các bước thêm một màn hình gọi API BE |
| [07-man-construction.md](07-man-construction.md) | Ghi chú từng màn module `construction`: Metadata (tab Prompt OCR), Dự án, Danh sách văn bản; Báo cáo tiến độ ở file 15 |
| [08-man-nhap-lieu.md](08-man-nhap-lieu.md) | Màn Nhập liệu (PDF + form, nút trước / sau, Lưu, chỉ đọc) và dialog Lịch sử văn bản |
| [09-man-qa.md](09-man-qa.md) | Màn QA (đánh dấu trường Sai, Đạt / Trả lại, banner chỉ đọc, Lần trước sai) |
| [10-man-operation.md](10-man-operation.md) | Màn module `operation`: Thành viên dự án (Admin + Leader theo cặp, chọn cặp trên URL, Thêm / Sửa giá / Gỡ); Nhóm nhân viên (Tạo / Sửa / Xoá, nhóm lệch vai trò); picker cặp dùng chung |
| [11-man-nhap-xuat.md](11-man-nhap-xuat.md) | Màn Nhập / Xuất dữ liệu: wizard import Google Sheet / Excel (chạy thử, tác vụ nền theo `taskId`), tab Xuất Excel / Google Sheet |
| [12-man-cau-hinh.md](12-man-cau-hinh.md) | Màn Cấu hình: kết nối Google (quay về `?google=`), ứng dụng Google (che secret, Đổi), hạn dự án; lưu từng dòng PUT / POST, 409 / 304 |
| [13-man-chia-phieu.md](13-man-chia-phieu.md) | Màn Chia phiếu: cây hộp / hồ sơ, xem trước, giao; phiếu của một người, chuyển / thu hồi phiếu và phụ trách QA |
| [14-man-tien-cong.md](14-man-tien-cong.md) | Màn Tiền công: chế độ Admin / Leader / nhân viên theo cặp, nhóm cột Thực nhận / Giá công ty, dải tổng, Xuất Excel |
| [15-man-bao-cao-tien-do.md](15-man-bao-cao-tien-do.md) | Màn Báo cáo tiến độ: lọc theo URL, các khối (KPI, biểu đồ, nghiệm thu, chất lượng QA), khối Năng suất 2 tab không cần QA, ghi chép kiểm trình duyệt |
| [16-man-han-du-an.md](16-man-han-du-an.md) | Màn Hạn dự án: thẻ job kiểm hạn, Kiểm hạn ngay, tab Dự án cần chú ý (Gia hạn), tab Lịch sử mail, bộ lọc ghi lên URL |
| [17-man-kiem-tra-dong-goi.md](17-man-kiem-tra-dong-goi.md) | Màn Kiểm tra & đóng gói TT05: chọn thư mục, tải theo lô + thử lại, nhớ phiên qua F5, báo cáo sheet, bảng gói, dialog dựng ZIP, tab gói |
| [18-man-ky-so.md](18-man-ky-so.md) | Màn Ký số: mẫu chữ ký (pdf.js kéo thả khối), cài plugin, ký số theo lô (vòng ký với plugin ở máy người dùng, mã phiên, mất phiên) |
| [18-realtime-thong-bao.md](18-realtime-thong-bao.md) | Realtime + Thông báo: `RealtimeService` (hub, nối lại), `NotificationStore`, chuông + popover, bấm tin đi đâu, dialog QA trả lại / chi tiết tác vụ, trang `/sohoa/core/notification` |
| [19-man-tien-do-xu-ly.md](19-man-tien-do-xu-ly.md) | Màn Tiến độ xử lý (tác vụ nền theo SignalR, dialog chi tiết), `PairImportStore` + banner, bảng khoá nút từng màn khi cặp đang import |
| [20-man-ai-nha-cung-cap.md](20-man-ai-nha-cung-cap.md) | Màn Nhà cung cấp AI: danh sách, chi tiết, dialog API key, tab Model + form model, quyền theo nút, bẫy mẫu request JSON |
| [21-man-trang-chu.md](21-man-trang-chu.md) | Trang chủ Admin: `?range=` 7 / 30 / 90, các khối dùng chung `features/home`, 6 thẻ (không cuộn từ 1201 px), biểu đồ luỹ kế / sản lượng, trạng thái, năng suất, Cần chú ý |
| [22-man-trang-chu-vai.md](22-man-trang-chu-vai.md) | Trang chủ Leader / Nhập liệu / QA: chọn trang theo vai, quyền từng khối, dropdown dự án và ẩn phần QA, dải văn bản gần nhất, phiếu / đợt QA |
| [23-man-chi-phi.md](23-man-chi-phi.md) | Màn Chi phí (Admin): dải 4 số, hai tab theo dự án / theo người, dòng tổng `footerCells`, dialog chi tiết, mở Tiền công theo `?projectId=` |
| [24-man-cau-hinh-ocr.md](24-man-cau-hinh-ocr.md) | Màn Cấu hình OCR dự án: chọn model / prompt / trang theo cặp, đọc thử một văn bản, OCR cả dự án |
| [25-man-cham-mau-qa.md](25-man-cham-mau-qa.md) | Chấm mẫu QA: hộp cấu hình, phân QA theo người nhập ở Chia phiếu, khối phiếu ở danh sách văn bản, tin chấm mẫu |

## Nguyên tắc không đổi

- Component / directive / pipe **standalone**, tự khai `imports`; không tạo NgModule.
- Import chéo tầng bằng alias (`@/*`, `@app/ui`, `@env/*`), không `../../../`.
- Màn hình ở `features/<module-be>/`; service ở `services/`, model ở `models/`, đặt tên theo controller BE.
- Component không gọi `HttpClient` trực tiếp, không tự gắn token, không tự toast lỗi HTTP.
- Hợp đồng API theo BE: envelope `{ status, data, code, message }` — xem
  [../../be/architecture/06-shared.md](../../../be/sh/architecture/06-shared.md).
- Comment và tách hàm theo luật chung của BE ([../../be/architecture/07-conventions.md](../../../be/sh/architecture/07-conventions.md)): comment chỉ ở task từ trung bình trở lên, không xé nhỏ hàm.

> **Tiếp:** [01-workspace.md](01-workspace.md) — cấu hình workspace và build.
