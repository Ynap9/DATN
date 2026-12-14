# Màn hình module construction

> **Phần 7/13** · trước: [06-them-man-hinh.md](06-them-man-hinh.md) · mục lục: [README.md](README.md)

Quyết định và bẫy riêng của từng màn đã làm (cập nhật 2026-11-21); cách thêm màn mới chung ở [06-them-man-hinh.md](06-them-man-hinh.md).

## Metadata

**Metadata** (loại / trường văn bản), là mục menu riêng **Metadata** ngay dưới "Dự án" trong nhóm Hồ sơ thi công
(`/sohoa/construction/metadata`, `.../metadata/:id`; hằng `METADATA_URL`, Task 39). Màn Cấu hình (`/sohoa/construction/project-config`, Task 50) xem [12-man-cau-hinh.md](12-man-cau-hinh.md). Menu không có mục "Hồ sơ".

- Danh sách có Số trường, Số dự án đang dùng, Ngày tạo; "Xóa" ẩn khi `projectCount > 0` (BE vẫn chặn `346`).
- Chi tiết: tiêu đề có đường kẻ tách nội dung; 4 nút 32px ở đầu trang — Kiểm tra Google Sheet, Tải template (nền trắng viền xám, tải có
  vòng xoay) | Thêm nhanh (viền + chữ màu chủ đạo), Thêm trường (đặc); điện thoại chia lưới 2 cột. Hàng công cụ cao 38px: ô tìm 360px bên trái |
  "Thứ tự theo" dạng bảng / danh sách bên phải + icon `?` (không khung nút) mở popup giải thích hai dạng (nội dung lấy từ
  `DOCUMENT_TYPE_VIEWS[].description`, có nhãn Mặc định và lối "Đổi dạng mặc định"). Bảng trường căn giữa mọi cột trừ Tên trường, Tên cột import.

- Route nhận `Menu.Construction.DocumentType` **hoặc** `Function.Construction.DocumentType.View`; menu theo View, vì tích một Function con
  không cấp key Menu cha.
- Form trường không có ô mã: FE gửi `field = name` (mã trường BE không dùng ở luồng nào); tên cột import để trống thì gửi bằng tên.
- Kéo thả gửi `targetOrder` = thứ tự đang đứng ở vị trí thả; tắt khi đang tìm kiếm vì danh sách lọc không liền thứ tự.
- Tab "Trường" | "Prompt OCR" (Task 21B): tab Prompt chỉ hiện khi có `Function.Ai.PromptTemplate.View`, giữ ở `?tab=prompt` (`replaceUrl`),
  4 nút đầu trang chỉ thuộc tab Trường; component tab dựng lại mỗi lần mở để thấy ngay trường vừa tắt OCR. Xuất bản khi form đang sửa
  hoặc chưa có nháp (hay ghi chú trong dialog khác form — BE publish giữ note cũ khi rỗng) thì hỏi trước rồi lưu nháp + publish (Huỷ
  không tạo nháp); lỗi 909 / 910 chỉ báo, không tự tải lại. Chống ghi đè nháp (Task 70.9): lưu nháp gửi `draftModifiedDate = editor.draft?.modifiedDate ?? null` (nguyên chuỗi API trả, không đổi qua `Date`); xuất bản mà không phải lưu trước thì gửi `draftModifiedDate` của nháp, phải lưu trước thì gửi `null`; nhận `914` (kể cả từ bước lưu nháp trong luồng xuất bản) → toast câu BE rồi `loadEditor()`, nội dung đang gõ mất (đúng ý: phải xem bản mới nhất). Đã kiểm trình duyệt 2026-11-27 (Task 71.8, API thật, metadata + 3 tài khoản tạm đã dọn): chỉ View → chỉ nút Lịch sử / Xem prompt, form khoá, lịch sử không có Khôi phục; View + Update → Lưu nháp, ⋯ Bỏ nháp, Khôi phục thành nháp (khoá khi đang có nháp; khôi phục chỉ cần `Update`, không cần `Publish` như spec ghi), không có Xuất bản; View + Update + Publish → thêm Xuất bản; hai tab: tab A lưu nháp, tab B (bản cũ) lưu hoặc xuất bản → `914` + tải lại, bỏ nháp ở tab A rồi tab B lưu → `914`; form đang sửa bấm Xuất bản → lưu nháp rồi xuất bản (v4). Rời tab / trang
  khi form dirty hỏi qua `confirmDiscardPrompt` (Promise có nhánh từ chối — `confirmAction` không có) + `CanDeactivateFn` ở route `metadata/:id`.
