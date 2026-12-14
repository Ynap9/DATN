# Vận hành — trang chủ theo vai trò (dashboard)

> **Phần 39/39** · trước: [38-kiem-tron-luong-demo.md](38-kiem-tron-luong-demo.md) · mục lục: [README.md](README.md)

Task 85 (2026-12-05). Bốn API chỉ đọc cấp số cho trang chủ của Admin, Leader, Data, QA (thiết kế FE Task 86). Không transaction, không audit,
không đổi DB (không migration), không mã lỗi mới. Thêm **một** key quyền `Function.Operation.Dashboard.View`. Mọi số dùng lại luật đếm đã có
(tiến độ theo ngày [17](17-thong-ke-qa.md), người được tính [31](31-nang-suat-theo-nguoi.md), tiền công [24](24-don-gia-tien-cong.md), hạn dự án
[15](15-han-du-an.md)), không viết luật đếm thứ hai.

## API

| Endpoint (`api/v1/operation/dashboard/...`) | Quyền | Vai trò người gọi |
|---|---|---|
| `GET admin?fromDate&toDate` | `Function.Operation.Dashboard.View` (mới, con của `Menu.Operation`, seeder cấp Admin) | Admin / SuperAdmin |
| `GET leader?projectId&fromDate&toDate` | `Function.Operation.Assignment.Manage` | Leader |
| `GET data?fromDate&toDate` | `Function.Operation.Assignment.ViewOwn` | Data |
| `GET qa?fromDate&toDate` | `Function.Operation.Assignment.ViewOwn` | QA |

- Gọi trang không đúng vai (Admin gọi `data`, Data gọi `qa`, ...) → `400` "Trang chủ này không dành cho vai trò của bạn". Admin có mọi key
  nên key thôi chưa đủ chặn, vai trò kiểm ở `DashboardDomainService.EnsureRole`.
- Khoảng ngày: chuẩn hoá như thống kê QA (`SubmissionDomainService.NormalizeStatsDateRange`): thiếu thì 30 ngày tới hôm nay, tối đa 366 ngày,
  cùng câu lỗi `400`. Response trả lại `fromDate` / `toDate` đã chuẩn hoá.
- **Kỳ trước** = khoảng cùng độ dài nằm ngay trước `fromDate`. Chênh lệch là `null` khi kỳ trước có mẫu số `0` (FE ẩn mũi tên, không ghi 0%).
- Người dùng chưa có việc gì: mọi số `0`, mảng rỗng, `latest` / tỷ lệ / chênh lệch `null`, không lỗi.

## Nhóm trạng thái văn bản (`documents`)

Năm nhóm **không chồng nhau**, cộng lại bằng `total` (`DashboardDomainService.SummarizeDocuments`); `checked` = `qaPassed` + `waitingQa` + `checkedNoQa`
(trang chủ Admin hiện "Đã kiểm n" và "Còn `total` − `checked`", phần còn gồm cả bị trả):

| Trường | Văn bản |
|---|---|
| `notChecked` | Chưa kiểm |
| `returned` = `returnedHeld` + `returnedPool` | Bị trả: còn người giữ Data / không còn ai giữ (bị trả lần 3 về pool, [36](36-chia-nhieu-nguoi.md)) |
| `qaPassed` | Đã kiểm + QA đạt (kể cả dự án không QA mà có dữ liệu Đạt cũ) |
| `waitingQa` | Đã kiểm, chưa QA đạt, dự án **có** QA |
| `checkedNoQa` | Đã kiểm, chưa QA đạt, dự án **không** QA |

`progress.percent` = (`qaPassed` + `waitingQa` + `checkedNoQa`) / `total`; `deltaPoints` = số văn bản đang Đã kiểm mà lượt **vào** Đã kiểm gần nhất
rơi trong kỳ, chia `total` (phần tiến độ kỳ này góp vào). `etaDays` = làm tròn lên (`total` − đã kiểm) × số ngày của kỳ / số đã kiểm trong kỳ;
kỳ không kiểm được văn bản nào hoặc đã kiểm hết thì `null`. `checkedInPeriod` = số đã kiểm trong kỳ (cùng số dùng cho `etaDays`, theo lượt vào Đã
kiểm gần nhất); `averagePerDay` = `checkedInPeriod` / số ngày lịch của kỳ, làm tròn 1 chữ số (`CalculateAveragePerDay`, kỳ ≤ 0 ngày → 0).

