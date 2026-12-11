# Ứng dụng sohoa (web thi công)

> **Phần 2/13** · trước: [01-workspace.md](01-workspace.md) · mục lục: [README.md](README.md)

`projects/sohoa/src/app`. Bootstrap bằng `bootstrapApplication(App, appConfig)` trong `main.ts`.

## Thư mục

| Thư mục / file | Chứa gì |
|---|---|
| `app.ts`, `app.config.ts`, `app.routes.ts` | Component gốc (chỉ `router-outlet`), provider toàn app, route gốc |
| `core/http/` | Interceptor dạng hàm, `HttpContextToken`, `DownloadService` — xem [04-http-auth.md](04-http-auth.md) |
| `core/error/` | `GlobalErrorHandler` |
| `core/layout/` | `app-layout`, `app-topbar`, `app-notification-bell`, `app-sidebar`, `app-menu`, `app-menuitem`, `app-footer`, `layout.service.ts`, `layout.models.ts` |
| `core/realtime/`, `core/notification/` | Kết nối SignalR, `NotificationStore`, `NotificationActionService` — xem [18-realtime-thong-bao.md](18-realtime-thong-bao.md); `PairImportStore` (cặp đang import) — xem [19-man-tien-do-xu-ly.md](19-man-tien-do-xu-ly.md) |
| `shared/components/` | Component riêng app (`background-task-detail-dialog`, `pair-import-banner`, `project-pair-picker`…); `DataTable`, `PageHeader`, `StatusBadge`, `TblAction` ở lib ([03](03-lib-components.md)) |
| `features/home/` | Trang chủ `/sohoa` (xem [21](21-man-trang-chu.md)) |
| `features/<module>/` | `auth`, `core`, `construction`, `digital-signature`, `packaging`, `operation`, `ai` — mỗi module một `<module>.routes.ts` |

Lưu ý: `core/` (hạ tầng FE) khác `features/core/` (màn hình của module BE `Core`: nhật ký, job nền). Đừng đặt màn hình
nhật ký vào `app/core/`.

## app.config.ts cung cấp gì

| Provider | Vì sao ở gốc |
|---|---|
| `provideBrowserGlobalErrorListeners()` | Đưa lỗi ngoài Angular vào `GlobalErrorHandler` |
| `provideZoneChangeDetection({ eventCoalescing: true })` | Chạy zone.js, cần `polyfills: ["zone.js"]` trong `angular.json` |
| `provideRouter(routes)` | Route gốc |
| `provideHttpClient(withInterceptors([baseUrlInterceptor, httpErrorInterceptor]))` | Thứ tự: ghép base URL → bắt lỗi HTTP |
| `{ provide: APP_MENU, useValue: APP_MENU_ITEMS }` | Menu khai ở `app/app.menu.ts`, thêm mục không phải sửa `core` |
| `{ provide: APP_HOME_URL, useValue: '/sohoa' }` | Đích nút trang chủ trên breadcrumb của `PageHeader` (lib); kho khai `/kho` |
| `provideAnimationsAsync()` | `app-table` dùng `trigger()` của `@angular/animations` |
| `providePrimeNG({ theme: { preset: Aura, options: { darkModeSelector: false } } })` | Theme chung, tắt dark mode |
| `ErrorHandler` → `GlobalErrorHandler` | Lỗi tải chunk lazy (deploy bản mới khi tab cũ còn mở) thì reload trang |
| `MessageService`, `DialogService`, `ConfirmationService` | Một instance cho toast / dialog / confirm |

Lưu ý: `provideAnimationsAsync` bị đánh dấu deprecated từ Angular 20.2 nhưng vẫn chạy; đừng gỡ khi `app-table` còn
dùng `trigger()`.

## Routing

| Path | Guard | Đích |
|---|---|---|
| `''` | — | redirect `sohoa` |
| `auth` | — | `AUTH_PUBLIC_ROUTES` (lazy): `login`, `access`, `error` |
| `sohoa` | `authGuard` | `AppLayout`, con: `''` = `HomeComponent` (nạp lười), mỗi module BE một nhánh lazy |
| `admin` | — | Link cũ: `admin/**` chuyển sang `/sohoa/**`, giữ đường con và query |
| `**` | — | `AppNotFoundComponent` |

Lưu ý: Route `sohoa` có `children` thì **phải** có con `path: ''`, nếu không vào `/sohoa` sẽ rơi xuống trang 404.
Vì vậy mới có `HomeComponent`; đừng xoá nó khi chưa có trang mặc định khác.

## Lớp nền

`BaseComponent` (lib `shared/base/base.component.ts`, import từ `@app/ui`) lấy từ SMS, dùng `inject()` nên lớp con **không** cần `constructor` /
`super(injector)`:

| Thành viên | Dùng để |
|---|---|
| `router`, `_activatedRoute`, `_messageService`, `_dialogService`, `_confirmationService` | Service inject sẵn |
| `form`, `ValidationMessages`, `isFormInvalid`, `getError`, `getErrorMessage` | Kiểm form, lấy câu lỗi theo khai báo |
| `loading`, `totalRecords`, `MAX_PAGE_SIZE`, `START_PAGE_NUMBER` | Trạng thái danh sách |
| `isResponseSucceed` | Kiểm `status` của envelope |
| `messageSuccess` / `messageWarning` / `messageError` | Toast |
| `confirmDelete` / `confirmAction` | Xác nhận, hiện ở `<p-confirmdialog>` trong `AppLayout`; `confirmDelete` nhận thêm `acceptLabel` tuỳ chọn, không truyền thì nút ghi "Xóa" |
| `onRouteActivated` | Lớp con override để tải lại khi quay về route |
| `designToString`, `stringToDesign` | Đổi design JSON sang chuỗi và ngược lại |

Lưu ý: `BaseComponent` đăng ký router event trong constructor: chỉ kế thừa ở component trang, không kế thừa ở component
lặp theo dòng bảng, vì mỗi instance tạo thêm một subscription.

## Layout

`AppLayout` gồm topbar, sidebar (chứa `AppMenu`, khối user có nút **Đăng xuất** gọi `AuthService.logout`),
vùng `router-outlet`. Tên user ở sidebar lấy `fullName` (không có thì `userName`) của `SharedService.currentUser`.
`AppMenu.model` là `MenuItem[]` PrimeNG, tiêm token `APP_MENU` do `app.config.ts` cấp từ `app.menu.ts`.

`AppMenu` lọc mục theo `permission` (một key hoặc mảng key — có một là hiện) qua `SharedService.isGranted`.
Mục sáng khớp **đúng đường dẫn** (query bỏ qua); mục có màn con (Dự án, Metadata, Mẫu chữ ký, Nhà cung cấp AI) khai `routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES` (`paths: 'subset'`) trong `app.menu.ts`, riêng Trang chủ phải giữ khớp đúng, không thì sáng ở mọi màn.
Mỗi lần `NavigationEnd`, `AppMenu` chờ `routerLinkActive` gắn class rồi tự chỉnh `scrollTop` của thẻ `app-menu` (vùng cuộn của sidebar) để mục sáng lọt vào tầm nhìn; sidebar thu gọn trên desktop thì không cuộn.
Bẫy: dùng `scrollIntoView` ở đây có thể cuộn cả trang; chỉ tự chỉnh `scrollTop` của vùng menu.
`auth.guard` gọi `setCurrentUser()` sau khi lấy thông tin người đăng nhập.

> **Tiếp:** [03-lib-components.md](03-lib-components.md) — UI kit `@app/ui`.