- Tab "Danh mục" (Task 75, giữa Trường và Prompt OCR, cần `DocumentType.View`, `?tab=enums`): thanh tab nay luôn hiện, `metadata-header-tabbed` luôn bật. Nút "Thêm danh mục" nằm trên hàng tiêu đề trang (cùng chỗ và kiểu nút chính với "Thêm trường", cần `DocumentType.Update`, gọi `openForm()` của tab con qua `viewChild`) nên bảng sát thanh tab; dòng báo rỗng vẫn có nút riêng. Bảng Tên · Số giá trị · Giá trị (5 chip + "+n") · Dùng ở trường · Sửa / Xoá
  (cần `DocumentType.Update`); xoá hỏi xác nhận, `350` toast nguyên câu BE kèm tên trường. Dialog `document-enum-form`: tên + hai chế độ nhập giá trị ("Từng giá trị": Enter thêm, xoá, kéo thả HTML5 vì `@angular/cdk` không có trong `package.json`;
  "Dán hàng loạt": mỗi dòng một giá trị), đổi chế độ giữ dữ liệu, báo trùng / quá 500 giá trị / giá trị quá 500 ký tự ngay trên form và khoá Lưu; đóng kèm Id danh mục. Form trường thêm "Kiểu dữ liệu" Chữ / Danh mục (chọn danh mục bắt buộc + "Tạo danh mục"
  tự chọn danh mục vừa tạo); bảng Trường có chip "Danh mục: {tên}"; về tab Trường thì tải lại để thấy tên danh mục vừa sửa. Nghiệp vụ: [../../be/nghiep-vu/34-danh-muc-truong.md](../../../be/sh/nghiep-vu/34-danh-muc-truong.md).
  Lưu ý: Lưới trường dựng lại `FormArray` mỗi lần tải editor: `@for` phải `track group` (đối tượng), đừng track `documentFieldId` —
  DOM được giữ lại nên `formControlName` vẫn gắn control cũ, bấm vào form không ghi nhận và lưu gửi giá trị cũ.

## Dự án

**Dự án** (Task 36, `/sohoa/construction/project`; hằng `PROJECT_URL`, `PROJECT_STATUSES`):

- Danh sách đọc `GET project/paging` — mỗi dòng một cặp dự án – metadata, số liệu theo vai trò người xem; dự án 0 metadata không hiện
  nên form bắt chọn ≥ 1 metadata. Sửa từ danh sách gọi `GET {id}` trước để có đủ `documentTypeIds`.
- Form **Tạo** có 2 nút gạt chỉ đặt lúc tạo, mặc định bật: "Có kiểm tra QA" (`isQaEnabled`) và "Tạo Google Sheet đồng bộ"
  (`isGoogleSheetEnabled`, Task 54). Tắt Sheet → dự án không có `urlGoogleSheetSync`, chỉ nhập bằng Excel, ẩn nút "Mở Google
  Sheet"; bật mà chưa kết nối Google → BE trả `304`, form giữ nguyên dữ liệu. Form **Sửa** không có và không gửi 2 trường này, và (Task 69) không còn ô chọn Trạng thái: nhãn chỉ đọc (tag `PROJECT_STATUSES`), body gửi lại `status` hiện tại; Hết hạn ↔ Đang triển khai do ngày kết thúc quyết định (BE Task 68). Dòng gợi ý dưới Ngày kết thúc, "hôm nay" theo ngày máy: Hết hạn + ngày đã qua → vàng (chọn ngày từ hôm nay hoặc để trống để gia hạn); Hết hạn + ngày trống / từ hôm nay → xanh (lưu xong về Đang triển khai); Đang triển khai + ngày đã qua → vàng, không chặn lưu; Đang nghiệm thu / Đã xong / form Tạo → không có dòng. Lỗi `342` từ BE → toast, giữ dialog.
