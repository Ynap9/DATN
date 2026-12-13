# Trang chủ Admin (`/sohoa`)

> **Phần 21/23** · trước: [20-man-ai-nha-cung-cap.md](20-man-ai-nha-cung-cap.md) · mục lục: [README.md](README.md)

Trang chủ `features/home/`: tài liệu này ghi khối chung và trang Admin, trang Leader / Nhập liệu / QA ở [22](22-man-trang-chu-vai.md). Nghiệp vụ và luật đếm của API ở
[BE 39](../../../be/sh/nghiep-vu/39-trang-chu-theo-vai.md), tài liệu này chỉ ghi phía FE.

## Route, API, quyền

- `/sohoa` (con `''` của `AppLayout`) nạp lười `HomeComponent` bằng `loadComponent` để chart.js không vào bundle đầu. `HomeComponent` chọn một trang theo vai,
  ưu tiên Admin / SuperAdmin → Leader → Data → QA; không vai nào → thẻ "Xin chào".
- API `GET operation/dashboard/admin?fromDate&toDate` (`DashboardService.findAdmin`, model `models/dashboard.model.ts`). Quyền
  `Function.Operation.Dashboard.View` (`FUNCTION_DASHBOARD_VIEW`); thiếu quyền thì không gọi API.
- Khoảng 7 / 30 (mặc định) / 90 ngày ở `?range=`. Thiếu / sai thì ghi `?range=30` (`replaceUrl`) rồi mới tải, nên chỉ một request.
  `buildHomeRange`: gồm cả hai đầu, kết thúc hôm nay theo lịch địa phương. Đổi khoảng / Làm mới đi qua `switchMap` huỷ request cũ; số cũ
  giữ và làm mờ (`is-stale`) tới khi có số mới.

## Khối dùng chung (`features/home/`)

| Khối | Việc |
|---|---|
| `home-header` | Tiêu đề, chọn 7 / 30 / 90 ngày, nút Làm mới; `<ng-content>` sau tiêu đề cho bộ lọc riêng của trang (dropdown dự án của Leader) |
| `home-state` | Không quyền: "Bạn chưa được cấp quyền xem mục này"; lỗi: "Chưa tải được trang chủ" + Thử lại; chưa có số: skeleton; tải lại: mờ |
| `home-stat-card` | Nhãn + giá trị + đơn vị; delta ▲ xanh / ▼ đỏ, `null` ẩn, 0 → "0 điểm" xám không mũi tên; slot `[statVisual]` + dòng ghi chú (rỗng tự ẩn). Tuỳ chọn: `iconTone` (`HOME_ICON_TONE`), `placeholder` (khung đứt nét giữ chỗ), `deltaBesideValue`; cỡ qua biến `--stat-*` |
| `home-donut` | Vòng (cutout 70%, khe 2px = viền màu `--app-surface`) + chú giải số và %, tổng 0 vẽ vòng xám không khe; `horizontal` đặt chú giải bên phải, cỡ `--donut-size`. Đổi kiểu áp cho cả 4 trang chủ |
| `home-token-card` | Khối Token gọi API AI (chỉ Admin), nhận `aiTokens` của dashboard + `groupWeekly`, không gọi API riêng: tab Theo ngày cột chồng vào / ra (trục số gọn); tab Theo mô hình thanh 2 đoạn vào / ra theo model nhiều token nhất, sắp giảm dần, cuộn trong khối; chân khối tổng token · lượt gọi · lượt đọc + chú giải. Màu / nhãn ở `HOME_TOKEN_PART`. `totalTokens` = 0 → khung trống "Chưa có dữ liệu" ở cả hai tab |
| `home-bar-list` | Thanh theo giá trị lớn nhất, có câu khi trống; `color` token thanh, mặc định `--app-accent`; `ranked` thêm số thứ tự, tô đậm `HOME_HIGHLIGHT_RANKS` hạng đầu |
| `home-attention` | Ẩn dòng số 0, số ở tiêu đề = số dòng đang hiện, không còn dòng nào thì "Không có việc cần chú ý"; mức Khẩn đỏ / Cần xử lý vàng / Theo dõi xanh; bấm mở màn đích, dòng không có `link` chỉ báo số (không bấm) |
| `home-daily-chart` | Cột + đường theo ngày; `groupWeekly` gộp 7 ngày tính lùi từ ngày cuối, tooltip "Tuần đến dd/MM"; `stacked` chồng các dãy cột; `height` đặt cao canvas; `compactAxis` ghi trục Y gọn (900k, 1,2tr), tooltip vẫn đủ số |
| `home-latest`, `home-tickets` | Dải văn bản gần nhất và danh sách phiếu / đợt QA của trang Nhập liệu / QA, xem [22](22-man-trang-chu-vai.md) |

