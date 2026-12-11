# Vận hành — màn Chi phí (Admin)

> **Phần 41/41** · trước: [40-thu-hoi-token.md](40-thu-hoi-token.md) · mục lục: [README.md](README.md)

Task 112 (2026-12-05). Năm API chỉ đọc cấp số cho màn Chi phí của Admin (thiết kế FE Task 113): tổng chi phí nhân công trên mọi dự án,
xem theo dự án và theo người. Không transaction, không audit, không migration, không mã lỗi mới, không key quyền mới. Tiền **không có luật
thứ hai**: mọi dòng lấy từ đúng hàm dựng dòng của `wage/paging` ([24](24-don-gia-tien-cong.md)), cộng tiền theo cùng luật với trang chủ
Admin ([39](39-trang-chu-theo-vai.md)).

## API

Gốc `api/v1/operation/dashboard/costs`. Cả 5 dùng `Function.Operation.Dashboard.View` + `DashboardDomainService.EnsureRole(…, Admin)`
(Admin / SuperAdmin); Leader / Data / QA không có key nên bị `403` ở tầng quyền.

| Route | Query | Trả |
|---|---|---|
| `GET summary` | — | `actualAmount`, `companyAmount`, `difference`, `totalDocuments`, `checkedDocuments` |
| `GET projects` | `keyword?` (tên dự án), `statuses?` (lặp, 2–5), `pageNumber`, `pageSize` (1–200) | Dòng dự án + `summary` của **toàn bộ** kết quả lọc: tiền, `totalDocuments`, `qaPassedDocuments` |
| `GET projects/{projectId}` | — | Dòng tiền công của dự án + dòng "Không gắn người" + `summary` |
| `GET users` | `role?` (Data / QA), `projectId?`, `keyword?` (tài khoản / họ tên), `pageNumber`, `pageSize` | Một dòng mỗi (người, vai) + `summary` |
| `GET users/{userId}` | `role` (bắt buộc) | Một dòng mỗi (dự án, loại văn bản) của người đó ở vai đó + `summary` |

Lỗi đầu vào `400`: `pageSize` ngoài 1–200, `statuses` có giá trị lạ, `role` khác Data / QA hoặc thiếu ở chi tiết người. Dự án không có → `303`
(cả `projects/{id}` và `users?projectId=`). User không có → `103`. Kiểm vai Admin chạy **trước** kiểm đầu vào.

## Luật tiền

- Dự án tính tiền: `DOING` / `ACCEPTING` / `DONE` (`DashboardConst.COST_PROJECT_STATUSES`, trang chủ Admin dùng chung hằng này).
  Dự án `EXPIRED` vẫn liệt kê, vẫn đếm văn bản, nhưng mọi ô tiền `null` và **không cộng** vào tổng nào.
- Cộng: `DashboardDomainService.SumCost`. `actualAmount` = tổng thực nhận các dòng tính tiền; `companyAmount` = tổng các dòng **có giá công ty**,
  `null` khi không dòng nào có; `difference` = Σ(giá công ty − thực nhận) **chỉ trên dòng có giá công ty** (null theo). Tổng `users.summary`
  cộng `difference` từng người nên cùng luật.
- Dòng chưa đặt giá công ty: `companyAmount = null` ở bảng chi tiết (như `wage/paging`), không góp vào giá công ty lẫn chênh lệch. Bộ lọc
  chỉ Hết hạn → tổng `actualAmount = 0`, `companyAmount = null`.
- Vì sao chênh lệch không lấy tổng công ty − tổng thực nhận: thực nhận đặt được khi chưa có giá công ty ([24](24-don-gia-tien-cong.md) K6).
  Ví dụ A (công ty 300, thực nhận 250) và B (chỉ thực nhận 200): đúng là +50, công thức cũ ra 300 − 450 = −150.
- Thành viên đã gỡ còn khối lượng vẫn có dòng và có tiền ở cả hai góc nhìn (như `wage/paging`). Người đã xoá mềm (Task 110) vẫn hiện tên.

Lưu ý: bốn tổng `summary`, `projects.summary` (không lọc), `users.summary` (không lọc) và `money` của trang chủ Admin luôn bằng nhau (K2).

## Theo dự án

| Trường | Nghĩa |
|---|---|
| `dataMembers` / `qaMembers` | Số người khác nhau có dòng thành viên vai đó, **chưa gỡ** và đang bật |
| `totalDocuments` / `checkedDocuments` | Văn bản chưa xoá / Đã kiểm của dự án |
| `checkedPercent` | `checkedDocuments / totalDocuments × 100`, làm tròn 2 số; 0 khi chưa có văn bản |
| `qaPassedDocuments` | Đã kiểm + QA đạt; `null` khi dự án không bật QA |
| `summary.totalDocuments` / `summary.qaPassedDocuments` | Cộng mọi dự án khớp lọc (không theo trang); QA đạt chỉ cộng dự án bật QA, `null` khi không dự án nào bật |

Sắp: `endedAt` tăng dần, dự án không có ngày kết thúc xuống cuối, trùng thì theo tên. Phân trang sau khi sắp, tổng không đổi theo trang.

