# Trang chủ Leader / Nhập liệu / QA (`/sohoa`)

> **Phần 22/23** · trước: [21-man-trang-chu.md](21-man-trang-chu.md) · mục lục: [README.md](README.md)

Ba trang `home-leader/`, `home-data/`, `home-qa/` dùng lại khối chung và luồng tải của trang Admin ([21](21-man-trang-chu.md)): `?range=`,
`switchMap` huỷ request cũ, `app-home-state`. Luật đếm của API ở [BE 39](../../../be/sh/nghiep-vu/39-trang-chu-theo-vai.md). Bố cục chung ở
`_home-role.scss`: hàng 3 thẻ, hàng biểu đồ 2 : 1, hàng 3 khối; dưới 1200 px các hàng xếp dọc, dưới 768 px thẻ xếp dọc.

## Quyền và chọn trang

| Trang | Quyền trang (thiếu thì "Bạn chưa được cấp quyền xem mục này", không gọi API) | API |
|---|---|---|
| Leader | `Assignment.Manage` | `GET operation/dashboard/leader?fromDate&toDate&projectId` |
| Nhập liệu | `Assignment.ViewOwn` (`FUNCTION_ASSIGNMENT_VIEW_OWN`) | `.../data` + `GET operation/my-assignment?kind=Data` |
| QA | `Assignment.ViewOwn` | `.../qa` + `GET operation/my-assignment?kind=QA` |

- Nhiều vai thì chỉ hiện một trang, ưu tiên Admin > Leader > Nhập liệu > QA (`HomeComponent`).
- Quyền từng khối: thiếu `Submission.QaStats` thì thẻ "QA đạt ngay lần đầu" của Leader và khối "Trường hay bị trả / đánh sai" (cả ba vai) hiện câu
  không quyền; thiếu `Wage.View` thì thẻ Tiền công hiện "—" + câu không quyền. Các khối khác luôn hiện. Không vai nào thấy giá công ty.
- Trang Nhập liệu / QA tải dashboard và 3 phiếu / đợt QA mới nhất (`HOME_TICKET_LIMIT`) cùng một lượt `forkJoin`; phiếu lỗi thì coi như
  không có phiếu, chỉ dashboard lỗi mới ra "Chưa tải được trang chủ".

## Leader

- Dropdown dự án (`app-select`, chỗ trống "Tất cả dự án", có nút xoá) nằm trong `home-header`, ghi `?projectId=`; danh sách lấy từ `projects[]`.
- **Ẩn phần QA** (`hasQa`): chọn một dự án thì theo `isQaEnabled` của dự án đó; Tất cả dự án thì chỉ ẩn khi mọi dự án đều tắt QA. Khi ẩn: bỏ
  thẻ QA đạt lần đầu (còn 2 thẻ), đường QA đạt trong biểu đồ, khối "Trường hay bị QA trả" (hàng dưới còn 2 khối).
- Thẻ: Tiến độ kiểm "Còn {notChecked + returned} văn bản chưa kiểm hoặc bị trả"; QA đạt lần đầu "{returned} văn bản đang bị trả";
  Tiền công đơn vị triệu "{memberCount} nhân viên".
- Sản lượng nhóm: cột Đã kiểm + đường QA đạt. Trạng thái văn bản: cùng vòng với Admin (`buildStatusParts`).
- Khối lượng từng người: thanh hai đoạn Đã kiểm / Tồn cùng thước theo người có tổng lớn nhất, số "đã kiểm / (đã kiểm + tồn)"; cao 5 dòng,
  nhiều hơn thì cuộn trong khối.
- Cần chú ý: Văn bản về pool (Khẩn) và Văn bản chưa ai giữ (Cần xử lý) → Chia phiếu; Dự án sắp hết hạn (Cần xử lý) và Văn bản đang bị trả
  (Theo dõi, `returnedHeld`) → Dự án.

## Nhập liệu

