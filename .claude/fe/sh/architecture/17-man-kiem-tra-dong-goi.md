# Màn Kiểm tra & đóng gói (Packaging)

> **Phần 17/18** · trước: [16-man-han-du-an.md](16-man-han-du-an.md) · mục lục: [README.md](README.md)

Task 79 (cập nhật 2026-12-02). Tải thư mục hồ sơ (Excel mẫu + file tài liệu) lên, BE kiểm, xem báo cáo, dựng ZIP TT05, tải gói.
Nghiệp vụ và API BE: [../../be/nghiep-vu/32-dong-goi-phien-kiem.md](../../../be/sh/nghiep-vu/32-dong-goi-phien-kiem.md) (kiểm),
[../../be/nghiep-vu/33-dong-goi-dung-goi.md](../../../be/sh/nghiep-vu/33-dong-goi-dung-goi.md) (dựng). BE không sửa.

## Route và file

| Thứ | Chỗ |
|---|---|
| Route | `/sohoa/packaging/package`, `permissionGuard` = `MENU_PACKAGE_BUILD` hoặc `FUNCTION_PACKAGE_BUILD` (chỉ Admin / SuperAdmin) |
| Menu | "Kiểm tra & đóng gói" (`pi pi-check-square`) dưới "Cấu hình đóng gói" |
| Màn | `features/packaging/package-session/package-session.component.*`: cấu hình, chọn thư mục, tải theo lô, hỏi tiến độ, kết quả, tab gói |
| Con | `package-sheet-report/` (ghép cột từng sheet), `package-dossier-table/` (bảng gói mở xem file), `package-build-dialog/` (form dựng; ô Mã đăng ký nộp chỉ hiện ở SIP, trống thì gói ghi mã hồ sơ) |
| API | `PackageSessionService` 10 hàm, model `package-session.model.ts`, hằng `package-session.constants.ts` |

## Quyết định

- Pha màn: `idle` → `uploading` → `checking` → `loading-result` → `result`; `pending` = phiên đã tạo mà chưa start (tải dở, start bị từ
  chối). Thẻ cấu hình khoá từ lúc có phiên; `pending` vẫn chọn lại thư mục được để tải tiếp vào phiên đó.
- Cỡ chữ theo chuẩn [05](05-conventions.md): thanh tóm tắt chuẩn ở Cấu hình đóng gói 13px (mã chuẩn 14px đậm 600), dải tab sheet ở đáy cao 36px chữ 13px (tab đang chọn đậm 600, vạch accent trên đầu), tiêu đề cột 13px đậm 600, tiêu đề kết quả 14px đậm 600, icon trạng thái trống 28px.
- Chọn thư mục bằng nút (`webkitdirectory`) hoặc kéo thả vào cả thẻ "Thư mục hồ sơ" (Task 133). Kéo thả đọc qua `readDroppedFolder`
  (`shared/utils/dropped-folder.ts`): gọi `readEntries` tới khi trả đợt rỗng (Chrome trả tối đa 100 mục / đợt), đi cả thư mục con; file lấy kiểu này có
  `webkitRelativePath` rỗng nên đường dẫn lấy từ `fullPath` (bỏ `/` đầu), cùng dạng với nút chọn. Hai đường cùng đi `applyFolder`.
- Chỉ nhận đúng một thư mục; file lẻ / nhiều mục → "Kéo thả đúng một thư mục hồ sơ", thư mục không file → "Thư mục không có file nào".
  `dragover` luôn `preventDefault` (khi đang tải / kiểm thì `dropEffect = 'none'`) để thả nhầm không làm trình duyệt mở file rời trang.
  `dragleave` sang phần tử con giữ trạng thái kéo. Lúc đang kéo không hiện tên thư mục: trình duyệt chỉ cho đọc tên khi thả.
- Đếm thư mục theo đúng luật `CheckUploadFile` của BE: file hệ thống / `~$` bỏ qua trước tiên (`PACKAGE_SYSTEM_FILE_NAMES`,
  `PACKAGE_OFFICE_LOCK_FILE_PREFIX`), `.xlsx` là Excel (không giới hạn cỡ), `.xls` bỏ qua kèm câu "Excel cũ", đuôi ngoài
  loại đã tick bỏ qua, phiên DIP luôn nhận `.pdf`; PDF / ảnh > 100 MB, ghi âm / ghi hình > 1 GB là quá cỡ, không gửi.
