# Đơn giá và thống kê tiền công (Operation)

> **Phần 24/27** · trước: [23-chia-phieu.md](23-chia-phieu.md) · mục lục: [README.md](README.md)

Task 12, chốt 2026-11-12. Đơn giá nằm trên dòng thành viên `ProjectMember` (`CompanyPrice`, `ActualPrice`), sửa đè, không lịch sử.
Thống kê khối lượng và tiền theo người trên một màn. Thay bảng `ProjectPriceDefault` và `ProjectMemberPrice` (đã xoá trong migration
`Update_ProjectMember_Price`).

**Vì sao:** Admin thoả thuận đơn giá với Leader (giá công ty); Leader thoả thuận với nhân viên (giá thực nhận). Phần chênh là hoa hồng
Leader, tính ngoài hệ thống, Leader không có lương trong hệ thống. Kiểm xong một văn bản là cộng tiền nhập liệu; QA chấm một lượt là cộng
tiền QA.

## Các case đã chốt

| # | Case | Chốt |
|---|---|---|
| 12.1 | Giá lưu ở đâu | 2 cột trên `ProjectMember`: `CompanyPrice`, `ActualPrice`. Sửa đè, không lịch sử |
| 12.2 | Giá áp cho ngày nào | Giá mới nhất áp cho mọi khối lượng, kể cả phần đã làm trước khi đổi giá |
| 12.3 | Ai đặt giá | Admin đặt cả hai. Leader của cặp sửa `ActualPrice` của mọi Data / QA của cặp |
| 12.4 | Giá mặc định theo vai trò | Không có. Xoá `ProjectPriceDefault`, `ProjectMemberPrice` |
| 12.5 | Chưa đặt giá | Vẫn giao việc, vẫn làm. Tiền = 0, cờ `isPriceMissing`. Đặt giá sau thì tính cho phần đã làm |
| 12.6 | Leader | Không có giá, không có tiền trong hệ thống |
| 12.7 | Tiền nhập liệu (Data) | Số trường **tính tiền** có dữ liệu của văn bản × giá (Task 12B; paging / tiến trình của tôi cùng luật từ Task 30). Cộng khi văn bản được kiểm xong |
| 12.8 | QA trả, nhân viên sửa lại | Không cộng lần hai: một văn bản tính một lần cho người giữ |
| 12.9 | Văn bản về pool (trả lần 3) | Trừ tiền văn bản của người giữ cũ. Người mới kiểm xong thì người mới được |
| 12.10 | Admin / Leader kiểm hộ | Tiền tính cho nhân viên đang giữ văn bản |
| 12.11 | Tiền QA | Mỗi lượt chấm (Đạt và Không đạt) × giá; lượt Admin chấm Đạt lại văn bản đang Đạt (Đạt → Đạt) không tính (Task 68) |
| 12.12 | Dự án không QA (Task 28) | Không có tiền QA |
| 12.13 | Kỳ thanh toán | Theo dự án. Số liệu tính lại theo trạng thái hiện tại tới khi chốt |
| 12.14 | Doanh thu, quỹ KPI | Không làm trong task này |
| 12.15 | Cách tính | Query trực tiếp + cache khối lượng. Không bảng tính sẵn, không job |
| 12.16 | Màn thống kê | Một màn theo người: khối lượng, đơn giá, thành tiền. Phạm vi xem ở dưới |

## Quyết định kỹ thuật

- **K1.** "Trường có dữ liệu" = dòng `SubmissionData` chưa xoá, `Data` sau trim khác rỗng, có dòng cấu hình của cặp (`ProjectDocumentTypeDocumentField`)
  chưa xoá với `IsChargeable = true` (Task 12B; cờ theo dự án từ Task 109). Dự án đang mở (`DOING` / `EXPIRED`) đổi cờ / xoá trường theo trường nên tiền khối lượng
  đã làm đổi theo; dự án `ACCEPTING` / `DONE` giữ dòng và cờ lúc chốt (trường đã xoá vẫn tính) tới khi mở lại nghiệm thu ([22](22-nghiem-thu-du-an.md)). Văn bản đã xoá không tính.
  Cùng luật: `WageQuery.FindQuantities`, `ProjectQuery` (số ô biên bản, số ô của tôi), `SubmissionQuery` (summary, năng suất, thống kê trường QA, chi tiết); màn Loại văn bản
  đọc cờ của `DocumentField`. Trường đã xoá còn dòng thì vẫn đủ tên + giá trị ở danh sách, chi tiết, xuất Excel / Sheet, tin văn bản bị trả.
  Bẫy: `IgnoreQueryFilters()` áp cho **cả** truy vấn; đọc trường đã xoá phải lấy `Id` từ dòng cấu hình rồi đọc `DocumentField` ở truy vấn riêng
  (`SubmissionQuery.FindPairFieldsAsync`), đừng gộp vào truy vấn có dòng cấu hình (sẽ lấy cả dòng đã xoá mềm).