- Ngày gửi chuỗi local `YYYY-MM-DDT00:00:00` của `app-calendar`, **không** `toISOString` (lệch UTC lùi 1 ngày).
- Xoá (Task 69): mục ⋯ "Xóa" mở `project/project-delete-dialog` (p-dialog gắn cuối `project-list.component.html`, `deleteTarget` + `deleteDialogVisible`) thay hộp xác nhận thường. Phải gõ lại tên dự án (trim, không phân biệt hoa thường, giữ dấu) mới bật nút, Enter khi đã khớp = Xóa; đang xóa thì khoá Hủy, ô nhập, X và Esc. Chip metadata lấy `GET {id}` lúc mở dialog (danh sách phân trang / có lọc nên không đủ dòng của dự án) rồi đổi id → tên bằng dropdown metadata đã tải. Gọi `DELETE admin/delete/{id}` (kèm dữ liệu), chỉ Admin / SuperAdmin có quyền Delete; không gọi `DELETE {id}` cũ.
- Giải phóng kho (BE [45](../../../be/sh/nghiep-vu/45-giai-phong-kho-luu-tru.md)): mục ⋯ "Giải phóng kho" (trước Xóa) chỉ Admin có `Project.Update`, dòng Đã xong; `project-storage-release-dialog` gọi `storage-release/preview` khi mở, gõ lại tên như hộp xoá, `POST storage-release` với `requestId` sinh một lần mỗi lần mở; đang chạy thì hiện "Đang giải phóng (tác vụ #id)" + câu tiến độ từ `BackgroundTaskUpdated`; danh sách nạp lại khi tác vụ vừa tạo Xong / Lỗi. Trạng thái Lưu trữ (6, xám) có tab riêng, **không** có "Mở lại" (BE `342`); luật chỉ xem ở `getProjectReadonlyText` / `isProjectMemberClosed` (`project.constants.ts`).
- Bấm tên / thẻ dòng mở thẳng danh sách văn bản đúng metadata của dòng (`project/:id/metadata/:documentTypeId`, Task 46) — màn chi tiết
  dự án cũ đã bỏ. Mục ⋯ đầu tiên "Báo cáo tiến độ" chỉ hiện khi `row.viewerRole` là Admin / Leader.

## Báo cáo tiến độ

Task 46 / 71, `/sohoa/construction/project/:id` (`project/project-report/`): chuyển sang [15-man-bao-cao-tien-do.md](15-man-bao-cao-tien-do.md) (lọc, các khối, khối Năng suất, ghi chép kiểm).

## Danh sách văn bản

Task 42, `/sohoa/construction/project/:id/metadata/:documentTypeId` (`features/construction/submission/`), quyền
`Menu.Construction.Submission` **hoặc** `Function.Construction.Submission.View`.

- Vai trò lấy từ `viewerRoles` của `GET project/{id}` (Admin / Leader → Quản lý, Data → Nhập liệu, QA → QA), **không** suy từ
  `myProgresses = null` — Leader ở metadata A kiêm Data ở B sẽ bị coi là Quản lý cả B. Không có dòng → gọi `count` một lần: 312 / 301
  toast rồi về danh sách dự án, còn lại (kể cả 820) hiện trạng thái trống "chưa được giao" + nút Về danh sách dự án.
- Query string là nguồn trạng thái duy nhất, đặt **đúng tên tham số BE** (`statusCheck`, `statusQa`, `keyword`, `documentFieldId1`,
  `fieldValue1`, `isEmpty1`, … `pageNumber`, `pageSize`) + `view=qa` cho Quản lý; ghi bằng `replaceUrl`, đổi lọc / tab / chế độ về trang 1.
  F5 hay quay lại dựng lại đúng tab, lọc, trang. Tab Chưa QA = `statusCheck=1&statusQa=0`.