- Tải lên: lô ≤ 200 file và ≤ 1,5 GB (BE nhận 2 GB, chừa phần đầu multipart), Excel xếp đầu, gửi tuần tự; tiến độ theo byte quy về cỡ
  file (`event.total` gồm cả phần đầu multipart). Lỗi mạng dừng ở lô k + nút "Thử lại lô này" gửi lại đúng lô k. `addFiles` dùng
  `SKIP_ERROR_TOAST` vì màn tự hiện banner. Mọi lô xong mà start lỗi thì bấm lại chỉ gọi start, không gửi lại file. F5 khi đang tải (có hỏi
  "Rời trang?", cả sau lô lỗi) rồi chọn lại thư mục thì FE gửi lại từ lô đầu; BE bỏ file đã nhận (`skipped` "Đã tải ở đợt trước", BE [32](../../../be/sh/nghiep-vu/32-dong-goi-phien-kiem.md)).
- Start lỗi `704` → toast "Chưa có Excel hoặc file tài liệu hợp lệ"; `211` (task ghi nhầm `210`) → "Máy chủ chạy nền chưa sẵn sàng".
- Nhớ phiên: `localStorage['packaging.session']` (bọc try/catch). Mở lại: `706` thì quên id; `pending` banner + nút Huỷ; `running` hỏi
  tiếp; đã xong tải kết quả rồi gọi thêm `build-progress` (`progress` không có `buildStatus`), đang dựng thì hỏi tiếp.
- Đang kiểm / đang dựng (`watchTask`): hỏi `progress` / `build-progress` ngay, rồi mỗi `BackgroundTaskUpdated` có `id` = `backgroundTaskId`
  hỏi lại một lần (sự kiện chỉ là tín hiệu); nối lại hub hỏi một lần, mất kết nối thì `pollWhileDisconnected`. Không còn hỏi 2 giây khi hub
  đang nối. Dưới thanh: "Tác vụ nền #id · trạng thái · Xem ở Tiến độ xử lý" khi `backgroundTaskId` khác null; `backgroundTaskStatus` = Đang
  chờ → "Đang chờ máy chủ nhận việc…" + `p-progressbar` indeterminate, Đang thử lại tô vàng. Phiên gián đoạn hiện như phiên lỗi (banner + Kiểm lại).
  Lưu ý: tác vụ chốt có thể phát sự kiện trước khi phiên kịp chốt → sau sự kiện Xong / Lỗi hỏi bù một lần sau `JOB_POLL_MS`, đừng bỏ kẻo màn treo
  "đang kiểm". `PHASE.PENDING` (phiên chưa start) khác "Đang chờ" của tác vụ nền. Dựng gói báo gần mỗi giây nên sự kiện gộp `throttleTime(JOB_POLL_MS)`.
  Lưu ý: mỗi lần hỏi bọc `catchError → EMPTY`; thiếu nó thì một lần lỗi mạng kết thúc cả luồng (hết nghe sự kiện, hết hỏi khi nối lại), màn treo dù tác vụ đã xong.
- Huỷ: `705` (job vừa xong) thì hiện kết quả thay vì báo lỗi; `706` coi như đã huỷ.
- Kết quả tải song song `result` + `documents?status=failed&pageSize=-1` + `build-progress` + `progress`. Thẻ "File không thuộc gói
  nào" lọc ở FE: `dossierId` rỗng và `fileRole` khác `excel` (lỗi Excel đã ở khối báo cáo sheet), phân trang 20 ở FE.
- Báo cáo sheet: "Chưa ghép (tuỳ chọn)" = `missing` trừ `missingRequired`; điểm = `round(score × 100)`, < 90 tô cam. Nhiều Excel chỉ
  mở sẵn khối có lỗi (một Excel thì luôn mở).
- Bảng gói và bảng file là bảng HTML tự dựng (`DataTable` không có dòng mở rộng); lọc nhanh Tất cả / Lỗi / Cảnh báo ở FE; mở dòng gọi
  `documents?dossierId=` 20 / trang, tải lại kết quả thì đóng hết dòng mở.
- Đóng gói bật khi phiên `passed` / `warning` / `failed`, còn ≥ 1 gói không lỗi và không đang dựng. Dialog điền sẵn từ `result`; lỗi
  `710`–`713` hiện dưới form, lỗi khác toast. Dựng xong (kể cả lỗi) tải lại `result` để cột Ghi chú có "Dựng gói lỗi"; xong thì mở tab gói.
