# Màn Chia phiếu (Operation)

> **Phần 13/14** · trước: [12-man-cau-hinh.md](12-man-cau-hinh.md) · mục lục: [README.md](README.md)

Task 51 (giao phiếu), Task 52 (phiếu của một người, chuyển, thu hồi), 2026-11-23 → 25; Task 84 (chia nhiều người), 2026-12-02. BE ở
[23-chia-phieu.md](../../../be/sh/nghiep-vu/23-chia-phieu.md) và [26-thu-hoi-chuyen-phieu.md](../../../be/sh/nghiep-vu/26-thu-hoi-chuyen-phieu.md).
Picker cặp dùng chung mô tả ở [10-man-operation.md](10-man-operation.md).

| Thứ | Chỗ |
|---|---|
| Route | `/sohoa/operation/assignment?projectId=&documentTypeId=&role=&isActive=&keyword=`, `permissionGuard` [`MENU_OPERATION_ASSIGNMENT`, `FUNCTION_ASSIGNMENT_MANAGE`]; menu đổi chữ "Chia phiếu" |
| Màn | `features/operation/assignment/assignment-member-list.component.*` (bảng người = `member/paging` của Thành viên dự án) |
| Ô bảng | `assignment-cells.ts`: tên, trạng thái, `PAIR_IMPORTING_REASON`; kiểu data / kết quả của 3 dialog. Thao tác ⋯ Xem phiếu / Chia phiếu khai trong màn |
| Dialog | `assign-dialog/` (860px, cây 2 cấp), `ticket-dialog/` (860px, phiếu của một người), `move-dialog/` (520px, chuyển / thu hồi), `bulk-assign-dialog/` (1120px, chia nhiều người) |
| Service / model | `services/assignment.service.ts` (cây, xem trước, giao, phiếu, 4 API chuyển / thu hồi, 3 API `bulk`), `models/assignment.model.ts` |
| Hằng | `shared/constants/assignment.constants.ts` (vai trò, trần 1000 nút, trạng thái phiếu, mã lỗi, `BULK_*`) |

## Bảng người và giao phiếu (Task 51)

- Picker giữ cặp **Admin hoặc Leader**. Leader thấy và giao / thu / chuyển cho mọi Nhập liệu / QA của cặp như Admin; bảng không có cột
  "Người quản lý", chân bảng chỉ "n thành viên" (Task 136). Thiếu `FUNCTION_PROJECT_MEMBER_MANAGE` → không gọi bảng người, chỉ hiện câu xin quyền.
- Nhãn nút hộp ở cây, dialog Chuyển, chi tiết phiếu: `getBoxLabel` (`assign-dialog.component.ts`) gọi `withLocationPrefix` (`shared/utils/location-label.ts`,
  chung với dòng vị trí Nhập liệu / QA và Trang chủ): tên "1" → "Hộp 1", tên đã bắt đầu "hộp" (không phân biệt hoa thường) giữ nguyên, rỗng → "(Không có hộp)".
- Lọc nằm trên URL; mặc định Nhập liệu + Đang hoạt động (không ghi lên URL). Tab QA ẩn khi cặp không QA. Màn nhớ khoá "cặp + lọc" lần
  tải trước để picker và URL cùng báo đổi chỉ tải một lần; đổi lọc → trang 1.
- Mục Chia phiếu khoá kèm lý do (`disabledReason`) khi người đã tắt hoặc dự án `DONE` / `EXPIRED`, Lưu trữ với người không phải Admin (BE `818`).
- **Tick lưu trong `Map`**, khoá = hộp thường hoá chữ thường + `*` (cả hộp, `profileRange: null`) hoặc `=` + hồ sơ: tick giữ qua đổi
  trang / lọc. Tick hộp xoá tick hồ sơ con; bỏ một hồ sơ của hộp đang tick → tick mọi hồ sơ còn lại của hộp (danh sách đã đủ). Hộp "–" khi có hồ sơ
  con được tick. "Chưa giao trong nút đã chọn" cộng `unassigned` lúc tick. Vượt 1000 → toast cảnh báo, không tick.
- Chế độ Data: nút có văn bản về pool thì ô Chưa giao hiện "4 · 2 về pool" (`inPool`, phần sau chữ xám); QA không hiện.
- Hồ sơ của một hộp tải một lần khi mở: tuần tự đủ mọi trang 200 (trần BE) rồi mới gán; trang nào lỗi thì không gán dở, thu hộp lại.
  Thu rồi mở lại lúc đang tải không tải chuỗi thứ hai. Giữ qua đổi trang. `box ""` vẫn gửi lên (service không lọc bỏ).
- Luật nút (chốt 2026-12-12): cây Hộp → Hồ sơ, không hiện văn bản, khung 380px; nút = (hộp, hồ sơ); hoa thường và khoảng trắng đầu cuối
  như nhau; khác dù một dấu là hai hồ sơ, đ khác d; chọn hộp = mọi hồ sơ hiện có của hộp; cây và lúc giao khớp nhau, không sót, không lặp
  ([BE 23](../../../be/sh/nghiep-vu/23-chia-phieu.md)).