## Theo ngày, QA đạt lần đầu, trường sai nhiều

- `days[]` đủ mọi ngày của kỳ. `checkedCount` / `qaPassedCount` đúng luật `progress-stats/daily` ([17](17-thong-ke-qa.md)), cộng trên nhiều cặp.
- `cumulativeChecked` / `cumulativeQaPassed` (chỉ Admin): số văn bản **đang** Đã kiểm / QA đạt mà lượt đưa vào trạng thái đó gần nhất ≤ ngày
  đó. Văn bản không có log (dữ liệu cũ) tính từ đầu kỳ. Kỳ kết thúc hôm nay thì ngày cuối = tổng hiện tại (K2).
- `firstPass`: văn bản có lượt chấm QA **đầu tiên** rơi trong kỳ (`firstReviewCount`) và lượt đó Đạt (`firstPassCount`; bỏ lượt tự đạt theo mẫu), tỷ lệ, `deltaPoints`
  với kỳ trước. Chỉ cặp của dự án có QA.
- `topWrongFields` (5 dòng): mỗi lượt Không đạt trong kỳ, mỗi trường bị đánh dấu sai trong lượt đó cộng 1. Hai dòng trong 5 dòng trả về trùng tên mà khác metadata thì
  thêm `(tên metadata)`; trường đã xoá giữ hậu tố đã có. Khác `qa-stats/fields` ([17](17-thong-ke-qa.md)) chỉ xét lần chấm cuối trong kỳ của mỗi văn
  bản: ở đây văn bản bị Không đạt hai lần cùng trường thì trường đó cộng 2.

## Admin

| Trường | Nội dung |
|---|---|
| `documents`, `progress`, `days` (kèm luỹ kế), `firstPass` | Trên mọi cặp; `firstPass` chỉ cặp dự án có QA |
| `money` | `actualAmount`, `companyAmount` cộng các dòng Data / QA của dự án Đang triển khai / Đang nghiệm thu / Đã xong (không tính Hết hạn); `companyAmount = null` khi không dòng nào có giá công ty; luôn bằng tổng màn Chi phí ([41](41-chi-phi.md)) |
| `topEntryUsers` | 5 người có nhiều văn bản được tính lượt kiểm nhất trong kỳ (luật [31](31-nang-suat-theo-nguoi.md)), bỏ dòng "Không gắn người" |
| `alerts` | `overdueProjects {count, maxOverdueDays}` (hết hạn hoặc quá hạn khi nghiệm thu), `warningProjects {count, minDaysLeft}` (trong số ngày báo trước đang cấu hình), `failedTasksToday` (tác vụ nền Thất bại kết thúc hôm nay), `poolDocuments` (= `returnedPool`) |
| `aiTokens` | Đọc `ai.AiUsageLog` qua `IAiUsageQuery.FindTokenUsage` (module Ai), mọi dòng có `CreatedDate` trong [`fromDate`, `toDate` + 1 ngày): mọi dự án (kể cả đã xoá), mọi nguồn, kể cả lượt lỗi vì token đã tốn. Chỉ token, không quy ra tiền: `inputTokens`, `outputTokens`, `totalTokens`, `calls` (lần gọi model), `readCount` (số dòng sổ); `days[] {date, inputTokens, outputTokens, calls}` đủ mọi ngày, ngày trống 0; `models[] {aiModelId, modelName, providerName, inputTokens, outputTokens, calls, readCount}` sắp theo tổng token giảm dần rồi tên, tên lấy cả model / nhà cung cấp đã xoá mềm, không còn dòng model thì "Model #id". Kỳ trống: tổng 0, `models` rỗng |

## Leader

- Phạm vi = các cặp người gọi đang là Leader (dòng Leader chưa gỡ, đang bật). `projectId` ngoài phạm vi → `303`. `projects[] {id, name, isQaEnabled}` luôn là mọi dự án
  trong phạm vi để đổ dropdown, không phụ thuộc `projectId`; FE dùng `isQaEnabled` để ẩn phần QA ([FE 22](../../../fe/sh/architecture/22-man-trang-chu-vai.md)).
