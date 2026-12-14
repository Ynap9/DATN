# Chia nhiều người một lượt (Task 84A)

> Cập nhật 2026-12-02. Mở rộng [23-chia-phieu.md](23-chia-phieu.md): chia văn bản **chưa giao** của một cặp (dự án, loại văn bản)
> cho tối đa 50 người cùng lúc, cho cả Data và QA. Dùng khi cặp không có hộp / hồ sơ (cả cặp chỉ 1 nút) hoặc Leader cần chia nhanh
> cho cả nhóm. Không đổi schema, không thêm key quyền, API giao một người giữ nguyên. Màn FE là Task 84.

## Văn bản đem chia

| Vai trò | Lấy | Bỏ |
|---|---|---|
| Data | Văn bản chưa có người giữ Data (gồm văn bản về pool, như `BuildDataPlan`) | Văn bản đã có người giữ; văn bản đã xong (có QA: QA đạt, không QA: đã kiểm, Task 111) — preview cảnh báo "{n} văn bản đã xong, không giao" |
| QA | `CHECKED` + `QA_NOT_REVIEWED` + chưa có người giữ QA | Văn bản nằm trong nút đã có phụ trách QA `ACTIVE` (để người phụ trách nhận) |

- Thứ tự: Hộp → Hồ sơ (`CompareNatural`) → Id. Không đụng phiếu / phụ trách / người giữ sẵn có.
- `inPoolDocuments` (chỉ Data) = văn bản đem chia đang `RETURNED`.
- `canUseBox` / `canUseProfile` xét **cả cặp**: không văn bản nào có hộp (hồ sơ) thì `false`, gửi `BOX` (`PROFILE`) trả `400`.

## Đơn vị và cách chia

Đơn vị: `DOCUMENT` từng văn bản; `BOX` gom theo hộp; `PROFILE` gom theo (hộp, hồ sơ). Văn bản không có hộp là **một nhóm riêng** ở
cả `BOX` và `PROFILE`. Gom không phân biệt hoa thường (`ToNodeKey`).

| Cách | Luật |
|---|---|
| `EVEN` | Mốc cộng dồn của người thứ i = phần chia đều theo **số văn bản** (người đầu nhận phần dư); lấy thêm đơn vị khi tổng sau khi lấy gần mốc hơn tổng trước khi lấy; người cuối nhận hết phần còn lại. Mỗi người một khoảng liền nhau |
| `SEQUENTIAL` | Lấp từng người tới trần rồi sang người sau; đơn vị không vừa phần trần còn lại thì sang người sau; hết người thì phần còn lại để chưa giao |
| `ROUND_ROBIN` | Đơn vị thứ i cho người thứ `i mod k` |
| `MANUAL` | Mỗi người gửi `quantity` = số **đơn vị** (bắt buộc, ≥ 0), lấy liền nhau theo thứ tự người; tổng > số đơn vị → `400` |

- Phần không ai nhận là "chưa giao" (`unassignedDocuments`), vẫn cho giao phần còn lại.
- Trần: Data 10.000 văn bản mới / người (`DATA_TICKET_MAX_DOCUMENTS`, chung cho chia một người, chia nhiều người, chuyển phiếu); QA dùng 5000 làm trần của `SEQUENTIAL` nhưng không chặn lưu.
- Data vượt trần (EVEN / MANUAL / ROUND_ROBIN, hoặc một đơn vị một mình > 10.000 ở SEQUENTIAL / BY_PROGRESS) → người đó `overLimit`, `canSave = false`,
  `blockReasons` có câu `825`; gọi `bulk` vẫn trả `825`. Thực tế một hộp nhiều hồ sơ, chia theo hồ sơ nên hiếm gặp.

## Theo tiến độ (BY_PROGRESS)

