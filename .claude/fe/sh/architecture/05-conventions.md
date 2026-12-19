# Quy ước code bắt buộc

> **Phần 5/13** · trước: [04-http-auth.md](04-http-auth.md) · mục lục: [README.md](README.md)

Áp dụng cho mọi thay đổi trong `sh.fe`. Luật chung (chỉ sửa chỗ cần thiết, không commit khi chưa yêu cầu) giống BE — xem
[../../be/architecture/07-conventions.md](../../../be/sh/architecture/07-conventions.md). Comment (cả `<!-- -->`, SCSS), hằng, tách hàm và sửa
base code (`core/`, `shared/`, `DataTable`, `sh-*`, token `--app-*`) theo [../../chung/quy-uoc-code-chung.md](../../../chung/quy-uoc-code-chung.md).

## Standalone

- Component, directive, pipe: standalone (mặc định, **không** ghi `standalone: false`); không tạo NgModule.
- `imports` của component chỉ chứa đúng thứ template dùng: `CommonModule` / `ReactiveFormsModule`, module
  PrimeNG, component `sh-*`, pipe.
- Guard, interceptor viết dạng hàm (`CanActivateFn`, `HttpInterceptorFn`); inject bằng `inject()`.
- Provider toàn cục chỉ ở `app.config.ts`.

## Đặt đúng chỗ

| Muốn viết | Đặt ở |
|---|---|
| Màn hình của một tính năng | `features/<module-be>/<tinh-nang>/` (ví dụ `features/auth/role/`) |
| Service gọi API | `services/<controller>.service.ts`, phẳng, mỗi file một controller BE |
| Kiểu DTO khớp BE | `models/<controller>.model.ts` (số ít), phẳng (trường **camelCase đúng như JSON BE trả**) |
| Mục menu | `app/app.menu.ts` |
| Route của module | `features/<module-be>/<module-be>.routes.ts` |
| Component con chỉ một tính năng dùng | Ngay trong thư mục tính năng đó |
| Thứ nhiều tính năng của app cùng dùng (lớp nền, hằng quyền, pipe biết nghiệp vụ) | `app/shared/` |
| Hạ tầng: token, interceptor, toast, layout | `app/core/` |
| Component / pipe / validator thuần giao diện, dùng được ở dự án khác | `lib-components` + export ở `public-api.ts` |
| SCSS dùng chung | `projects/shared/assets/layout/` |

Thư mục module FE trùng tên **module BE** (`auth`, `core`, `construction`, `digital-signature`, `packaging`,
`operation`, `ai`) để một chức năng tra được hai đầu cùng tên. Tính năng nhỏ để file phẳng; khi một tính năng
quá 6–7 file mới chia thư mục con (`components/`).

## Tên

- File kebab-case có hậu tố: `role-list.component.ts`, `role.service.ts`, `role.model.ts`, `role.routes.ts`;
  class PascalCase + hậu tố (`RoleListComponent`, `RoleService`); interface tiền tố `I` (`IRole`).
- `core/layout/` giữ kiểu Sakai gốc (`app-topbar.ts`, class `AppTopbar`); code mới dùng kiểu có hậu tố.
- Selector: `app-` cho component của app lẫn UI kit (lib: class `App...Component`, file `app-<ten>/app-<ten>.ts`).
  Biến theme SCSS dùng `$app-*` / `--app-*`. Lưu ý: Đừng bỏ trắng tiền tố: thẻ tự tạo bắt buộc
  có `-`, và `button`, `select`, `table` sẽ trùng thẻ HTML gốc.
- Hằng route của module: `<MODULE>_ROUTES` (`CONSTRUCTION_ROUTES`).
- Field inject private: `private readonly _camelCase = inject(...)` (`_roleService`).

## Gọi API

- Service `@Injectable({ providedIn: 'root' })`, base URL `environment.api` (import `@env/environment`), route
  **copy đúng** từ controller BE, có version (`api/v1/auth/role/paging`; `/connect/token` không có version).
- Service trả `Observable`; component subscribe kèm `takeUntilDestroyed(this.destroyRef)`.
- Lưu ý: query có trường tuỳ chọn thì truyền `params: toQueryParams(query)` (`@/shared/utils/query-params`), đừng `{ ...query }`: `HttpClient` ghi
  `undefined` thành chuỗi "undefined" (BE trả 400 vì `keyword=undefined`, `statuses=undefined`). Tiền công và Chi phí dùng hàm này.