- `documents`, `progress`, `days` (không luỹ kế), `firstPass`, `topWrongFields` như Admin nhưng trên phạm vi.
- `money {actualAmount, memberCount}`: thực nhận của **mọi** dòng Data / QA của các cặp trong phạm vi, mọi trạng thái dự án; không có giá công ty.
- `members[]`: mọi nhân viên Data (dòng chưa gỡ) của các cặp trong phạm vi (`DashboardQuery.FindPairDataMembers`, gộp theo người), `checkedCount` theo luật [31](31-nang-suat-theo-nguoi.md) trong kỳ,
  `holdingNotChecked` = văn bản chưa Đã kiểm đang giữ; sắp `checkedCount` giảm dần.
- `alerts`: `poolDocuments`, `unassignedDocuments` (chưa kiểm, chưa ai giữ Data), `warningProjects`, `returnedHeld`.

## Data

| Trường | Nội dung |
|---|---|
| `latest` | Văn bản lưu gần nhất còn mở được (như `latest-working` kiểu kiểm tra, [28](28-van-ban-dang-lam.md)) trên mọi cặp, kèm `projectId`, `documentTypeId` |
| `toCheck {total, returned}` | Văn bản đang giữ chưa kiểm + bị trả |
| `checked {total, deltaPercent, workingDays, days}` | Số văn bản được tính lượt kiểm cho mình trong kỳ, so kỳ trước |
| `money {actualAmount, quantity}` | Tiền thực nhận của mình, gồm dòng đã gỡ và dự án Hết hạn |
| `documents` | Nhóm trạng thái của văn bản mình đang giữ Data |
| `topWrongFields` | Như trên, chỉ văn bản mình là người nhập được tính |
| `alerts` | `returnedTwice {count, first}`: văn bản đang giữ đã bị trả ≥ 2 lần (`AssignmentConst.ENTRY_RETURNS_BEFORE_POOL`), trả thêm lần nữa là về pool; `returned {count, projectId, documentTypeId}` của cặp có nhiều văn bản bị trả nhất; `warningProjects` của dự án mình là thành viên |

## QA

| Trường | Nội dung |
|---|---|
| `latest` | Như Data, kiểu chấm QA |
| `waiting {total, rechecked}` | Văn bản đang giữ QA, Đã kiểm, chưa chấm; `rechecked` = từng có lượt Không đạt (chấm lại) |
| `reviews {total, passed, failed, passRate, deltaPercent, days}` | Lượt chấm được tính cho mình (luật [31](31-nang-suat-theo-nguoi.md), bỏ Đạt → Đạt) |
| `money`, `topWrongFields` | Như Data; trường sai tính trên lượt mình chấm |
| `alerts` | `rechecked`, `waiting {count, oldestBatchDate, projectId, documentTypeId}` (đợt QA còn mở cũ nhất, cặp chờ nhiều nhất), `warningProjects` |

## Code

- Controller `DashboardController`, service `DashboardService` (chỉ điều phối), luật thuần ở `DashboardDomainService` (static, có unit test
  `DashboardDomainServiceTests`), đếm mới ở `DashboardQuery`.
- Luật đếm của `SubmissionQuery` mở cho **nhiều cặp** (`List<SubmissionPairDto>?`, `null` = mọi cặp) thay vì viết lại: `QueryCheckedDays`,
  `QueryQaPassedDays`, `FindQaReviewsAsync`, `QueryEntryLogs`, `QueryReviewerLogs`; thêm `FindEntryUserCounts`, `FindEntryDailyCounts`,
  `FindReviewerDailyCounts`, `FindFirstReviewDailyCounts`, `FindTopWrongFields`. Lọc cặp dùng chung `SubmissionScopeExtension.ScopePairs`.
  Màn cũ gọi với đúng một cặp nên kết quả không đổi.
- Tiền: thành tiền một dòng chuyển xuống `WageDomainService.CalculateLine` để `wage/paging`, Excel tiền công và trang chủ dùng chung (K3);
  khối lượng đọc `WageQuery.FindQuantities` (cache 60 giây theo dự án, [24](24-don-gia-tien-cong.md)).
- `ViewLatestWorkingSubmissionDto` thêm `projectId`, `documentTypeId` (thêm trường, không đổi trường cũ của `latest-working`).

Lưu ý: nhiều cặp lọc bằng `Contains` trên chuỗi `"projectId:documentTypeId"` sau khi lọc `ProjectId`; Admin truyền mọi cặp dự án có QA cho
`firstPass`. Số cặp vượt ~2000 sẽ chạm trần 2100 tham số của SQL Server, lúc đó phải đổi sang join bảng cặp.