- Tab "Gói đã đóng": mỗi lần mở gọi lại `packages` vì link ký sẵn sống 1 giờ; "Tải ZIP" = `window.open(downloadUrl, '_blank')`.

Dialog dùng `pInputText` + `<small>` tự vẽ cho lỗi cặp "Mã + Tên cơ quan lưu trữ". Trước đây `app-input-text` (OnPush) không vẽ lại khi
lỗi đặt từ ngoài; nay `AppBaseControl` đã tự vẽ lại theo `control.events` nên dùng lại được, nhưng chưa cần đổi.

## Đã kiểm (2026-12-02, Playwright + Chrome, FE 4200, BE trên LocalDB riêng)

38/38 ca. BE thật: Leader bị chặn + không thấy menu; tạo phiên; start không có file → `704`; F5 phiên `pending`; Huỷ thật; id cũ → `706`.
Giả lập bằng `page.route` (MinIO đầy): chip đếm (1 Excel · 1 tài liệu · 3 bỏ qua · 1 quá cỡ, đổi loại đếm lại); 251 file → lô 200 + 51,
lô 2 mất mạng → banner, thử lại gửi đúng 51 file; F5 lúc đang kiểm; Huỷ gặp `705`; dải kết luận, báo cáo sheet (89 tô cam), thẻ file
ngoài gói bỏ Excel, lọc Lỗi, mở gói 25 file sang trang 2; dialog (mã phông "P 01", chỉ nhập mã cơ quan → lỗi tại ô, `712` dưới form,
body gửi đúng); dựng xong mở tab gói, Tải ZIP mở tab mới, mở lại tab gọi lại `packages`; F5 sau khi dựng; mọi gói lỗi → khoá Đóng gói;
Kiểm lại.

Luồng thật 14/14 (BE trỏ `S3__S3_URL` vào một S3 giả chạy máy, vì MinIO dev đầy ổ, `PutObject` trả `209`): Excel điền từ gói mẫu
H49.64.33.2001.160 + 3 PDF + 1 PDF lạc → job kiểm thật ra Có lỗi đúng 1 file ngoài gói, 2 sheet đủ trường, file có Chữ ký số / PDF/A 2B /
số trang; dựng ZIP thật, tải qua link ký sẵn, giải nén có `METS.xml` + `representations/rep1/data`; Đóng gói lại → link mới, ZIP cũ bị xoá;
F5 sau dựng; phiên DIP thiếu `YC2025001.pdf` → gói lỗi đúng lý do, khoá Đóng gói.

MinIO thật (Task 98, 2026-12-05, LocalDB `ZZTEST98`, Chrome thật qua CDP, BE build hạ link gói 3 phút): thư mục SIP 252 file = lô 200 + 52; lô 2
mất mạng → thử lại đủ 252; mất phản hồi sau khi BE lưu → thử lại vẫn 252; lô lỗi + F5 + chọn lại → chỉ thêm 52 (trước khi BE bỏ trùng: 304 / 452
dòng, cả gói lỗi); dựng ZIP SIP 250 văn bản + DIP, tải, checksum khớp; link quá hạn chưa mở → `403`, mở lại tab có link mới; Đóng gói lại, Huỷ, job dọn
xoá sạch MinIO. Lưu ý: link đã tải một lần vẫn tải được sau hạn vì Cloudflare lưu đệm (BE [14](../../../be/sh/nghiep-vu/14-ho-so-xoa-xuat.md#xuất-excel-chạy-nền)).

Task 133 (2026-12-06, Chrome headless qua CDP, FE 4200, BE bản mới trên DB dev chung): 13/13 ca kéo thả bằng sự kiện `drop` giả với entry đúng
kiểu `FileSystemEntry` — 3 trạng thái vùng thả, rời sang phần tử con, file lẻ / 2 thư mục / thư mục rỗng, thư mục 160 mục có thư mục con ra
"1 Excel · 151 tài liệu · 7 bỏ qua" (rác + `~$` vào Bỏ qua), thả thư mục khác thay toàn bộ. Chưa kéo thả thư mục thật từ Explorer (headless không làm được).

> **Tiếp:** [18-man-ky-so.md](18-man-ky-so.md) — màn Ký số: mẫu chữ ký, cài plugin, lô ký.