- Service khai `api = apiUrl('auth/role')` (`@/shared/utils/api-url`) và `http = inject(HttpClient)`; `baseUrlInterceptor` ghép base URL. Không ghi cứng `v1`.
- Hằng số đặt ở `shared/constants/`. `ApiVersionConstants` (`@/shared/constants/api-version.constants`) khớp `ApiVersionConstants` của BE. BE thêm `V2` thì thêm ở FE; endpoint riêng dùng `apiUrl('auth/role', ApiVersionConstants.V2)`; BE đổi `DEFAULT_VERSION` thì đổi một chỗ ở FE. `/connect/*` không có version.
- App chạy **zone.js**, field thường vẫn cập nhật giao diện; nút ghi khoá bằng `submitting` + `finalize()` vì không có interceptor chống trùng.
- Không tự gắn header `Authorization`, không tự toast lỗi HTTP (interceptor đã làm). Muốn tắt thì dùng
  `HttpContextToken` trong `@/core/http/http-context`.

## Form và giao diện

- Form reactive (`FormBuilder`), kiểm bằng `isFormInvalid` của `BaseComponent` trước khi gửi.
- Bảng dùng `DataTable` + `TblAction`; input, nút dùng `app-*` của lib; `imports` dùng `SharedImports`. Màn mới không dùng `app-table`, `Page`.
- `DataTable` có thêm `paginator` (mặc định `true`), `reorderable` + output `rowReorder`, `selectable` + `[(selection)]`, cột `SWITCH`
  (bấm phát `CELL_CLICK`, khoá bằng `disabled`). Không truyền thì bảng y như cũ. Dòng trống thay nội dung bằng phần tử con có
  thuộc tính `tableEmpty` (vd. câu hướng dẫn + nút thêm), không có thì hiện "Không có dữ liệu".
- Cột `PROGRESS` (giá trị 0..100, làm tròn, tooltip `progressTooltip(row)`, màu `progressTone(row)` → tone, null / không khai thì màu chính), `BADGE` (`badge(row)` → `{ label, tone }`, tone
  `blue` / `amber` / `green` / `red` / `gray` theo biến `--app-<tone>` / `--app-<tone>-soft`), `frozen: 'left' | 'right'` (có cột
  frozen thì bảng tự bật cuộn ngang; dưới 768px cột `left` thôi dính để còn chỗ cuộn, cột `right` vẫn dính), `NUMBER` (số vi-VN 1.234, thiếu / null → "—" mờ; `CURRENCY` rỗng ra ô trống). Nhãn BADGE
  là component `StatusBadge` (lib `components/status-badge`) — chỗ khác cần cùng nhãn (vd. thẻ dự án) dùng lại nó. Task 38.
- Lưu ý: Độ rộng cột kéo xong lưu `tbl_col_widths_<tableKey>` **theo key cột**: `key` → `field` → `header`. Cột không `field` mà header
  có thể trùng / đổi chữ thì khai `key`. Cache cũ khoá theo vị trí bị bỏ qua (người dùng kéo lại một lần).
- Cột liền nhau cùng `group: '<nhãn>'` gộp một ô tiêu đề nhóm ở hàng trên, cột đầu nhóm có vạch trái; `[rowClass]="(row) => 'cls'"`
  gắn class lên `<tr>` (style ở scss màn bằng `:host ::ng-deep`). Không khai thì bảng y như cũ. Task 59 (Tiền công).