Chi tiết dự án sắp theo loại văn bản → vai → họ tên. `documentCount` của QA = số văn bản đã chấm (`reviewDocumentCount`). Cuối danh sách là
các dòng **Không gắn người** (`userId = null`), mỗi loại văn bản một dòng: văn bản Đã kiểm không có người giữ Data (Admin kiểm hộ), khối lượng
đếm theo cùng luật ô tính tiền (dữ liệu khác rỗng ở trường `IsChargeable` của dự án), tiền `null`. Dự án Hết hạn: mọi ô tiền và `summary` null.

## Theo người

| Trường | Nghĩa |
|---|---|
| `projectCount` | Số dự án người đó còn dòng thành viên **chưa gỡ** ở vai đó (người đã gỡ khỏi mọi dự án → 0 nhưng vẫn có tiền) |
| `heldDocuments` | Văn bản người đó đang giữ ở vai đó (dòng `SubmissionUser`). QA tính cả văn bản đã chấm |
| `doneCount` | Data: số văn bản đã kiểm được tính tiền; QA: số **văn bản** đã chấm (`reviewDocumentCount`, như `documentCount` QA ở chi tiết dự án). Số lượt chấm nằm ở `quantity` của chi tiết người |
| `notDoneDocuments` | Data: đang giữ mà chưa Đã kiểm; QA: đang giữ, Đã kiểm, chưa chấm |

- Chỉ Data / QA, không có Leader (Leader không có dòng tiền công). Lọc `projectId` thì mọi số chỉ trong dự án đó.
- Sắp `actualAmount` giảm dần rồi tài khoản. `summary`: cộng các dòng sau lọc; giá công ty null khi không dòng nào có.
- Chi tiết người: sắp tên dự án → tên loại văn bản; dự án Hết hạn còn dòng nhưng tiền null; `summary` cộng giữ / đã làm / khối lượng và tiền.

## Code

| Chỗ | Việc |
|---|---|
| `DashboardCostService` (applications) | 5 API; mọi dòng tiền qua `IWageService.FindRows` |
| `WageService.FindRows` | Hàm dựng dòng tiền công tách khỏi `BuildWageRowsAsync`, `wage/paging` + Excel + màn Chi phí dùng chung |
| `DashboardCostQuery` (infrastructure.data) | Dự án + số văn bản, văn bản Không gắn người, số đang giữ theo (người, vai, dự án, loại) |
| `DashboardDomainService` | `IsCostCounted`, `SumCost`, `ResolveCostStatuses`, `EnsureCostRole`, `EnsureCostPageSize` (có unit test) |

Không N+1 theo văn bản: mỗi dự án một lượt `FindRows` (khối lượng đọc cache 60 giây `wage:{projectId}`), số văn bản / đang giữ là query gom nhóm.

Lưu ý: cộng ở bộ nhớ sau khi lấy dòng của **mọi** dự án khớp lọc rồi mới phân trang, vì tổng phải là của toàn bộ kết quả lọc và sắp theo người
cần tiền của mọi dự án. Số dự án tăng lớn thì cần bảng tổng hợp; với quy mô đồ án là đủ.

Bẫy: cache 60 giây khiến kiểm văn bản xong có thể chưa thấy tiền đổi ngay (như `wage/paging`); đổi giá thì thấy ngay.

## Đã kiểm thực tế (SO_HOA_DEMO, 2026-12-05)

BE trỏ `SO_HOA_DEMO`; dữ liệu ZZ tạm tạo qua API rồi xoá qua API. Dự án ZZ có QA, 3 hộp × 3 văn bản, 2 trường tính tiền: d1 (100 / 150)
kiểm 2 văn bản hộp H1 rồi bị gỡ; d2 chưa có giá, kiểm 1 văn bản H2; q1 (200 / 300) phụ trách H1 + H2, chấm Đạt 1; H3 không giao, Admin kiểm hộ 1.

| Ca | Kết quả |
|---|---|
| K1 | 7 dự án: số dòng có người = `wage/paging`, tổng thực nhận / công ty khớp; dòng Không gắn người khớp SQL độc lập |
| K2 | `summary` = `projects` = `users` = trang chủ Admin = 98.750 / 119.800 |
| K3 | Dự án 5 (Hết hạn) có trong danh sách, tiền null; tổng = cộng 6 dự án còn lại; lọc chỉ Hết hạn → 0 / null |
| K4 | d1 đã gỡ: chi tiết dự án 400 / 600, theo người 400 / 600, `projectCount` 0, giữ 2, chưa xong 0 |
| K5 | Leader / Data / QA gọi cả 5 API → `403` |
| Số văn bản | `summary` 71 / 106 và từng dự án (tổng, đã kiểm, QA đạt) khớp SQL; đang giữ / chưa xong mọi (người, vai) khớp SQL |
| Khác | d2 không giá: dòng 0 / 0, theo người giá công ty null; q1 giữ 3 (gồm 1 đã chấm); lọc role / keyword / tên dự án / phân trang; 400 / 303 / 103 |
| Xoá mềm d2 | Dòng còn tên, đã gỡ, còn khối lượng; chi tiết người vẫn mở |

Thời gian (3 lượt sau một lượt làm nóng, qua tunnel tới DB): `summary` ~1,3 s, `projects` ~1,7 s, `projects/1` ~0,9–3 s, `users` ~1,7–4 s,
`users/{id}` ~2 s; cùng lúc trang chủ Admin ~3,9 s. Phần lớn là độ trễ mạng của mỗi query qua tunnel.

> **Tiếp:** [README.md](README.md) — mục lục nghiệp vụ.