- Số trên tab: Nhập liệu gọi `count` không gửi trạng thái; QA gọi `qa/paging` `pageSize=1` hai lần (Chưa QA có `statusCheck=1`, Đạt /
  Không đạt không trạng thái) vì QA Không đạt đưa văn bản về Trả lại. "Tiếp tục văn bản đang làm" chỉ gọi lại khi đổi chế độ / Làm mới.
- Cột động từ `customData` của `paging`, khai `locked` để metadata thêm / bớt trường không xoá cấu hình các cột cố định. `tableKey`
  tách `construction-submission-<id>` / `construction-submission-qa-<id>` và hai thẻ `app-data-table` riêng (`@if`): DataTable chỉ đọc
  cấu hình cột theo `tableKey` lúc khởi tạo, dùng chung một thẻ thì bảng QA không nạp cấu hình của nó.
- Đổi tab / lọc / trang / chế độ huỷ request `paging` / `qa/paging` / `count` cũ (`_pageSubscription`, `_countSubscription`, Task 61): chỉ response lần gọi cuối
  được áp. Huỷ **trước** rồi mới đặt `loading = true`, vì `finalize` của request cũ chạy khi huỷ và sẽ tắt spinner của request mới.
- Ký số (KS-14): danh sách dự án có cột "Đã ký" (`signedCount`, chỉ Admin / Leader) và hành động "Ký số" ở menu dòng (quản lý dự án đang nghiệm thu / đã xong, có quyền `SigningBatch.Create`) mở màn Lô ký với `?projectId=`; bảng Nhập liệu có cột "Ký số" (tag "Đã ký") và hành động "Xem bản ký" mở link `GET submission/{id}/signed-url` ở tab mới. Màn Nhập liệu và QA không đổi.
- Lần trả / về pool (Task 82): Data ở tab Trả lại có cột khoá "Lần trả" (`returnCount` dạng "n / 3", n = 2 thì cam; `ENTRY_RETURN_LIMIT`
  khớp BE `ENTRY_RETURNS_BEFORE_POOL + 1`). Quản lý có cột "Người giữ" (`holderUserName`, trống mà `isInPool` → tag cam "Về pool", còn lại
  "—") và ô chọn "Về pool – chưa giao" (`inPool=true` trên URL, chỉ chế độ Nhập liệu; "Xoá lọc" và bật "Xem theo QA" bỏ lọc). Cột chỉ có
  ở một tab phải `locked`, không thì bộ cột đổi làm DataTable bỏ cấu hình đã lưu của `tableKey`; cột "Người giữ" không khoá.
  Đã test trình duyệt 2026-12-02 (ZZTEST82, đã dọn): 27/27 ca, gồm cả màn Nhập liệu và dialog Chia phiếu. Đã kiểm 2026-12-13 (Task 148, DB demo): lọc về pool đúng văn bản, tag cam, URL `inPool=true`, F5 giữ lọc, bật Xem theo QA bỏ ô lọc, giao lại phần còn trống thì văn bản rời lọc. Màn Dự án: tab trạng thái lọc đúng, dạng thẻ nhớ sau F5; Đã kiểm đủ 4 vai: Leader chỉ có "Báo cáo tiến độ" ở ⋯, Data / QA không nút Tạo / menu, cột Vai trò đúng, tooltip tiến độ theo vai; Admin tạo / sửa / lọc / cấu hình cột đúng. Chưa kiểm cỡ 1366 / 1920 / 375 px.
- Mở văn bản: Nhập liệu sang màn ở [08-man-nhap-lieu.md](08-man-nhap-lieu.md) (mang bộ lọc + tab, `state.fromList` để nút ← quay
  lại bằng `location.back()`); QA sang màn ở [09-man-qa.md](09-man-qa.md), cũng mang bộ lọc; Lịch sử mở dialog. Đường dẫn ở hằng `WORK_PATHS`.