- `[rowDisabledReason]="(row) => string | null"` (đi với `selectable`): trả chữ thì ô tick của dòng bị khoá mờ, di chuột hiện chữ đó, tick cả trang bỏ qua dòng khoá (`rowSelectable` của `p-table`) và tự khoá khi không còn dòng nào chọn được; trả `null` là chọn được. Không khai thì mọi dòng như cũ (màn Metadata). Task 58.
- `[selectionPageOnly]="true"` (đi với `selectable`): tick cả trang chỉ thêm / bỏ dòng của trang đang xem, giữ dòng đã chọn ở trang khác (`selectionPageOnly` của `p-table`); không khai thì tick cả trang thay toàn bộ lựa chọn như cũ.
- `[footerCells]="Record<string, string> | null"`: dòng tổng ở chân bảng, khoá cột (`key` → `field` → `header`) → chữ đã định dạng; cột không có khoá để trống, `null` = không có dòng tổng. Dùng ở màn Chi phí ([23](23-man-chi-phi.md)).
- Mở rộng dòng: đặt `<ng-template #expandedRow let-row>` trong `app-data-table` thì bảng có cột mũi tên đầu tiên; bấm mở một dòng con
  (`tr.data-table-expanded-row`, một ô trải hết các cột, đệm 0) vẽ template đó. `rowExpandMode` `'single'` (một dòng một lúc) / `'multiple'`
  (mặc định), `[(expandedRowKeys)]` = `{ [id]: true }` để màn đóng / mở từ ngoài (vd. đổi trang thì gán `{}`); mở / đóng phát `ROW_EXPAND` /
  `ROW_COLLAPSE` qua `(action)`. Khoá dòng là `dataKey` (`id`), nên tải lại dữ liệu cùng id vẫn giữ dòng đang mở. Không đặt template thì bảng
  y như cũ. Dùng ở màn Tiếp nhận của kho.
- Lưu ý: Ô nhập trong dòng mở rộng (hay vùng nào tải lại sau khi lưu) lưu bằng `(blur)` thì **đừng** lưu thêm ở `(keydown.enter)`: lưu xong
  vùng tải lại gỡ ô đang focus, trình duyệt bắn `blur` lần nữa giữa lúc Angular vẽ → gọi API hai lần và NG0100. Cho Enter gọi `input.blur()`.
- Lưu ý: Căn lề ô dùng `cellStyle: 'text-align: right'` (cùng chuỗi với `headerContainerStyle`), **không** `cellClass: 'text-right'`: CSS `td` của bảng đè mất class.
- Lọc theo cột: cột khai `filter: { type: 'text' | 'select' | 'dateRange', options? }` thì tiêu đề có phễu + popover
  (`DataTableColumnFilter`). Màn giữ state, truyền `[filterValues]` (key cột → giá trị; khoảng ngày `{ from?, to? }` dạng
  `yyyy-MM-dd`), nhận `(filterChange)` = **toàn bộ** map sau mỗi lần Áp dụng / Xoá (key rỗng bị bỏ). Màn tự về trang 1 và tải lại.
- Cấu hình cột: `[columnSettings]="true"` + `tableKey` → cột `ACTIONS` thay chữ bằng biểu tượng bánh răng mở dialog `DataTableColumnSettings`
  (ẩn / hiện, kéo thứ tự, đặt lại). Cột `locked` luôn hiện, giữ chỗ cũ; `hidden` = ẩn mặc định. Lưu `tbl_cols_<tableKey>` =
  `[{ key, visible }]` của các cột không khoá; tập key khác cột hiện tại thì về mặc định. Không bật thì `hidden` bị bỏ qua.
- Cột thao tác: header `Thao tác`, `width: 100px; text-align: center`, luôn là nút ⋯ (`TblAction`), không đặt nút chữ trong ô. Mỗi `ITableAction`
  bắt buộc có `icon`, xoá đặt `severity: 'danger'`; ẩn theo dòng bằng `visible`; khoá kèm lý do bằng `disabledReason: (row) => string | null`
  (mục mờ, câu 12px dưới tên). Dòng không còn mục nào thì không vẽ nút. Bảng HTML tự dựng / thẻ dùng `<app-tbl-action>` với cùng mảng
  (`icon` mặc định `pi pi-ellipsis-h`); lý do đọc biến của màn (không phải input) thì gán mảng mới khi biến đổi để menu tính lại.
- Cột `CUSTOM_COMP` luôn truyền `{ row, rowIndex, data }` — component ô phải khai đủ ba input, thiếu thì Angular báo lỗi console khi gán input không tồn tại.
- Lưu ý: `ng test` (Karma) **không** kiểm strict template như `ng build` / `ng serve`: truyền `number` vào pipe khai `string` vẫn
  qua test nhưng build đỏ. Sửa template xong luôn chạy `npm run build:sohoa`, đừng chỉ chạy test.