Khung thẻ ở `_home-card.scss`, kiểu, hằng và hàm chung (`HOME_RANGE`, `HOME_SEVERITY`, `IHomeDonutPart`, `IHomeChartSeries`, `HOME_FLOW_MODE`,
`buildSparkPath`, `buildStatusParts`, `pairListLink`, `submissionLink`, `DELETED_USER_LABEL`) ở `home.constants.ts`. Số định dạng bằng `formatNumber`, `formatPercent`, `formatPoints`, `formatDecimal`, `formatMillions`, `formatCompact`, `formatLarge`, `toPercent` ở
`shared/utils/number-format.ts` (dùng chung với [15](15-man-bao-cao-tien-do.md)).

## Trang Admin (`home-admin/`)

Thứ tự từ trên xuống, mọi số lấy từ một response:

1. **Sáu thẻ** (6 cột):
   - Tổng văn bản: `documents.total`, "Đã kiểm n" = `documents.checked`.
   - Đã kiểm trong kỳ: `progress.checkedInPeriod`, "Trung bình x mỗi ngày" = `progress.averagePerDay`.
   - Tiến độ số hoá: `progress.percent` + delta cạnh số + thanh; "Còn {n} văn bản" với n = `total − checked` (gồm cả bị trả, Task 133 thay luật Task 86).
   - QA đạt ngay lần đầu: `firstPass.rate`, null → "—", delta cạnh số; ghi chú "n văn bản đang bị trả" (`documents.returned`).
   - Tiền công: đơn vị triệu; có giá công ty thì thêm "Giá công ty n triệu".
   - Token AI trong kỳ: `aiTokens.totalTokens` (dưới 1 triệu ghi đủ, từ 1 triệu ra "x triệu" như Tiền công) + "Vào x · ra y"; 0 → "0" + "Chưa ghi nhận lượt gọi nào". Không quy ra tiền, không delta.
2. **Tiến độ và sản lượng** (`home-admin-flow`), chọn 1 trong 2 chế độ:
   - Luỹ kế (mặc định): hai đường luỹ kế Đã kiểm / QA đạt, đường đứt Tổng khối lượng, nét dự báo tuyến tính từ ngày cuối tới tổng sau `etaDays`,
     chỉ vẽ tối đa 60% độ dài kỳ; tiêu đề "Dự kiến kiểm xong khoảng dd/MM" khi có `etaDays`.
   - Sản lượng: cột Đã kiểm + đường QA đạt; khoảng 90 ngày gộp tuần. Gộp tuần chỉ ở chế độ này, Luỹ kế vẽ từng ngày.
3. **Trạng thái văn bản** (cùng hàng với khối 2, donut `horizontal`): QA đạt, Chờ QA, Chưa kiểm, Bị trả (= `documents.returned`); thêm "Đã kiểm (không QA)" khi > 0.
4. Hàng dưới, 3 khối: **Token gọi API AI** (`home-token-card`), **Năng suất nhập liệu** (`topEntryUsers`, `ranked`; người không còn tên
   lẫn tên đăng nhập hiện "Tài khoản đã xoá"), **Cần chú ý** 4 dòng: Dự án quá hạn → Hạn dự án; Tác vụ nền bị lỗi → Tiến độ xử lý; Dự án sắp hết hạn
   → Hạn dự án; Văn bản về pool → Chia phiếu (`ASSIGNMENT_URL`). Danh sách tự cuộn trong khung.

Trang không cuộn từ 1201 px trở lên: `:host` cao `calc(100dvh − --app-topbar-h − 3.25rem)` (tối thiểu 560 px), thẻ một hàng, hai hàng khối chia
`minmax(0, …fr)`, `home-state` / `.home-content` giãn lấp chiều cao. Chart.js cần chiều cao đo được nên canvas đặt `absolute` trong `.flow-chart`.
Mixin `home-compact` (`_home-card.scss`, rộng ≤ 1366 px hoặc cao ≤ 820 px) co chữ, khoảng cách và ẩn icon thẻ qua biến CSS; biến có giá trị mặc
định nên trang Leader / Nhập liệu / QA không đổi. Dưới 1200 px bỏ khoá chiều cao, thẻ 3 cột, các khối xếp dọc, trang cuộn như thường. Màu dùng token `--app-*`: Đã kiểm `--app-accent`, QA đạt `--app-blue` (theme không có tím).