- **K2.** Văn bản "kiểm xong bởi lượt giữ hiện tại" = có dòng `SubmissionUser` Data của người đó **và** ít nhất một `SubmissionLog`
  (bất kỳ ai kiểm) có `CreatedDate` ≥ `CreatedDate` của dòng giữ. Về pool (dòng bị xoá) → tự trừ. Nhận lại từ pool mà người mới chưa
  kiểm → chưa tính.
- **K3.** Đơn vị: Data = 1 trường tính tiền theo dòng cấu hình (K1) có dữ liệu; QA = 1 lượt chấm (1 dòng `SubmissionQaLog` chưa xoá, trừ dòng có `OldStatusQa` và `NewStatusQa` đều là Đạt), **kể cả** lượt tự đạt theo mẫu (`IsAutoPassed`, tính cho QA của phiếu, [18](18-qa-cham-mau.md#r5-chấm-mẫu-và-chốt-phiếu)).
- **K4.** Dự án `DONE` / `EXPIRED`: không sửa giá nữa, kể cả Admin (`818`). Số tiền đứng yên. Chốt kỳ là việc riêng, không thuộc task này.
- **K5.** Cache `IMemoryCache` chỉ cho khối lượng, theo dự án, 60 giây. Tiền = khối lượng × giá đọc mới mỗi lần.
- **K6.** Hai giá đặt độc lập, giá nào trước cũng được; `CompanyPrice` đặt sau phải ≥ `ActualPrice` đang có (`808`). Thiếu giá công ty thì
  thành tiền công ty là `null` (không phải 0), chênh lệch chỉ tính dòng đủ hai giá; `isPriceMissing` chỉ xét thiếu thực nhận.
- **K7.** Sửa giá nhận danh sách 1–500 thành viên; lỗi một dòng → cả request lỗi, không dòng nào lưu.
- **K8.** Thành viên đã gỡ (kể cả tự gỡ khi xoá tài khoản, tên vẫn ra vì tài khoản xoá mềm, [21](21-thanh-vien-du-an.md#tự-gỡ-khi-xoá-người-dùng--đổi-vai-trò)) nhưng còn văn bản đã kiểm đang giữ vẫn có dòng (`isRemoved = true`) và được tính tiền theo giá trên dòng
  đó. Người chấm QA không phải thành viên Role QA của cặp (Admin) → không có dòng, không tiền. Mỗi (loại văn bản, người, vai trò) chỉ
  một dòng (Task 12B): có dòng chưa gỡ thì lấy dòng đó, gỡ hẳn thì lấy dòng đã gỡ `Id` lớn nhất — gỡ rồi thêm lại không nhân đôi tiền.
  Thêm lại cùng vai trò thì dòng mới chép `CompanyPrice` / `ActualPrice` từ dòng đã gỡ mới nhất; giá gửi kèm khi thêm đè giá chép ([21](21-thanh-vien-du-an.md)).

## Luật sửa giá — `PUT member/price`

Kiểm theo thứ tự, mỗi dòng:

| # | Luật | Sai → mã |
|---|---|---|
| 1 | `memberId` không trùng trong `items` | `400` |
| 2 | Thành viên thuộc dự án, chưa gỡ | `806` |
| 3 | Người gọi quản lý được cặp (`EnsureCanManageAsync`, `requireOpenProject = true`) | `805` / `818` |
| 4 | Thành viên không phải Role Leader | `400` "Leader không có đơn giá" |
| 5 | Leader: thành viên là Data / QA của cặp (luật 4 đã chặn Leader) | `821` |
| 6 | Leader không gửi `companyPrice` | `809` |
| 7 | Giá sau khi áp: giá nào có thì `0 ≤ giá ≤ 100.000.000`; `actual ≤ company` chỉ khi có cả hai (K6). Ví dụ company 300 thì Leader đặt actual 500 → lỗi; actual 300 thì Admin đặt company 200 → lỗi | `808` |

Dòng không đổi gì → bỏ qua, không tính vào `updatedCount`. Lưu một lần (một transaction), một audit `ACTION_MEMBER_PRICE_UPDATE` cho cả
request, `oldData` / `newData` là danh sách `{ MemberId, UserId, CompanyPrice, ActualPrice }` của các dòng đổi.

## Phạm vi xem

| Người gọi | Dòng thấy | Giá công ty, tiền công ty |
|---|---|---|
| Admin / SuperAdmin | Mọi thành viên Data / QA | Có |
| Leader đang hoạt động của cặp | Mọi thành viên Data / QA của cặp | Có |
| Còn lại (kể cả Leader ở cặp mình là Data / QA) | Chỉ dòng của chính mình | `null` |

Phạm vi xét theo từng cặp (dự án, loại văn bản): một người có thể là Leader ở cặp này và nhân viên ở cặp khác.

## Công thức

- **Data** (theo loại văn bản, người): `documentCount` = số văn bản đã kiểm xong đang giữ (K2); `quantity` = `fieldCount` = tổng trường
  tính tiền có dữ liệu của các văn bản đó (K1); đổi cờ ở dự án đang mở thì khối lượng đổi theo sau tối đa 60 giây cache — cùng luật `filledFieldCount`
  ở [25](25-xoa-du-an-danh-sach-cap.md).
- **QA** (theo loại văn bản, người): `reviewCount` = số lượt chấm (bỏ lượt Đạt → Đạt); `reviewDocumentCount` = số văn bản khác nhau đã chấm; `passedCount`, `failedCount`; `quantity` = `reviewCount` (K3).
- `actualAmount` = `quantity` × `ActualPrice` (null coi là 0); `companyAmount` = `quantity` × `CompanyPrice`, `null` với người không thấy
  giá công ty hoặc khi chưa có `CompanyPrice`. Khối lượng + thành tiền một dòng ở `WageDomainService.CalculateLine`, trang chủ ([39](39-trang-chu-theo-vai.md)) dùng chung.
- Thành viên chưa làm gì vẫn có dòng với `quantity` 0. Thành viên đã gỡ mà `quantity` 0 thì bỏ.
- Tổng (`summary`): tổng `quantity` theo vai trò, tổng `actualAmount`, tổng `companyAmount` (`null` nếu người gọi không thấy giá công ty).
  Tổng tính trên **toàn bộ dòng trong phạm vi**, không theo trang.
- Sắp: loại văn bản, vai trò, họ tên.

## API

Gốc `api/v1/operation/project/{projectId}`.

| Method | Route | Quyền | Việc |
|---|---|---|---|
| PUT | `member/price` | `Function.Operation.Price.ManageActual` | Body `{ items: [{ memberId, companyPrice?, actualPrice? }] }`, trả `{ updatedCount, members[] }` |
| GET | `wage/paging` | `Function.Operation.Wage.View` | Query `documentTypeId?`, `role?` (Data / QA), `keyword?`, `pageNumber`, `pageSize` (1–200). Trả dòng + `summary` |
| GET | `wage/export-excel` | `Function.Operation.Wage.View` + **chỉ Admin / SuperAdmin** | Query `documentTypeId?`, `role?`, `keyword?` (cùng luật với paging, không phân trang). Trả file `TienCong_<dự án>_<yyyyMMddHHmm>.xlsx`, sheet "Tiền công" |

`wage/export-excel`: kiểm Admin trước mọi luật khác (không phải Admin → `400` "Chỉ Admin được xuất Excel tiền công", trả `ApiResponse`, không trả file).
Nội dung là các dòng của `wage/paging` của Admin, không phân trang, kể cả thành viên đã gỡ còn khối lượng. Cột: STT, Loại văn bản, Tài khoản,
Họ tên, Vai trò, Trạng thái (`Đã gỡ` ưu tiên, rồi `Đang tắt`, còn lại `Đang làm`), Số văn bản (Data: `documentCount`; QA: `reviewDocumentCount`),
Khối lượng, Lượt đạt / không đạt (chỉ QA), Đơn giá và Thành tiền thực nhận / công ty; đơn giá chưa đặt để trống. Dòng cuối "Tổng": khối lượng
Data / QA (chữ, khác đơn vị), thành tiền theo `summary`; không có dòng thì Tổng = 0. Cột số (`PriceConst.WAGE_EXCEL_NUMBER_COLUMNS`) ghi ô số,
SUM được, hiện `#,##0` hoặc đủ lẻ `#,##0.##`, ô trống để trống ([ExcelExternal](../architecture/05-infrastructure-external.md)).

Quyền `Price.ManageCompany` là key trong cây quyền để gán menu; API `member/price` không kiểm riêng nó, luật Admin nằm trong service
(`809`).

`Wage.View` mặc định có ở Admin, Leader, Data, QA, đều do seeder cấp (Admin mọi key; ba vai trò kia từ Task 57A, [03](03-vai-tro-mac-dinh.md#quyền-do-seeder-cấp-task-57a)).

## Mã lỗi
Không thêm mã mới. Dùng `808`, `809`, `806`, `805`, `818`, `821` (chỉ khi chạm dòng Leader), `303`, `312`, `400` cho lỗi đầu vào. Đã bỏ `810`, `822`.

## Lưu ý: Cache 60 giây

`IMemoryCache` khoá `wage:{projectId}`, 60 giây (`PriceConst.WAGE_CACHE_SECONDS`). Chỉ cache khối lượng; tiền và phạm vi xem tính lại
mỗi lần gọi, nên đổi giá thấy ngay. Kiểm văn bản hay chấm QA mới có thể trễ tới 60 giây.

Bẫy khi test: cache không biết dữ liệu test đã bị xoá. Chạy lại test trong vòng 60 giây sau lần trước có thể thấy khối lượng cũ của
dự án đó. Đợi quá 60 giây rồi chạy lại.

## Đã kiểm thực tế

Dự án tạm `115`: một Leader, ba thành viên (hai Data, một QA), hồ sơ test chèn bằng SQL, cấp tạm quyền `Wage.View` cho Leader / Data / QA. Xoá sạch sau test.

Ngày 2026-11-13 (Task 30, `ZZTEST30` đã dọn): loại văn bản 4 trường, 3 trường tính tiền, Data kiểm 4 văn bản → `quantity` 16 → **12**;
tắt `IsChargeable` thêm 1 trường, đợi hết cache 60 giây → 8.

Ngày 2026-11-27 (Task 68, `ZZTEST68` đã dọn): một QA, V1 Đạt lần đầu rồi Admin chấm Đạt lại, V2 Không đạt rồi Đạt lại sau khi bị trả → `reviewCount` 4 → **3**,
`passedCount` 3 → **2**, `failedCount` 1, `reviewDocumentCount` 2.

Ngày 2026-12-02 (Task 88, M2-G13, LocalDB riêng `ZZTEST88` đã xoá): metadata 2 trường tính tiền + 1 không; giá thực nhận A 800, B 600,
QA 300; số đọc `wage/paging` của Admin, mỗi bước đợi hết cache 60 giây. Hộp W1 = V (QA zq1 phụ trách), hộp W2 = W2a + W2b.

| Bước | A | B | QA |
|---|---|---|---|
| A kiểm xong V, W2a | 2 vb · 4 · 3.200 | 0 | 0 |
| QA trả V lần 1 (V đang trả lại) | 2 vb · 4 · 3.200 | 0 | 1 lượt · 300 |
| QA trả V lần 3 → V về pool | 1 vb · 2 · 1.600 | 0 | 3 lượt · 900 |
| Giao V cho B; thu hồi phiếu W2 của A (W2b chưa kiểm về pool, W2a ở lại A) | 1 vb · 2 · 1.600 | 0 | 3 lượt · 900 |
| W2b về A rồi chuyển sang B | 1 vb · 2 · 1.600 | 0 | 3 lượt · 900 |
| B kiểm xong V | 1 vb · 2 · 1.600 | 1 vb · 2 · 1.200 | 3 lượt · 900 |
| B kiểm xong W2b | 1 vb · 2 · 1.600 | 2 vb · 4 · 2.400 | 3 lượt · 900 |

**KHỚP chốt 12/11, không đổi luật** (12.8, 12.9, K2): trả lại chưa về pool không trừ, về pool trừ người cũ, người mới chỉ được khi kiểm
xong; văn bản đã kiểm ở lại người bị thu hồi. A không giảm khi thu hồi W2b vì W2b chưa kiểm, chưa từng được tính.

Lưu ý: Thu hồi để lại văn bản chưa kiểm về pool cùng nút với văn bản đã kiểm người cũ còn giữ. Giao **cả nút** cho người khác theo luật giao
phần còn trống ([23](23-chia-phieu.md), Task 103): người nhận lấy phần trống, văn bản đã kiểm ở lại người cũ nên khối lượng của người cũ
không đổi. Ví dụ: A giữ hộp W2 (W2a đã kiểm, W2b chưa), thu hồi phiếu, giao hộp W2 cho B → B nhận W2b, W2a vẫn tính cho A. Chỉ khi A còn
văn bản **chưa kiểm** trong nút mới vẫn `812`; nút chỉ còn phần của A thì `824`.

Task 109 (2026-12-05, API thật, DB dev chung `ZZTEST109` đã dọn; K9 trên DB demo `SO_HOA_DEMO`), mỗi bước đợi hết cache 60 giây. Metadata 3 trường tính tiền,
Data kiểm 3 văn bản, giá thực nhận 250; dự án không QA kiểm hết tự vào nghiệm thu nên dự án mở để lại 1 văn bản chưa kiểm.

| # | Kiểm | Kết quả |
|---|---|---|
| K1 | Tắt cờ 1 trường | Dự án Xong giữ 9 ô · 2.250, số ô của tôi 9, biên bản 9; dự án mở 6 → 4 ô · 1.000 |
| K2 | Xoá trường có dữ liệu | Dự án Xong còn cột + giá trị ở danh sách, chi tiết, xuất Excel, tiền công 9; dự án mở mất cột, 4 → 2 ô |
| K3 | Reopen sau tắt cờ / xoá / thêm trường | Đang nghiệm thu giữ 3 dòng tính tiền; reopen → cờ mới, bỏ trường đã xoá, bù trường mới, audit bỏ 1 · đổi 1 · bù 1 |
| K4 | Như K3 qua Chuyển Hết hạn | Như K3 |
| K5 | Gỡ loại, tắt cờ trường của loại, gắn lại | Dòng khôi phục `Deleted = 0`, `IsChargeable = 0` |
| K6 | `PUT project` khi phiên SQL giữ khoá đổi sang `ACCEPTING` / `DONE` | Chờ 5,2 s rồi `342`, trạng thái mới và tên giữ nguyên |
| K7 | 6 `PUT project` + 6 `Check` song song import Excel 40 văn bản | Không `500`, không deadlock, import đủ 40 |
| K8 | `DELETE construction/project/{id}` | `405`; `admin/delete/{id}` vẫn xoá |
| K9 | 6 dự án demo trước / sau migration | Tiền công từng người, summary, số ô biên bản giống hệt (vd. Đã xong 48 ô · 14.400, Đang nghiệm thu 64 ô · 16.000) |

## Chưa làm (task sau)

- Doanh thu, quỹ KPI (`bonus-pool`), lịch sử giá: không thuộc task này. Chốt kỳ thanh toán (TC-09). Dashboard (TC-08) đã làm ở [39](39-trang-chu-theo-vai.md) và màn Chi phí [41](41-chi-phi.md). Lọc theo khoảng ngày: đã chốt không làm (2026-11-14).

> **Tiếp:** [25-xoa-du-an-danh-sach-cap.md](25-xoa-du-an-danh-sach-cap.md) — xoá dự án kèm dữ liệu và danh sách cặp dự án – loại văn bản.

Đã kiểm 2026-12-13 trên DB demo: giá thực nhận không vượt giá công ty (808), trần 100.000.000, giá công ty trống vẫn lưu được giá thực nhận, gửi giá null nghĩa là giữ nguyên. Đã kiểm 2026-12-13 (Task 148, DB demo): gỡ Data rồi thêm lại không kèm giá thì giữ giá cũ; tắt Tính tiền một trường ở metadata thì Tiền công dự án đang triển khai giảm đúng số ô (sau tối đa 60 giây do cache `WageQuery.FindQuantities`), dự án Đang nghiệm thu không đổi; Admin trả về đang triển khai thì cờ đồng bộ theo trường; biên bản nghiệm thu "Số ô có dữ liệu" khớp cờ của dự án ở từng bước.