- Style: Tailwind cho bố cục; style riêng component dưới 8 kB.
- Chuẩn kích cỡ (chốt 23/11): chữ thân 14px, chữ phụ / nhãn trường / tag 12px, tiêu đề khối 13–14px đậm 600. Ô nhập và nút
  thường cao ~36px, nút / ô `size="small"` ~28px chữ 12px. Khoảng cách theo bội 4px (`gap-2` = 8px, `p-4` = 16px). Thiết kế
  ghi số px nào thì dùng đúng lớp Tailwind tương ứng (`text-xs` = 12px, `h-9` = 36px), không cần `text-[12px]`.
- Lưu ý: `html { font-size: 14px }` (`shared/assets/layout/_core.scss`) làm mọi cỡ theo rem co 12,5% (`text-xs` ra 10,5px, nút
  nhỏ 22px). Đã chặn ở gốc: `tailwind.css` khai `--spacing` / `--text-*` / `--radius-*` bằng px, `variables/_theme.scss` đặt
  token cỡ PrimeNG (`--p-form-field-*`, `--p-inputtext-*`, `--p-button-*`, `--p-tag-*`) bằng px. Đừng đổi gốc sang 16px:
  PrimeNG đặt cứng `font-size: 1rem` cho ô nhập / nút nên chữ trong ô sẽ thành 16px. Cần cỡ mới thì thêm token px ở hai chỗ trên.
- Lưu ý: Lớp Tailwind đặt trên nút / ô PrimeNG có thể không ăn (vd. `px-2` trên `pButton` vẫn ra padding mặc định). Lý do:
  `providePrimeNG` không bật `cssLayer`, nên style PrimeNG nằm ngoài layer và thắng lớp Tailwind. Cách tránh: chỉ thêm `!`
  (`px-2!`, `text-[13px]!`) cho thuộc tính PrimeNG tự đặt, như padding, gap, cỡ chữ nút, độ rộng nút chỉ có icon, độ đậm nhãn
  nút. Height, cỡ icon `.pi` thì không cần `!`. Ví dụ ở thanh trên màn Nhập liệu ([08-man-nhap-lieu.md](08-man-nhap-lieu.md)).
- Lưu ý: Token màu `--app-*` khai ở `:root` (`shared/assets/layout/_main.scss`, Task 64) nên dialog `DialogService` (gắn thẳng vào
  `body`) cũng dùng được; dùng token, không viết mã màu. Viền khung báo dùng `--app-accent-line` / `--app-blue-line` / `--app-red-line`
  (từ 2026-12-02); màu phân biệt người `--app-person-1..8` xoay vòng theo thứ tự (dialog Chia nhiều người). Bẫy: đừng dời lại vào `.layout-wrapper` — dialog sẽ rỗng biến, viền thành
  đen. Kích thước `--app-sidebar-w` / `--app-topbar-h` vẫn ở `.layout-wrapper`. Đừng dùng `-mt-*` cho dòng đầu nội dung dialog: header che mất nửa.
- Bảng: cột chữ dài không khai `width` thì đặt `min-width` (vd. cột trường động của bảng văn bản 180px); cột ngắn (mã, hồ sơ,
  hộp, ngày) `cellStyle: 'white-space: nowrap'`. `.p-tag` đã `nowrap` toàn cục.
- Lưu ý: Repo **không** có cấu hình Prettier: đừng chạy `npx prettier --write` — mặc định 80 cột ngắt mỗi thuộc tính một dòng, lệch hẳn kiểu template
  hiện có (một thẻ trên ít dòng dài). Định dạng tay theo file xung quanh.
- Thông điệp người dùng tiếng Việt, lấy từ `SuccessMessage` / `ErrorMessage` khi có sẵn.

## Kiểm trước khi báo xong

```bash
npx ng build sohoa --configuration development
npm run build:sohoa
```

Build sạch, không vượt budget. Tính năng gọi API thì chạy `sh.be.api` và thử trên trình duyệt ít nhất một luồng.

> **Tiếp:** [06-them-man-hinh.md](06-them-man-hinh.md) — các bước thêm một màn hình gọi API BE.
