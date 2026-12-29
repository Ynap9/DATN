# Màn, menu và bản chép từ sohoa

> **Phần 3/7** · trước: [02-auth-http-realtime.md](02-auth-http-realtime.md) · mục lục: [README.md](README.md) · tiếp: [04-tai-lieu-luu-tru.md](04-tai-lieu-luu-tru.md)

## Route và menu

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/auth/login`, `/auth/access` (403), `/auth/error` | Công khai | Không |
| `/kho` | Trang chủ: [số liệu kho](13-trang-chu-so-lieu.md), không có quyền thì chỉ page-header | Đăng nhập (số liệu cần `Core.Dashboard.View`) |
| `/kho/auth/user`, `/kho/auth/role` | Người dùng (thêm, gán vai trò, xoá), Vai trò + gán quyền | `Menu.Auth` |
| `/kho/core/audit-log` | Nhật ký hệ thống | `Function.Core.AuditLog.View` |
| `/kho/core/background-task` | Tiến độ xử lý | `Function.Core.BackgroundTask.View` |
| `/kho/core/search-index` | Chỉ mục tìm kiếm ([be 19-2](../../../be/kho/architecture/19-2-chi-muc-tim-kiem.md)): số liệu, tab Dữ liệu chỉ mục (chữ từng trang trong DB, bấm nội dung xem cả trang), tab Hồ sơ lỗi + Thử lại, Dựng lại toàn bộ. Tiến độ theo SignalR; còn hồ sơ chờ hoặc đang dựng thì hỏi lại 10 giây một lần | `Function.Core.SearchIndex.Manage` |
| `/kho/core/notification` | Thông báo (không có trên menu, mở từ chuông) | Đăng nhập |
| `/kho/digital-signature/template`, `template/:id` | Mẫu chữ ký, cấu hình mẫu | `Menu.DigitalSignature.Template` hoặc `Function.DigitalSignature.Template.View` |
| `/kho/digital-signature/signing-batch`, `signing-batch-list` | Ký số (bước 1 chọn nguồn Từ máy / Từ kho lưu trữ: chọn phông + lần nạp, hệ thống đưa tệp chưa ký vào lô; `?fondsId=&accessionId=` chọn sẵn từ tab Lần nạp của phông, `?batchId=` mở lô có sẵn), Lịch sử ký số | `Menu.DigitalSignature.SigningBatch`, `Function.DigitalSignature.SigningBatch.View` hoặc `Function.DigitalSignature.SystemSign` (người chỉ có `SystemSign` không thấy ô tải file lên) |
| `/kho/digital-signature/signature-check` | Kiểm tra chữ ký | `Function.DigitalSignature.Verify` |
| `/kho/packaging/config` | Cấu hình đóng gói | `Menu.Packaging.Config` hoặc `Function.Packaging.Config.View` |
| `/kho/packaging/package` | Kiểm tra & đóng gói | `Menu.Packaging.Package` hoặc `Function.Packaging.Package.Build` |
| `/kho/category/agency`, `agency/:id` | Cơ quan nộp: danh sách, chi tiết, tab Tài khoản (cấp / xoá tài khoản cơ quan nộp) | `Menu.DanhMuc.Agency` hoặc `Function.DanhMuc.Agency.View` |
| `/kho/category/document-type`, `document-type/:id` | Loại tài liệu: danh sách 32 loại (số trường TT05 + nội bộ, số cờ, số văn bản); màn chi tiết sửa tại chỗ tên hiển thị, 3 cờ (Cho sửa khoá ở docId / typeName), kéo đổi thứ tự (chỉ khi ô tìm trống) rồi Lưu cả bảng; hộp thêm / sửa / xoá trường nội bộ (mã gợi ý camelCase từ tên) và chép cấu hình từ loại khác, bảng còn sửa dở thì hỏi lưu trước; rời trang khi chưa lưu thì hỏi (`unsavedChangesGuard` + `beforeunload`); chỉ có quyền View thì bảng chỉ đọc | `Menu.DanhMuc.DocumentType` hoặc `Function.DanhMuc.DocumentType.View`; sửa cần `.Update` |
| `/kho/category/form-template`, `form-template/:code` | Biểu mẫu: danh sách 12 mẫu; màn sửa ô chữ (trái), PDF dựng lại khi rời ô đã đổi (giữa, `pdf-viewer`), trường số liệu (phải); "Xem trước PDF" mở tab mới với dữ liệu mẫu; rời trang khi chưa lưu thì hỏi (`unsavedChangesGuard` + `beforeunload`) | `Menu.DanhMuc.FormTemplate` hoặc `Function.DanhMuc.FormTemplate.View` |
| `/kho/category/business-rule` | Quy tắc nghiệp vụ: tab Hạn và giới hạn (lọc nhóm + tìm, sửa ô Giá trị ngay trên dòng, số lẻ hiện dấu phẩy); tab Ngày nghỉ gồm Lịch nghỉ (chọn năm, sinh / sinh lại khi Dự kiến, thêm / sửa / xoá dòng, xác nhận) và Quy tắc ngày lễ (thêm / sửa, bật tắt lưu ngay, thẻ Sinh lịch tự động); tab đang mở giữ ở query `tab`, `sub`; chỉ có quyền View thì ẩn mọi nút ghi | `Menu.DanhMuc.Rule` hoặc `Function.DanhMuc.Rule.View`; sửa cần `.Update` |
| `/kho/archive/...` | Dữ liệu lưu trữ (Phông → Hồ sơ → Văn bản), xem [04-tai-lieu-luu-tru.md](04-tai-lieu-luu-tru.md) | `Function.BaoQuan.Archive.View` |
| `/kho/archive/signature-check` | Kiểm chữ ký định kỳ, xem [12-kiem-chu-ky.md](12-kiem-chu-ky.md) | `Menu.BaoQuan.Signature` + `Function.BaoQuan.Signature.View` |
| `/kho/archive/backup`, `backup/run/:id`, `backup/incident/:id` | Sao lưu và phục hồi, xem [11-sao-luu.md](11-sao-luu.md) | `Menu.BaoQuan.Backup` + `Function.BaoQuan.Backup.View` |
| `/kho/archive/storage-medium` | Sổ phương tiện lưu trữ, xem [07-so-phuong-tien.md](07-so-phuong-tien.md) | `Menu.BaoQuan.StorageMedium` + `Function.BaoQuan.StorageMedium.View` |
| `/kho/disposal/list` | Danh mục tài liệu hết giá trị, xem [08-huy-tai-lieu.md](08-huy-tai-lieu.md) | `Menu.Huy.DisposalList` + `Function.Huy.DisposalList.View` |
| `/kho/disposal/proposal` (+ `:id`) | Đề nghị hủy, xem [08-huy-tai-lieu.md](08-huy-tai-lieu.md) | `Function.Huy.Disposal.View` |
| `/kho/usage/search`, `search/:dossierId` | Tra cứu cho độc giả, xem [06-khai-thac.md](06-khai-thac.md) | `Menu.SuDung.Search` hoặc `Function.SuDung.Search` |
| `/kho/usage/access-log` | Nhật ký truy cập (chỉ đọc): lọc khoảng ngày (mặc định 30 ngày, hai ô Từ / Đến), người (`GET users`), hành động, mã hồ sơ chứa chuỗi; 50 dòng / trang; Xuất Excel theo đúng bộ lọc, lỗi (quá 100.000 dòng, ngày sai) hiện toast. BE: [09-module-su-dung.md](../../../be/kho/architecture/09-module-su-dung.md) | `Menu.SuDung.AccessLog` hoặc `Function.SuDung.AccessLog.View` |
| `/kho/usage/search-keyword` | Từ khoá đã tìm (chỉ đọc), tab cạnh Nhật ký truy cập và cùng quyền: lọc khoảng ngày (mặc định 30 ngày), người, nhóm, từ khoá không phân biệt dấu; 20 dòng / trang; Xuất Excel. BE: [19-tim-toan-van.md](../../../be/kho/architecture/19-tim-toan-van.md) |
| `/kho/submission/registration` (+ `new`, `:id`) | Đăng ký nộp: cơ quan thấy cột / lọc của mình, kho thêm cột + lọc cơ quan, hạn trả lời quá hạn tô đỏ. Chi tiết 4 tab (thông tin theo điểm TT05, mục lục sửa tay / Excel, văn bản đề nghị PDF, lịch sử) + tab Gói đã nộp khi trạng thái từ Đã đồng ý (`registration-packages`: đối chiếu thiếu / đủ, nộp nhiều ZIP kèm Từ số – Đến số, lỗi / cảnh báo từng gói, xoá gói lỗi, 4 nhóm tài liệu kèm theo; gói Đang kiểm nghe SignalR rồi tải lại danh sách, không gọi API tác vụ nền vì cơ quan không có quyền). Đăng ký Trực tiếp hiện nhãn Trực tiếp với mọi người xem; viên chức có `Receive` thấy thêm nút "Nộp gói (trực tiếp)" (mở tab rồi mở hộp của tab, nút trong tab ẩn) và "Biên bản thu nộp" (`registration-handover`, phần tự điền chỉ đọc, Lưu / Lưu và tải DOCX); kho ghi ý kiến từng dòng (lưu khi rời ô), trả lại / đồng ý / từ chối qua hộp thoại. `new` chỉ theo `.Submit`. BE: [10-module-thu-nop.md](../../../be/kho/architecture/10-module-thu-nop.md) | `Function.ThuNop.Registration.Submit` / `.View` / `.Review` |
| `/kho/submission/receive` (+ `:registrationId`) | Tiếp nhận: danh sách từ Chờ tiếp nhận trở đi, hạn phê duyệt đỏ khi quá. Chi tiết: 10 thông tin Đ23.1, nút Tiếp nhận; khi Đang xử lý dải đếm, bảng hồ sơ Chờ duyệt (bấm mũi tên đầu dòng mở dòng con văn bản ngay dưới hồ sơ, một hồ sơ một lúc, bằng mở rộng dòng của `DataTable`: Đạt lưu ngay, Không đạt nhập lý do lưu khi rời ô, xem PDF trong hộp, Đánh Đạt các văn bản còn lại, Không đạt cả hồ sơ; bấm cột Trùng mở màn so trùng kèm `returnUrl`), hộp Báo cáo (`receive-report`, Lưu / Tải DOCX), Trình phê duyệt. Đã trình chỉ đọc; Hoàn thành chia tab, xem [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md). Màn so trùng nhận hồ sơ Chờ duyệt: quyết bằng quyền Receive qua API thu nộp | `Function.ThuNop.Receive` |
| `/kho/submission/approval` (+ `:registrationId`) | Phê duyệt thu nộp, xem [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md) | `Function.ThuNop.Approve` |
| `/kho/submission/due` | Nguồn nộp đến hạn (tab của mục Đăng ký nộp), xem [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md) | `Function.ThuNop.Due.View` |
| `/kho/submission/report/:registrationId` | Hồ sơ quá trình chỉ xem, mở từ link báo cáo thu nộp | `Function.ThuNop.Report.View` / `Receive` / `Approve` |
| `**` | `AppNotFoundComponent` (404) | Không |

Menu (`app.menu.ts`, token `APP_MENU`, kiểu `AppMenuGroup[]`) chia theo phân hệ: Trang chủ đứng riêng, rồi Thu nộp (Đăng ký nộp, Tiếp nhận, Phê duyệt),
Lưu trữ (Dữ liệu lưu trữ, Bảo quản, Hủy tài liệu), Khai thác (Tra cứu, Công bố, Sổ và nhật ký), Ký số (Ký số, Lịch sử ký số, Mẫu chữ ký,
Kiểm tra chữ ký), Đóng gói (Kiểm tra & đóng gói, Cấu hình đóng gói), Hệ thống (Danh mục, Quản trị). Mặc định mở hết mọi phân hệ, bấm tên phân hệ để đóng / mở; phân hệ đã đóng nhớ ở `localStorage` (`kho_menu_closed_groups`), đổi sang màn thuộc phân hệ đang đóng thì tự mở lại. Mục có
`tabs` gom nhiều màn cùng loại dữ liệu: bấm mục vào tab đầu tiên được quyền, `app-hub-tabs` (trên `router-outlet`) hiện hàng tab khi
đang ở đúng màn danh sách của một tab và mục có từ 2 tab được quyền; màn chi tiết không hiện tab. `MenuService` (cấp ở `AppLayout`)
lọc quyền tới từng tab, tính mục đang sáng (mặc định sáng cả màn con `routerLink/...`, `exact` cho Trang chủ, `match` cho đường dẫn
con nằm ngoài, như hồ sơ / văn bản thuộc Dữ liệu lưu trữ). Người thấy không quá 5 mục (độc giả, cơ quan nộp) có menu phẳng, không
tên phân hệ, không ô tìm. Ô "Tìm chức năng" (Ctrl K, Esc xoá) lọc theo tên mục và tên tab, bỏ dấu. Thanh bên thu gọn chỉ còn icon mọi mục.
Màn mới thêm vào menu: thêm `tabs` vào mục cùng loại dữ liệu nếu có, không thì thêm mục vào đúng phân hệ.

Form nhập: thêm class `kho-form` vào thẻ form (khai ở `styles.scss` của kho). Các ô `app-input-text`, `app-select`, `app-input-number`,
`app-calendar`… trong lib tự vẽ nhãn mỗi loại một kiểu (cỡ chữ, khoảng cách, nhãn cùng dòng), đặt cạnh nhau trong lưới thì cột lệch;
`kho-form` đưa mọi nhãn lên trên, cách đều 6px, ô rộng hết cột. Ô chỉ đọc (tự lấy / tự tính) viết `div.kho-field` gồm `span.kho-field-label`
và `div.kho-field-value` (cao bằng ô nhập), chữ phụ trong ô dùng `span.kho-field-hint`. Không sửa nhãn trong lib vì sohoa đang dùng.
Lưu ý: đặt ô xám tự vẽ (`text-xs` + `px-3 py-2`) cạnh ô của lib là nguyên nhân lệch dòng ở màn Đăng ký nộp; dùng `kho-field` thay vì tự vẽ.

Nút sửa / thêm / cấp tài khoản ẩn
theo `isGranted` của key `Update`; nút xoá tài khoản theo `Function.Auth.User.Delete` (gọi API xoá người dùng).

Lưu ý: `isGranted` so key thô, không suy theo cây như BE. Vai trò nghiệp vụ chỉ được cấp key `Function.*`, nên mục menu và route
khai cả `[MENU_X, FUNCTION_X_VIEW]`; khai mỗi `MENU_X` thì người chỉ có quyền xem không thấy mục.

Bẫy: API trả file (xem trước biểu mẫu) báo lỗi bằng JSON `ApiResponse` với HTTP 200, nên service nhận `responseType: 'blob'` và màn
xét `blob.type` trước khi đưa cho `pdf-viewer`; đừng coi mọi blob 200 là PDF. Tab xem trước mở trước khi gọi API để không bị chặn bật cửa sổ. Dựng lại PDF đánh số từng lần gọi, chỉ nhận
kết quả lần mới nhất: rời hai ô liên tiếp mà lần cũ về sau thì PDF sẽ không khớp ô đang hiện.

## Phần dùng chung qua lib

`DataTable`, `PageHeader` (kèm breadcrumb), `StatusBadge`, `TblAction`, `BaseComponent`, `SharedImports`, `IBaseResponse*`, model / hằng bảng
lấy từ `@app/ui`, không còn bản chép trong kho. Nút trang chủ của page-header theo token `APP_HOME_URL` = `/kho` khai ở `app.config.ts`; bảng đang tải giữ hàng tiêu đề, vòng quay trong thân bảng (token `DATA_TABLE_LOADING_IN_BODY` = `true` cũng khai ở đó).

## Phần chép hẳn, đã sửa cho kho

| Phần | Khác sohoa |
|---|---|
| `core/layout` | Tên "Kho lưu trữ số", logo về `/kho`; bỏ khung breadcrumb trên topbar (luôn trống), bỏ thành phần chết (`AppFooter`, các signal không ai đọc) |
| `core/auth`, `core/http` | Thêm `client_secret`; bỏ `postConnectAuthorize` (PKCE) và dòng code bị comment; `download.service` chép nguyên (ký số, đóng gói tải file) |
| `core/realtime`, `core/notification` | Không chép `pair-import.store`; store bỏ toast và tên dự án; action service viết lại: tin hồ sơ lưu trữ mở màn theo `refId`, có `backgroundTaskId` thì mở chi tiết tác vụ nền |
| `shared/constants` | `ADMIN_ROLE = KhoAdmin`; quyền chỉ key Auth / Core đang dùng cùng key ký số, đóng gói; loại tác vụ `DEV_DELAY`, `SIGNING_BATCH_ZIP`, `PACKAGE_VERIFY`, `PACKAGE_BUILD`; loại nhật ký bỏ `Export`; URL `/kho/...`; bỏ hằng PKCE, `PAIR_IMPORT_CHANGED` |
| `digital-signature.constants`, `package-session.constants` | Mã lỗi theo số của kho.be (`5619`, `6704`...); thêm `ZIP_JOB_STATUS` (0–3) và `JOB_POLL_MS` thay phần lấy từ `submission.constants` của sohoa |
| `features/digital-signature` | Bỏ nguồn "Từ dự án" ở màn Ký số (chọn dự án, `?projectId=`, lô của dự án, ước thời gian lô dự án); model / service bỏ `projectId`, `projectName`, `findSignableProjects`, `createFromProject` |
| `features/packaging` | Chép nguyên, chỉ đổi chỗ lấy `JOB_POLL_MS` |
| `models`, `services` | Bỏ trường dự án / loại văn bản, `isPassed`, `findReturnedSubmissions`, `changePassword`, `update` (sửa mình), `sort`; `ICreateRole` không có `id` (khớp `CreateRoleDto`) |
| `features/auth/login` | Chữ và khối giới thiệu theo kho ("từ nộp lưu đến khai thác": Nộp lưu, Bảo quản, Khai thác, Hủy tài liệu); bỏ hàm đăng nhập Google / PKCE và field không dùng |
| `features/core` | Tiến độ xử lý: bỏ lọc và cột dự án, người không phải quản trị chỉ thấy tác vụ mình tạo; Thông báo: bỏ lọc và cột dự án, một thao tác "Xem chi tiết" |

Không chép: màn thi công (`construction`, `operation`, `ai`, `home/*`), `callback.ts`, `*.spec.ts`, các util không ai import.

Lưu ý: mã lỗi BE của kho khác sh ở ký số / đóng gói (thêm 5000 / 6000). Chép thêm màn nào so `code` của API thì đổi hằng theo
`kho.be.shared/HttpRequest/Error/ErrorCodes.cs`, không giữ số của sohoa.

## Đã kiểm ký số, đóng gói

Ngày 15/12/2026, chạy Chrome ẩn điều khiển qua CDP; FE chạy cổng 4300, kho.be chạy trên `KHO_DB` đã áp `AddKySo` / `AddDongGoi`; tài khoản admin.

- Mở được 8 màn, không lỗi console hay HTTP: Mẫu chữ ký, cấu hình mẫu TT05 (file PDF mẫu, khối khoá góc phải), Ký số (chỉ còn nguồn
  tải từ máy, popup cài plugin khi plugin chưa chạy), Lịch sử ký số, Kiểm tra chữ ký, Cấu hình đóng gói, Kiểm tra & đóng gói,
  Tiến độ xử lý.
- Gọi API: tạo / xoá lô, kiểm tra chữ ký một PDF, tải Excel mẫu, tạo / huỷ phiên đóng gói. Bắt đầu kiểm khi phiên chưa có file
  trả `6704`, phiên không tồn tại trả `6706`; hai mã khớp hằng FE.

- MinIO (bucket `kho` tạo cùng ngày): tải PDF vào lô (bỏ file trùng tên / không phải PDF), đọc lại file nguồn khớp byte, xoá file;
  ZIP khi lô chưa có file ký trả `5645`. Phiên SIP hồ sơ thư mục thử H49.64.33.2001.160 (Excel điền 1 hồ sơ + 1 văn bản, 1 PDF): kiểm
  chạy nền ra Cảnh báo (PDF chưa ký số, không phải PDF/A), dựng gói xong, tải ZIP qua link ký sẵn; cấu trúc ZIP khớp gói mẫu thông tư
  (`METS.xml`, `EAD.xml`, `rep1/METS.xml`, `data/<docId>.pdf`, `EAD_DOC_<docId>.xml`, 8 file `schemas/*.xsd`).
- Lỗi tìm được khi kiểm: danh sách Lịch sử ký số ra cả lô đã xoá (BE, xem bẫy `IgnoreQueryFilters` ở
  [../../../be/kho/architecture/02-domain-data.md](../../../be/kho/architecture/02-domain-data.md)); đã sửa và gọi lại.

Chưa kiểm: ký thật bằng token (cần plugin 3.2.0), ZIP lô đã ký, ảnh dấu / chữ ký tay của mẫu. Kéo thả thư mục vào màn ký đọc qua `readDroppedFiles`, lấy PDF ở cả thư mục con.

> **Tiếp:** [04-tai-lieu-luu-tru.md](04-tai-lieu-luu-tru.md) — màn hồ sơ, văn bản lưu trữ và nạp gói.