Task 149. Cách chia thứ năm, đứng **đầu** `BULK_MODES`, chia theo tốc độ và khối lượng đang ôm của từng người để cả nhóm xong gần cùng lúc
(thuật toán LPT, báo cáo đã duyệt: [báo cáo thuật toán](https://claude.ai/artifact/3B2KHPMfT9ph4zyaQCq9hw), mục "Luật chọn người" /
"Chạy từng bước"). Không thêm API, route, mã lỗi, bảng; 4 cách cũ giữ nguyên kết quả.

- **Chỉ vai Data**: role QA + `BY_PROGRESS` → `400` câu `BY_PROGRESS_DATA_ONLY_MESSAGE` ("Cách chia Theo tiến độ chỉ dùng cho Nhập liệu"),
  kiểm trong `PlanBulkAsync` sau `EnsureAssigneeAsync`, không đổi mã lỗi cũ.
- **Năng suất** = số văn bản kiểm **lần đầu** (`SubmissionLog.OldStatus = NOT_CHECKED`; sửa văn bản bị trả / tái kiểm không tính) mỗi **ngày lịch**,
  cộng **mọi dự án** của người đó. Nhập liệu không có ngày nghỉ: ngày không có lượt kiểm là 0. Cửa sổ 14 ngày (`PRODUCTIVITY_WINDOW_DAYS`)
  tới **hết hôm qua**, chuỗi tính từ ngày đầu có ghi nhận. Trung bình trượt mũ EWMA: `S = 0,3 × (số văn bản hôm đó) + 0,7 × S hôm trước`,
  `S` ngày đầu = số văn bản ngày đầu. α = 0,3 là giá trị ban đầu, chỉnh hằng `PRODUCTIVITY_EWMA_ALPHA` nếu đo lại thấy lệch.
- **Ba tầng nguồn năng suất** (`ResolveSpeeds`): `SELF` (chuỗi ≥ 3 ngày, `PRODUCTIVITY_MIN_DAYS`, EWMA của chính người đó) → `GROUP_MEDIAN`
  (trung vị `SELF` của những người cùng được chia lượt này) → `NONE` (cả nhóm chưa ai có: mọi người 1 văn bản / ngày,
  `PRODUCTIVITY_UNKNOWN_DOCUMENTS_PER_DAY`, chỉ để so sánh, màn hình không hiện số).
- **Tồn** = số văn bản Data người đó đang giữ lúc **0 giờ hôm nay** ở mọi dự án (nhận trước 0 giờ và còn chưa kiểm, cộng văn bản như vậy mà họ
  mới kiểm trong hôm nay); tồn (ngày) = tồn / năng suất của chính người đó.
- **Công thức**: `Finish(người) = tồn(ngày) + (đã nhận + đơn vị đang xét) / năng suất`.
- **Luật chọn người** (nhánh `BULK_MODE_BY_PROGRESS` trong `BuildBulkPlan`, mỗi đơn vị theo thứ tự):
  1. Xếp đơn vị theo số văn bản **giảm dần** (LPT, sắp ổn định: bằng nhau giữ thứ tự Hộp → Hồ sơ → Id của pool, không xáo ngẫu nhiên).
  2. Trần: chỉ xét người nhận thêm vẫn ≤ trần. Không ai: đơn vị một mình > trần thì giao người **chưa nhận gì** (để báo `overLimit` như Tuần tự),
     không có người như vậy hoặc đơn vị ≤ trần thì để chưa giao.
  3. Tránh người cũ: văn bản về pool (`RETURNED`) không giao người từng kiểm nó (`SubmissionLog`), trừ khi không còn ai.
  4. Nhóm "gần bằng" = chênh `Finish` so với người sớm nhất ≤ ε = 0,2 ngày (`BY_PROGRESS_SAME_BOX_EPSILON_DAYS`); trong nhóm ưu tiên người đã
     nhận đơn vị khác cùng hộp (so bằng `ToMatchKey`, văn bản không hộp không áp luật này); không ai thì lấy người xong sớm nhất;
     bằng nhau tuyệt đối lấy người đứng trước trong danh sách gửi lên (tất định, token khớp).
- **Xem trước** (`AssignmentService.PreviewBulk`) thêm 3 trường vào `persons[]`: `documentsPerDay` (làm tròn 1 số lẻ), `speedSource`
  (`SELF` / `GROUP_MEDIAN` / `NONE`), `expectedFinishDays` (= tồn ngày + số văn bản / năng suất, làm tròn 1 số lẻ). `documentsPerDay` và
  `expectedFinishDays` là `null` khi `NONE`; cả 3 trường `null` ở 4 cách cũ. Câu hiển thị do FE dịch.
- **Cảnh báo không chặn** `BY_PROGRESS_ESTIMATED_WARNING_FORMAT`: "{n} người đang dùng năng suất ước lượng, nên giao đợt nhỏ rồi chia tiếp sau vài ngày."
  khi có người `GROUP_MEDIAN` / `NONE` (`ESTIMATED_SPEED_SOURCES`).
- **Đầu vào chốt theo ngày**: năng suất tới hết hôm qua, tồn lúc 0 giờ, nên lúc lưu tính lại ra đúng phương án đã xem trước. Chấp nhận gần đúng:
  QA trả / Leader thu hồi trong ngày làm tồn đổi → `bulk` gặp `827` "bấm Xem trước lại" như hiện nay.
- Mã: hàm thuần `AssignmentDomainService.ResolveSpeeds` và `BuildBulkPlan` (thêm 2 tham số tuỳ chọn `speeds`, `previousHolderKeys`); `PlanBulkAsync`
  nạp dữ liệu qua `IAssignmentRepository.GetProductivityDays` (log kiểm lần đầu theo ngày) và `GetDataBacklogs` (tồn lúc 0 giờ), cùng
  `GetSubmissionCheckersAsync` cho luật tránh người cũ.

## Tránh QA chấm bài mình (331)

Xét **từng văn bản** sau khi chia đơn vị: văn bản người được chia đang giữ Data hoặc từng kiểm (`SubmissionLog`) thì sang người
kế tiếp (vòng theo thứ tự người) đủ điều kiện; không ai nhận được → chưa giao, đếm `skippedSameAsEntry` + cảnh báo
"{n} văn bản do chính những người này từng nhập nên chưa giao được.". Hồ sơ có thể bị tách cho 2 người; `MANUAL` không tính văn bản
chuyển đi vào `quantity`.

## Người nhận và chặn

Kiểm theo thứ tự: quyền + dự án không `DONE` / `EXPIRED` (`805` / `818`, riêng `summary` không chặn dự án đóng) → `unit` / `mode` lạ,
0 hoặc > 50 người, trùng người (`400`) → role, dự án không QA mà role QA (`345`) → đơn vị không dùng được (`400`) → từng người qua
`EnsureAssigneeAsync` (`811`). Dự án chấm mẫu, Role QA → `359` (chặn cả preview). Không ai nhận được
văn bản nào → `824`.

## Lưu

- **Data**: mỗi người có văn bản một `AssignmentTicket` **mới** (`MODE_MANUAL`), items = các nút (hộp, hồ sơ) có văn bản của người đó
  (bỏ trùng; 2 người chung một hồ sơ thì cả 2 phiếu có item đó — phiếu Data đếm theo `SubmissionUser.TicketId` nên không lẫn).
  Phiếu `ACTIVE` sẵn có giữ nguyên; preview trả `existingActiveTicketId` (phiếu mới nhất) để FE cảnh báo.
- **QA**: không tạo phụ trách nút; thêm dòng giữ QA vào đợt đang mở (`FindOpenQaBatchAsync`) tới 5000 rồi mở đợt `FULL` mới.
  Preview trả `qaBatchLabel` "Đợt #{id} đang mở" / "Đợt mới".
- Một audit `ACTION_ASSIGNMENT_CREATE` / người ("Chia nhiều người: ..."), một transaction cho cả lượt, dòng giữ ghi một lần `BulkInsert`.
- Chống lệch: `bulk` khoá cặp (`LockPairAsync`) rồi tính lại phương án; `previewToken` = SHA-256 (hex) của chuỗi
  `userId:id,id,...;` theo thứ tự người, id tăng dần. Khác mã gửi lên (kể cả thiếu mã) → `827` "Dữ liệu chia phiếu vừa thay đổi,
  bấm Xem trước lại", không ghi gì. Không lưu gì phía máy chủ.
- Sau `transaction.CommitAsync()` trong `AssignmentService.AssignBulk` phát `TICKET_ASSIGNED` ([37](37-thong-bao.md)) cho từng người được
  chia, nhóm dòng giữ theo người nên mỗi người một tin với số văn bản của chính họ; người bấm không nhận.

## API — `api/v1/operation/project/{projectId}/document-type/{documentTypeId}/...`, quyền `Assignment.Manage`

| Method | Route | Việc |
|---|---|---|
| GET | `assignment/bulk/summary?role=` | `availableDocuments`, `availableBoxes`, `availableProfiles`, `inPoolDocuments`, `canUseBox`, `canUseProfile` |
| POST | `assignment/bulk/preview` | Như summary + `persons[]`, `unassignedDocuments`, `skippedSameAsEntry`, `canSave`, `blockReasons`, `warnings`, `previewToken` |
| POST | `assignment/bulk` | Giao; trả `assignedDocuments`, `unassignedDocuments`, `assignmentTicketIds`, `qaTicketIds`, `persons[]` |

Body preview / bulk: `{ role, unit, mode, assignees: [{ userId, quantity? }], previewToken? }` (`previewToken` chỉ dùng ở `bulk`).
`persons[]` của preview: `userId, fullName, documents, boxes, profiles, units, rangeLabel, existingActiveTicketId?, qaBatchLabel?, overLimit, documentsPerDay?, speedSource?, expectedFinishDays?` (3 trường cuối chỉ có ở `BY_PROGRESS`).
`rangeLabel`: `DOCUMENT` "#đầu – #cuối" theo vị trí trong thứ tự trên (1-based); `BOX` / `PROFILE` "H01 › HS-01 – H20 › HS-07"
(văn bản đầu / cuối của người đó; không hộp hiện "(Không hộp)"). Người không nhận gì có `rangeLabel` null.

Lưu ý: Văn bản QA bị chuyển do 331 làm khoảng của người nhận không còn liền nhau; `rangeLabel` lấy văn bản đầu và cuối nên chỉ là gợi ý.

Lưu ý: Ngoài phạm vi: chia lại văn bản đã có người giữ, chấm mẫu (Task 124 / 125), tự đưa văn bản kiểm sau vào QA khi không có phụ trách nút
(Leader chia lại khi cần).

## Đã kiểm thực tế — 2026-12-02

- Hàm thuần `BuildBulkPlan` (console tạm, 20/20): EVEN 1480 / 3 = 494 / 493 / 493 khoảng liền nhau; PROFILE MANUAL vượt trần;
  SEQUENTIAL 2300 = 1000 / 1000 / 300; hồ sơ không vừa sang người sau; QA 331 ROUND_ROBIN; nhóm không hộp; mã xem trước ổn định.
- BE thật trên LocalDB riêng `ZZTEST84` (đã drop), 32/32: summary 1480 / 74 / 148; cặp không hộp `canUseBox` false, BOX `400`;
  MANUAL 110 / 30 hồ sơ = 1100 / 300 `overLimit`, bulk `825`; xem trước rồi giao chen một hồ sơ → `827`, không ghi; giao EVEN 1470 →
  3 phiếu 490, phiếu cũ của người có sẵn giữ 5 văn bản, items 49 hồ sơ, 3 audit; SEQUENTIAL ghi 2000, còn 300; trùng người / unit lạ
  `400`, QA nhận phiếu Data `811`, Hết hạn `818`, Leader chọn người của Leader khác `821` (luật cũ, nay được); QA bỏ 10 văn bản trong nút có phụ trách,
  4 văn bản cả 2 QA từng kiểm để chưa giao + cảnh báo, không tạo phụ trách nút, lượt sau vào đúng "Đợt #id đang mở".

> **Tiếp:** [README.md](README.md) — mục lục nghiệp vụ.