- Mọi đổi tick xoá kết quả xem trước; Giao chỉ bật khi đã xem trước và `canSave`. Lỗi khi Giao: `812 813 331 824 825 329` → tự xem
  trước lại; `818 805` → đóng, `reload()` picker; `811 821` → đóng, tải lại bảng. Toast lỗi là câu BE (`isResponseSucceed`).
- Lưu ý: Ô tick gốc (`<input type="checkbox">`) tự đảo trạng thái khi bấm; tick bị chặn (vượt 1000) thì binding không đổi nên Angular không
  đặt lại DOM → `syncCheckbox` gán tay `checked` / `indeterminate`. Đừng bỏ bước đó.
- Sau lỗi `812` lúc Giao chỉ xem trước lại (đúng CASE 51.14), **không** tải lại cây: số "Chưa giao" của nút vừa bị giao còn cũ tới
  khi đổi trang / lọc.

## Phiếu, chuyển, thu hồi (Task 52)

- Mục **Xem phiếu** luôn bấm được (người tắt, dự án đóng vẫn xem). Dialog phiếu: `assignment/ticket/paging` theo tab đang đứng +
  `assigneeUserId`, lọc trạng thái mặc định Đang làm (`1`), "Mọi trạng thái" không gửi `status` và thêm nhãn trạng thái cạnh số phiếu.
  `pageSize 10`. Bảng HTML tự dựng vì `DataTable` không có dòng con, cột ⋯ đặt `<app-tbl-action>`; "Chi tiết phiếu" (nhãn cố định, bấm lại thu gọn) gọi `assignment/{id}` một lần / phiếu, hiện chip.
- Chuyển / Thu hồi chỉ ở phiếu `ACTIVE` và dự án chưa đóng. Dialog chuyển / thu hồi mở chồng lên dialog phiếu; phạm vi "Cả phiếu" hoặc
  tick nút của phiếu (lấy nguyên `{ box, profileRange }` từ API 24, dùng lại nút dialog phiếu đã tải). Người nhận = `member/paging`
  cùng vai trò, đang hoạt động, `pageSize 200`, bỏ chính người đó, lọc trong ô chọn.
- Gửi: Nhập liệu cả phiếu `{ ticketId }`, theo nút `revoke { assigneeUserId, items }` / `transfer { fromUserId, toUserId, items }`; QA
  luôn `ticketId`, cả phiếu không gửi `items`.
- Xong: toast, đóng dialog chuyển / thu hồi, tải lại bảng phiếu; đóng dialog phiếu thì bảng người tải lại (cột Phiếu đang làm).
  Trang vừa hết phiếu (chuyển / thu hồi hết trang cuối) → lùi về trang cuối và tải lại đúng một lần, không lặp.
  Thiếu `FUNCTION_PROJECT_MEMBER_MANAGE` → không gọi `member/paging`, dòng vàng thay ô chọn người nhận, nút Chuyển khoá.
  Lỗi: `815 816 817` → đóng, tải lại bảng phiếu; `818 805` → đóng cả hai, `reload()` picker; mã khác giữ dialog. Bốn API ghi đặt
  `SKIP_ERROR_TOAST` → HTTP 400 báo "Dữ liệu gửi lên không hợp lệ".
- Lệch thiết kế theo CASE: dòng phụ dialog chuyển / thu hồi chỉ "<n> văn bản" (thiết kế có thêm "x chưa kiểm").
- Lưu ý: Dev server (`ng serve`) mở lâu không thấy file mới được import lúc file đó chưa tồn tại: bấm Phiếu lại mở dialog Chia phiếu (code
  bảng người cũ). Chạm lại file import (lưu lại) để build lại; `npm run build:sohoa` không bị.

- Cặp đang import (Task 96, [19](19-man-tien-do-xu-ly.md)): banner dưới hộp hướng dẫn (dự án đóng thì không), khoá Chia nhiều người, Chia phiếu
  từng dòng (lý do "Cặp đang import", sau "dự án đóng"), nút Giao của dialog đang mở (giữ ô đã tick), Chuyển / Thu hồi; xem phiếu vẫn được.

## Chia nhiều người (Task 84)

- Hàng lọc bên phải: chữ "{n} văn bản chưa giao" (QA: "đã kiểm chưa có QA") từ `bulk/summary?role=` + nút **Chia nhiều người**, khoá
  khi n = 0 hoặc dự án đóng. Summary tải lại khi đổi cặp / tab, sau mọi dialog đóng có kết quả; chặn kết quả về muộn theo khoá cặp + vai trò.
