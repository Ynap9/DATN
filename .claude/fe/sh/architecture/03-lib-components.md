# UI kit @app/ui (lib-components)

> **Phần 3/13** · trước: [02-app-sohoa.md](02-app-sohoa.md) · mục lục: [README.md](README.md)

`projects/lib-components/src/my-lib-components`, cổng duy nhất là `src/public-api.ts`, import qua alias `@app/ui`, dùng chung cho app `sohoa` và `kho`.
Chỉ chứa thứ **hiển thị và nhập liệu**: không token, không router-guard, không gọi API, không biết module BE nào.

Lưu ý: Đừng đưa lại vào lib: service gọi `HttpClient`, đọc localStorage token, toast (`MessageService`) hay bất cứ
gì import từ app (`@/`, `@env`). Những thứ đó thuộc `core/` của từng app. Ngoại lệ đã chốt: `BaseComponent` dùng toast / confirm qua
`MessageService`, `ConfirmationService` do app cấp.

## Component

| Nhóm | Selector |
|---|---|
| Nhập liệu (`components/form-inputs/`, nền `app-base.ts`) | `app-input-text`, `app-input-number`, `app-calendar`, `app-select`, `app-multi-select`, `app-password` |
| Lọc (`components/filter/`) | `app-input-search`, `app-dropdown-search` |
| Bảng cũ (`components/app-table/`) | `app-table`, `app-table-filter`, `app-setting-display-column-table` |
| Bảng màn mới (`components/data-table/`, `status-badge/`, `tbl-action/`) | `app-data-table` (`DataTable`), `app-status-badge`, `app-tbl-action` |
| Đầu trang (`components/page-header/`, `breadcrumb/`) | `app-page-header` (`PageHeader`), `app-breadcrumb` (chỉ page-header dùng) |
| Khác | `app-button`, `app-checkbox`, `app-confirm`, `app-icon-required`, `app-loading`, `app-not-found` |

Phần lớn bọc component PrimeNG (`app-select` → `p-select`, `app-table` → `p-table` + `p-paginator`…). Ô nhập liệu kế
thừa `AppBaseControl` (cài `ControlValueAccessor`, dùng được với `formControlName` / `ngModel`) và gom nhãn, dấu `*`,
tooltip, thông báo lỗi để form nào cũng giống nhau. Các ô chạy OnPush; `AppBaseControl.onInit` nghe `control.events`
(đổi chạm / hợp lệ) để tự vẽ lại, nên `isFormInvalid()` (`markAllAsTouched`) hay `setErrors` từ ngoài hiện lỗi ngay. Lớp con ghi đè
`ngOnInit` phải gọi `onInit()` hoặc `super.ngOnInit()` để giữ việc này.

`app-table` nhận `rows`, `columns: IAppTableColumn[]`, `listAction: IAction[][]`, `paginator`, `serverConfig`,
`isLoading`, `columnCacheName` (lưu cấu hình cột). Kiểu cột ở `shared/interfaces/app-table.interface.ts`, hằng ở
`shared/const/app-table.const.ts` — cả hai đã export qua `public-api.ts`. `IColumn` là kiểu cột của `DataTable`
(`shared/models/data-table.models.ts`), hằng `CellViewTypes` ở `shared/const/data-table.constants.ts`.
`PageHeader` lấy đích nút trang chủ từ token `APP_HOME_URL`; app nào dùng page-header phải cấp token ở `app.config.ts`, thiếu là lỗi DI.
`DataTable` đang tải mặc định phủ mờ cả bảng (`p-table [loading]`); app cấp token `DATA_TABLE_LOADING_IN_BODY = true` thì giữ hàng tiêu đề,
thân bảng chỉ còn một dòng vòng quay "Đang tải dữ liệu" (kho bật, sohoa chưa bật).
`shared/base/base.component.ts` (`BaseComponent`), `shared/import.shared.ts` (`SharedImports`), `shared/models/request-paging.base.models.ts`
(envelope `IBaseResponse*`) cũng ở lib.