Lưu ý: số trang chủ và tiền công có thể lệch số năng suất theo kỳ (cố ý, như [31](31-nang-suat-theo-nguoi.md#khác-tiền-công-cố-ý)).

## Đã kiểm thực tế

2026-12-05 bằng API thật, BE Debug trỏ `SO_HOA_DEMO` ([../db/demo.md](../db/demo.md)), 4 tài khoản tạm `zztest85.*` (đã xoá qua API;
còn audit, dòng thành viên đã gỡ và 8 thông báo mồ côi chờ job dọn 30 ngày). Mọi số đối chiếu bằng SQL độc lập hoặc API cũ:

| Kiểm | Kết quả |
|---|---|
| K1 nhóm trạng thái | 97 = 27 + 3 + 33 + 8 + 26, từng nhóm khớp SQL; `days` hôm nay 70 đã kiểm = SQL; QA đạt lần đầu 36 / 31 = SQL |
| K2 luỹ kế | Ngày cuối 67 / 33 = số đang Đã kiểm / QA đạt. Đã kiểm trong ngày (70) lớn hơn luỹ kế vì 3 văn bản kiểm rồi bị trả trong ngày |
| K3 tiền | 98.150 / 118.900 = tổng `summary` của `wage/paging` 5 dự án (bỏ dự án Hết hạn 13.750); dự án 1 khớp SQL khối lượng × giá |
| K4 Leader | Leader tạm ở 3 cặp: `total` 55 = 20 + 20 + 15, `days` = tổng `progress-stats/daily` 3 cặp (31 / 17), lọc dự án 7 đúng, dự án 5 → `303` |
| K5 về pool | Unit test (DB demo không có văn bản đang ở pool) |
| K6 sai vai, chưa có việc | Admin gọi `data` / `qa` / `leader`, Data gọi `qa`, QA gọi `data` → `400`; Leader gọi `admin`, Data gọi `leader` → `403`; tài khoản mới → toàn `0` / `null`, không lỗi |
| Top người nhập | an 29, cường 25, bình 17 = tổng `progress-stats/users` mọi cặp |
| Task 133 (DB dev chung, 2026-12-06) | `averagePerDay` = `checkedInPeriod` / 7 với kỳ 7 ngày, kỳ 1 ngày bằng `checkedInPeriod`; `checked` + `notChecked` + `returned` = `total` (160 + 184 + 6 = 350) |

Chạy lại K1, K2 ngày 2026-12-05 sau merge Task 109 / 110 (DB demo được áp thêm `Add_User_Deleted`): số giống hệt bảng trên và SQL. Top người
nhập lúc đó có thêm 2 dòng `userName = null` (người nhập của dự án ZZ Task 111 đã xoá) — lỗi lọc xoá mềm ở nguồn lượt, đã sửa (bẫy ở
[31](31-nang-suat-theo-nguoi.md#code)); sau sửa top về đúng 3 người, `progress-stats/users` 6 cặp cộng lại khớp.

Thời gian (366 ngày, lần 2–3, qua tunnel): Admin ~4,2 s (34 câu SQL), Leader ~4,1 s, Data ~2,6 s, QA ~2,4 s. Câu chậm nhất ~0,3 s; phần lớn là
độ trễ mỗi câu qua tunnel. 2026-12-11 (DB chung, `ZZTEST145` đã xoá) số khác 0 khi đang giữ văn bản: Data `toCheck.total` 5, QA phụ
trách `waiting.total` 1 sau khi Data kiểm 1 văn bản.

Đã kiểm 2026-12-13 (Task 148, DB demo, `aiTokens` của Admin, dòng thử trong `ai.AiUsageLog` đã xoá): thêm 1 dòng hôm nay (vào 1.000, ra 200, 2 lượt) tăng đúng 1.000 / 200 / 1.200 / `calls` 2 / `readCount` 1; kỳ 30 ngày `days[]` đủ 30 phần tử tăng dần, tổng bằng `aiTokens`; hai model thì `models[]` xếp tổng giảm dần, có `providerName`; xoá mềm model vẫn hiện tên; kỳ không có dòng: tổng 0, `days[]` đủ ngày, `models[]` rỗng; Data / QA / Leader gọi `admin` → `403`.

Lưu ý: `wage/paging` tính cả văn bản **bị trả** người giữ đã kiểm sau khi nhận (K2 của [24](24-don-gia-tien-cong.md)), nên số ô tiền công có thể
lớn hơn số ô của văn bản đang Đã kiểm (data.binh 35 so với 30). Không phải lỗi trang chủ.