- Dialog 4 bước, lưới `minmax(0,5fr) minmax(0,7fr)`: chọn người (`app-multi-select` chip, ≤ 50; "thêm nhanh cả nhóm" chỉ khi có
  `FUNCTION_STAFF_GROUP_MANAGE`, chỉ thêm người có trong danh sách hợp lệ, bỏ trùng), Chia theo (Hộp / Hồ sơ khoá khi summary = 0),
  Cách chia, Phương án. Dải 4 ô luôn theo CASE 84.2: ô cuối Data = Về pool, QA = số QA đang chọn.
- Mọi đổi (người, đơn vị, cách chia, số nhập tay) đẩy vào `_previewTrigger` → debounce 400 ms + `switchMap` gọi `bulk/preview`, không có
  nút Xem trước. Lỗi xem trước hiện câu BE trong hộp đỏ dưới bảng (không toast); `818 805` → đóng, `reload()` picker; `811 821` → đóng, tải lại bảng.
- Bảng xếp theo thứ tự chip, màu `bulk-person-{(i % 8) + 1}` → token `--app-person-1..8` (khai ở `:root`). Sang Nhập tay thì điền sẵn số từ
  phương án đang xem; đổi đơn vị xoá số nhập tay. Ô nhập đỏ khi phiếu Data > 1000 văn bản. Đoạn thanh tỉ lệ < 12% chỉ để `title`.
- Giao gửi kèm `previewToken`; `827` (dữ liệu đổi giữa lúc xem và lúc giao) → toast cảnh báo câu BE, giữ dialog, tự xem trước lại.
  Thành công → "Đã giao {k} phiếu", bảng người + summary tải lại.
- Lệch thiết kế: gợi ý của Hộp / Tuần tự tự viết (thiết kế chưa có); màu người dùng token thay mã màu cứng.
- Lưu ý: Lần đầu chạy `npm install` thiếu gói thì dev server 4200 đang mở hiện lớp lỗi Vite che mọi cú bấm tới khi nạp lại trang.

## Đã kiểm

Task 80.1 / 80.2, 2026-12-02, Chrome headless trên LocalDB riêng (đã xoá): 4 ca. 80.1: 11 phiếu, chuyển nốt phiếu trang 2 thì
dialog về trang 1 đủ 10 phiếu (đối chiếu DB). 80.2: Leader bị gỡ quyền Quản lý thành viên dự án trong DB test, màn hiện câu xin quyền
và không gọi `member/paging`. Chưa đo lại trên build cũ để so: ca 80.1 chỉ chứng minh bản mới.

Task 84, 2026-12-02, Chrome headless trên LocalDB riêng (đã xoá): 25 ca, gồm chia đều 494 / 493 / 493, Hồ sơ + Nhập tay vượt trần,
tổng vượt số hồ sơ (lỗi BE dưới bảng), bỏ người bằng ×, hai tab giao chồng → `827` thật rồi giao lại đúng 160 / 160 / 160 (đối chiếu DB),
metadata không hộp, QA có văn bản `331`, Leader chỉ thấy người mình quản lý và thêm cả nhóm không trùng.

Chrome headless trên dự án test riêng (đã xoá), 2026-11-23: đủ 13 ca mục 51.3. 2026-11-25: đủ 11 ca mục 52.3 (16 bước) + 14 ca bổ
sung: đủ 6 dạng body của 52.7 (bắt request), lỗi thật `815` (phiếu xoá mềm bằng SQL) / `816` / `817` / `818` / `811` / `821` / `331`,
phân trang 11 phiếu; `812`, `825`, HTTP 400 **giả lập** bằng chặn request.
2026-12-11 (DB dùng chung, `ZZTEST145` đã xoá): `warnings` hiện đủ sau Xem trước; `811` thật lúc Giao (tắt người nhận khi dialog đang mở) →
toast câu BE, đóng dialog; BE chặn 1001 nút `400`. `821` không còn điều kiện thật lúc Giao (Leader quản lý cả cặp, BE chỉ ném ở màn Thành viên).
M2-G26 đã sửa: hộp > 200 hồ sơ tải đủ mọi trang trước khi tách (hộp 1005 bỏ 1 hồ sơ → 1004 nút > 1000 → toast trần, giữ tick cả hộp).
Đo trên DB dev qua tunnel: `qa/transfer` mất ~11 giây, `qa/revoke` ~6 giây (nút xoay suốt lúc chờ, không phải lỗi FE).

> **Tiếp:** [14-man-tien-cong.md](14-man-tien-cong.md) — màn Tiền công: chế độ xem theo vai trò, bảng nhóm cột, dải tổng.

Đã kiểm 2026-12-13 trên DB demo: cây Hộp → Hồ sơ tải đủ trang (250 hồ sơ 2 trang, 1005 hồ sơ 6 trang), mở / đóng nhanh chỉ một chuỗi request, trang lỗi giữa chừng thì hộp co lại và mở lại tải đủ; giao nguyên hộp trừ một nút, giới hạn 1000 / 825 / 812 đúng.