- Dải "Văn bản lưu gần nhất · {giờ}" (`home-latest`): giờ dạng "HH:mm hôm nay" hoặc "dd/MM HH:mm" (`formatWorkedTime`); nút Tiếp tục mở màn
  Nhập liệu của văn bản đó (`submissionLink(…, 'check')`). `latest` null thì không có dải. Nhãn hộp qua `withLocationPrefix` ("Hộp 1" không
  thành "Hộp Hộp 1"), không có hộp → "Hộp —".
- Thẻ: Còn phải kiểm "Gồm {returned} văn bản QA trả lại"; Đã kiểm trong kỳ + đường nhỏ theo ngày, "Trung bình {total / workingDays} văn bản mỗi
  ngày làm" (ẩn khi `workingDays` 0); Tiền công 2 số lẻ (`formatMillions(…, 2)`) "{quantity} trường tính tiền đã kiểm".
- Sản lượng (cột theo ngày) + vòng "Văn bản đang giữ". Khối Phiếu (`home-tickets`): "dự án · loại văn bản", thanh checked / total, Mở → danh
  sách văn bản của cặp; trống "Chưa có phiếu đang làm".
- Cần chú ý: Đã bị trả 2 lần (Khẩn) → màn Nhập liệu của `first`; Văn bản QA trả lại (Cần xử lý) → danh sách cặp BE trả; Dự án sắp hết hạn (Theo dõi).

## QA

- Dải "Văn bản chấm gần nhất" + nút Chấm tiếp → màn QA của văn bản đó.
- Thẻ: Chờ chấm "Gồm {rechecked} văn bản đã sửa, chờ chấm lại"; Đã chấm trong kỳ (lượt) "Tỷ lệ đạt {passRate}", null → "—";
  Tiền công "{quantity} lượt chấm được tính".
- Lượt chấm: cột chồng Đạt / Không đạt (`stacked`). Kết quả chấm: vòng Đạt / Không đạt, giữa là `passRate`.
- Đợt QA: thanh qaPassed / total, Mở → danh sách cặp; trống "Chưa có đợt QA đang mở".
- Cần chú ý: Đã sửa, chờ chấm lại (Cần xử lý) **chỉ báo số, không bấm** vì văn bản nằm rải nhiều cặp; Văn bản chờ chấm "đợt cũ nhất từ dd/MM"
  → danh sách cặp; Dự án sắp hết hạn (Theo dõi).

Lưu ý: nút trong `home-latest` điều hướng bằng `onClick` + `Router.navigate`. Gắn `routerLink` lên `p-button` làm thẻ host bấm được và hiện
viền đậm bao ngoài nút.

Lưu ý: link danh sách văn bản mở đúng cặp nhưng không lọc sẵn (ví dụ chỉ văn bản bị trả); lọc sẵn chưa làm.

## Đã kiểm thực tế

Chrome headless, BE trỏ `SO_HOA_DEMO` với dữ liệu `ZZTEST87` tạm (đã xoá): Leader Tất cả / chọn dự án không QA / bỏ chọn, Leader chỉ có dự án
không QA, Nhập liệu, QA, tài khoản Nhập liệu và QA chưa có việc, Admin vẫn ra trang Admin; bấm mọi nút điều hướng ra đúng màn; không lỗi JS.
40 / 40 đạt.
2026-12-11 (DB dùng chung, `ZZTEST145` đã xoá): Data thiếu `Submission.QaStats` / `Wage.View` (bỏ khỏi `/me` trong trình duyệt) → 2 khối hiện
"Bạn chưa được cấp quyền xem mục này", không gọi API của khối, không lỗi console; BE trả `403` cho tài khoản thiếu `Wage.View`. Data giữ phiếu thật
→ "Còn phải kiểm" 5; QA phụ trách giữ 1 văn bản đã kiểm → "Chờ chấm 1 văn bản".
Lưu ý: role thử mang tên khác Data / QA / Leader thì trang chủ ra lời chào chung (chọn trang theo **tên** vai), nên muốn kiểm khối không quyền
phải giữ tên vai và chỉ bỏ quyền.

> **Tiếp:** [23-man-chi-phi.md](23-man-chi-phi.md) — màn Chi phí (Admin): dải số, hai tab theo dự án / theo người, dialog chi tiết.