- Lưu ý: `p-autocomplete` không khai `optionValue` thì model phát `option.value` khi gợi ý có trường `value` (DTO `field-values` có) —
  đừng bắt `ngModelChange` để lấy object, dùng `(onSelect)` / `(onClear)`. Cũng đừng bật `forceSelection` khi gợi ý dựng lại sau mỗi lần
  đổi URL: sự kiện `change` dò lại danh sách rỗng rồi `clear()`, xoá luôn giá trị vừa chọn. "Phải chọn từ gợi ý" giữ bằng việc chỉ
  `onSelect` mới ghi lên URL.

### Xoá văn bản (Task 58)

`DELETE construction/submission` (BE [14](../../../be/sh/nghiep-vu/14-ho-so-xoa-xuat.md#xoá-hồ-sơ)), tất cả hoặc không. Dialog ở `submission-delete-dialog/`, gọi API ngay trong dialog.

- **58.1 Ai thấy:** `canDelete` = Admin / SuperAdmin **và** `Submission.Delete` **và** không ở "Xem theo QA" **và** dự án không chỉ xem với người dùng (`getProjectReadonlyText`: `DONE` / `EXPIRED` chỉ SuperAdmin, Lưu trữ Admin xoá được cả văn bản đã kiểm). Sai thì màn y như cũ. Admin nhận biết bằng `SharedService.isAdmin()`.
- **58.2 / 58.3 Cột tick:** chỉ thẻ `app-data-table` thường gắn `selectable` + `[(selection)]` + `[rowDisabledReason]` ([05](05-conventions.md)). Ô khoá theo `statusCheck`: Chưa kiểm ai cũng tick; Đã kiểm chỉ SuperAdmin; Trả lại không ai. Tick header chỉ chọn dòng tick được.
- **58.4 Thanh chọn:** có ≥ 1 dòng chọn thì hiện trên bảng "Đã chọn n văn bản trong trang này", "Bỏ chọn", nút đỏ "Xoá n văn bản".
- **Cặp đang import (Task 96):** chỉ người có `Submission.Delete` theo dõi; banner, mọi ô tick khoá "Cặp đang import" (header tự khoá), bỏ chọn, đóng dialog xoá. Xem [19](19-man-tien-do-xu-ly.md).
- **58.5 Phạm vi:** chỉ trang đang xem. `load()` đặt `selectedRows = []` nên đổi tab / lọc / từ khoá / trang / chế độ, Làm mới và xoá xong đều bỏ chọn.
- **58.6 Xác nhận:** dialog liệt kê file (`Hồ sơ · người giữ` lấy từ `holderUserName` của `paging`, trống thì "Chưa giao"), 3 hệ quả và cảnh báo không hoàn tác. Đang gọi API thì Huỷ và nút đóng bị khoá.
- **58.7 Xong:** toast "Đã xoá n văn bản" + "và m ô dữ liệu đã nhập", rồi `refresh()` (bảng, số đếm tab, "Tiếp tục văn bản đang làm").
- **58.8 Lỗi 325 / 336:** BE trả **một** mã mỗi lần (336 kiểm trước 325) và Id ở cuối câu (`/Id = ([\d,\s]+)$/`). Dialog đổi sang "Chưa xoá văn bản nào" liệt kê file lỗi kèm chip "Đang sửa / QA" (336) hoặc "Đã kiểm" (325); "Bỏ chọn k văn bản này" chỉ bỏ các Id đó khỏi lựa chọn, **không** gọi lại API. Không bắt được Id thì xử lý như 58.9. Admin không gặp 325 vì ô Đã kiểm đã khoá.
- **58.9 Lỗi khác:** toast câu của BE, giữ lựa chọn, dialog vẫn mở. 316 / 323 thì đóng dialog và tải lại dự án để `canDelete` ẩn cột tick.

Đã test trình duyệt 2026-11-26 (dự án ZZTEST58, đã dọn): 12/12 ca, kể cả tooltip ô khoá, tick header chỉ 20/37 dòng, xoá thật 3 văn bản (37 → 34), SuperAdmin xoá Đã kiểm, 336 với văn bản trong phiếu QA, màn Metadata xoá trường nhanh vẫn chạy.

> **Tiếp:** [08-man-nhap-lieu.md](08-man-nhap-lieu.md) — màn Nhập liệu và dialog Lịch sử.