Lưu ý: Nhãn của `app-calendar` là phần tử inline và ô ngày không có `mt-2` (đã bỏ để hàng lọc dùng placeholder thẳng hàng với `app-select`),
nên `mb-2` của nhãn không có tác dụng. Form có nhãn thì đặt `class="flex flex-col"` cho thẻ `app-calendar` (cạnh `app-select` có nhãn thêm
`[&>label]:mb-1`); đừng thêm lại `mt-2` vào base.
Lưu ý: `app-table` import từng directive (`NgIf`, `NgClass`…) thay vì `CommonModule`, vì pipe `currency` của lib trùng tên
`CurrencyPipe` trong `CommonModule`. Đừng "gọn lại" bằng `CommonModule` ở component nào dùng `| currency`.
Lưu ý: Directive dạng thuộc tính trơn (`pRipple`, `pTemplate`, `pButton`) thiếu import thì Angular **bỏ qua im lặng**,
build vẫn qua; thêm vào template thì thêm module PrimeNG tương ứng vào `imports`.
Lưu ý: `app-input-text` gửi `trim() || firstValue`; `firstValue` chỉ được gán khi giá trị đầu rỗng, nên xoá trắng ô **vốn có chữ**
làm control nhận `undefined` → `.trim()` / `.length` ở màn lỗi, BE nhận `null` cho chuỗi bắt buộc (500). Đọc ô chữ qua hàm chuẩn hoá
(vd. `toText` ở tab Prompt OCR); đừng sửa lib theo kiểu đổi `firstValue` vì màn cũ đang dựa vào nó.

## Pipe

| Pipe | Tác dụng |
|---|---|
| `function` | Gọi hàm từ template, chỉ chạy lại khi tham số đổi: `fn \| function: [a, b]` |
| `currency` | `1500000` → `1.500.000` (vi-VN), rỗng / sai trả `''` |
| `truncate` | Cắt chuỗi kèm `...`: `text \| truncate: [20]` |
| `libDateTime` | Định dạng ngày bằng `moment`: `ngay \| libDateTime: 'DD/MM/YYYY HH:mm'` |
| `labelDropdown` | Từ danh sách option + value ra label |
| `libAcceptFile` | `'image'` / `'video'` / `'media'` → chuỗi `accept` của `<input type="file">` |

## Validator

`validators/validator-common.ts`: `required`, `emailValidator`, `phoneValidator`, `passwordValidator`,
`mustMatch`, `dateRangeValidator`, `rangeNumberValidator`… Lỗi trả dưới key `errorMessage` để ô `app-*` của lib hiện đúng
thông điệp — vì vậy validator nằm cùng UI kit chứ không ở app.

## Page

`shared/models/page.ts`: `pageNumber` đếm từ 0 trong FE, `getPageNumber()` trả số **từ 1** để gửi API (khớp
`GetSkip()` của BE). `pageSize` mặc định 25, lựa chọn `[25, 50, 100, 200]`, `keyword` cho ô tìm kiếm.
Lưu ý: "Lấy tất cả" dùng `pageSizeAll = 9999999`, còn BE quy ước `pageSize = -1`.
Lưu ý: `Utils.setParamGetList` gửi `page` / `limit` (dự án cũ), BE đọc `pageNumber` / `pageSize`: tự dựng `HttpParams`
như mẫu ở [06-them-man-hinh.md](06-them-man-hinh.md) cho tới khi sửa hàm này.

## Hằng số và tiện ích

| File | Chứa |
|---|---|
| `shared/const/base.consts.ts` | `BaseConsts` (đuôi file, thông điệp), enum định dạng ngày, `EIconConfirm`, `DefaultImage`, `SuccessMessage`, `ErrorMessage` |
| `shared/interfaces/base.interface.ts` | `IDialogConfirmConfig`, `IType`, `IEventSubmitForm`… |
| `utils.ts` | `Utils` duy nhất của FE: storage, token (`getAccessToken`, `getRefreshToken`, `getDecodedJwtPayload`), PKCE, tải file, định dạng tiền / ngày, so sánh / clone dữ liệu, `mapDTO`, `setParamGetList`, `log` |

Lưu ý: `getSessionStorage` / `setSessionStorage` đọc ghi chuỗi thô, muốn lưu object thì tự `JSON.stringify` / `JSON.parse`. `getLocalStorage` trả `{}` khi chưa có key, không trả `null`.
Lưu ý: Hàm token trong `Utils` là ngoại lệ của luật "lib không biết token", giữ để cả app dùng một `Utils`.

Lưu ý: `base.consts.ts` và `utils.ts` còn nhiều hằng / hàm của dự án cũ (`LOGO_EPIC`, `StatusResonse`…); dọn theo danh
sách được duyệt, không xoá đại trà.

> **Tiếp:** [04-http-auth.md](04-http-auth.md) — xác thực, interceptor và xử lý lỗi HTTP.