Lưu ý: chart.js vẽ canvas nên đọc màu bằng `readCssVar(document.documentElement, …)` (`shared/utils/css-var.ts`). Đọc trên phần tử của khối thì ra chuỗi
rỗng khi khối chưa gắn DOM (view nằm trong `@if`, lần tải đầu): vòng tròn tô đen, đường ra màu mặc định, và `computed` không tính lại tới khi dữ liệu đổi.

Lưu ý: nội dung chiếu vào `app-home-state` vẫn được tạo ở phía cha dù trạng thái đang là lỗi / skeleton, nên phải bọc `@if (dashboard(); as data)`
để không đọc `null`.

## Đã kiểm thực tế

Chrome headless qua CDP, DB demo `SO_HOA_DEMO`: 1366 / 1920 / 1100 px; 7 / 30 / 90 ngày; hai chế độ biểu đồ; dòng Cần chú ý bấm đúng màn;
`?range` sai tự về 30; Làm mới; chặn API ra lỗi 500 → "Chưa tải được trang chủ" + Thử lại; vai khác chỉ có lời chào; DB trống (LocalDB). Đạt.
Nhãn chênh lệch bằng 0 đã kiểm 2026-12-13 (Task 148, giả lập response): hiện "0 điểm", lớp `is-flat`, không mũi tên.
Đã kiểm 2026-12-13 (Task 148, DB demo, Admin): khối Token AI khớp SQL (thẻ 4.300, vào 4.000, ra 300, chân khối "3 lượt gọi · 2 lượt đọc"); tab Theo mô hình hai dòng, nhiều token hơn ở trên, thanh dài nhất đầy, tên nhà cung cấp dưới tên model; kỳ không có token hiện "Chưa có dữ liệu" cả hai tab và thẻ "0"; kỳ 90 ngày gộp cột theo tuần; 1.154.000 token hiện "1,2 triệu", dòng phụ "Vào 1,2 triệu · ra 50.300"; không có chữ "tiền" hay "đ" trong khối. Chưa kiểm: cỡ 1280 × 720 (không đổi được cỡ cửa sổ trình duyệt công cụ).
Task 133 (2026-12-06, DB dev chung, BE bản mới): 1440×900 và 1280×720 đủ 6 thẻ, trang không cuộn, không khối tràn đáy, chữ trong thẻ không bị cắt,
"Còn n" và TB/ngày khớp API.
Task 139 (2026-12-06, Chrome headless, BE trỏ `SO_HOA_DEMO` + `ZZTEST139` đã xoá): 29 ca K1–K7 đạt — 1440×900 / 1280×720 không cuộn, 6 thẻ khớp
API ở 7 / 30 / 90 ngày, đổi tab Token không gọi API, 5 dòng Năng suất (dữ liệu chèn vào response) vừa khối ở 720, Cần chú ý 4 dòng cuộn trong
khối, lỗi 500 + Thử lại, 1100 px thẻ 3 × 2, donut trang Leader / Nhập liệu / QA vẫn chú giải dưới vòng.
2026-12-11 (DB dùng chung, `ZZTEST145` đã xoá): 6 thẻ, không cuộn ở 1440×900 / 1280×720, khối token 2 tab, donut, không lỗi console. Thẻ Token AI
còn "—" vì FE của Task 141 chưa merge. Tài khoản thiếu quyền: xem [22](22-man-trang-chu-vai.md#đã-kiểm-thực-tế).

Lệch spec Task 139 (đã chốt): giữ cách của Task 133 — "Đã kiểm trong kỳ" lấy số BE `checkedInPeriod` / `averagePerDay` (không cộng `days[]`),
"Còn n" = `total − checked`, input donut tên `horizontal` (không `legendPosition`).

> **Tiếp:** [22-man-trang-chu-vai.md](22-man-trang-chu-vai.md) — trang chủ Leader / Nhập liệu / QA.
