# Trường của loại văn bản (Construction)

> **Phần 6/22** · trước: [05-loai-van-ban.md](05-loai-van-ban.md) · mục lục: [README.md](README.md)

Cấu hình các trường của một loại văn bản, bảng `construction.DocumentField`. Mỗi bản ghi thuộc một `DocumentType` qua
`DocumentTypeId`; có cờ hiển thị, thứ tự ở bảng (`OrderTableView`) và danh sách (`OrderListView`), độ rộng cột, cờ tính
phí, tên trường OCR, cột tạo / sửa và xoá mềm.

## Các chức năng

| Nghiệp vụ | Endpoint | Quyền yêu cầu |
|---|---|---|
| Dropdown theo loại văn bản | `GET api/construction/document-field/dropdown/{documentTypeId}` | `Function.Construction.DocumentField.View` |
| Danh sách có phân trang | `GET api/construction/document-field/paging` | `Function.Construction.DocumentField.View` |
| Xem chi tiết | `GET api/construction/document-field/{id}` | `Function.Construction.DocumentField.View` |
| Lấy header từng sheet của Google Sheet | `GET api/construction/document-field/sheet-header?url=...` | `Function.Construction.DocumentField.Create` |
| Map `fieldImport` với header một sheet | `GET api/construction/document-field/map-field-import?...` | `Function.Construction.DocumentField.Create` |
| Tạo mới | `POST api/construction/document-field` | `Function.Construction.DocumentField.Create` |
| Thêm nhanh nhiều trường | `POST api/construction/document-field/quick-create` | `Function.Construction.DocumentField.Create` |
| Cập nhật | `PUT api/construction/document-field/{id}` | `Function.Construction.DocumentField.Update` |
| Cập nhật cấu hình một trường | `PUT api/construction/document-field/{id}/setting` | `Function.Construction.DocumentField.Update` |
| Kéo thả thứ tự dạng bảng | `PUT api/construction/document-field/{id}/order-table-view` | `Function.Construction.DocumentField.Update` |
| Kéo thả thứ tự dạng danh sách | `PUT api/construction/document-field/{id}/order-list-view` | `Function.Construction.DocumentField.Update` |
| Xoá | `DELETE api/construction/document-field/{id}` | `Function.Construction.DocumentField.Delete` |
| Xoá nhanh nhiều trường | `DELETE api/construction/document-field/quick-delete` | `Function.Construction.DocumentField.Delete` |

Body tạo: `documentTypeId`, `name`, `field`, `fieldType`, `enumId`, `fieldImport`, `isShow`, `isChargeable`, `fieldNameOcr`, `isFieldOcr`.
Body sửa: mọi trường trừ `documentTypeId` (kể cả `fieldType`, `enumId`, `isShowTableView`, `isShowListView`, `width`); `fieldType` là `string` / `enum`, kiểu danh mục xem [34](34-danh-muc-truong.md). Thuộc tính
`order` vẫn còn trong DTO cho FE cũ nhưng **bị bỏ qua** — thứ tự chỉ đổi qua hai API kéo thả.

## Luật nghiệp vụ

- Tạo: loại văn bản phải tồn tại và chưa xoá → nếu không, lỗi `301`.
- `Field` **duy nhất trong cùng loại văn bản** (bản ghi chưa xoá) → trùng trả `409`; khi sửa, không tính trùng với chính nó.
- `Name` rỗng / chỉ khoảng trắng → `400` "Tên trường không được để trống"; `Field` rỗng → `400` "Mã trường không được để trống" (kiểm `Name` trước), cả tạo và sửa,
  trong `DocumentField.Create` / `Update` (Task 107, đã kiểm ở [05](05-loai-van-ban.md#đã-kiểm-thực-tế)); giá trị hợp lệ không cắt khoảng trắng. Thêm nhanh giữ luật dưới.

### Thêm nhanh

Body: `{ "documentTypeId": 1, "fieldNames": "SoHieu;NgayKy;TrichYeu" }` — chỉ có tên trường, phân cách bằng `;`.

- Mỗi tên tạo một trường với `Name = Field = FieldImport = tên`; các cột khác như tạo thường (`IsShow`, `IsChargeable`,
  `IsFieldOcr` là `false`, `FieldNameOcr` rỗng, hai cờ hiển thị `true`, `FieldType = "string"`).
- Tách chuỗi trong `DocumentFieldService.SplitFieldNames`: bỏ khoảng trắng hai đầu, bỏ mục rỗng, bỏ tên lặp trong chuỗi
  (không phân biệt hoa thường, giữ lần xuất hiện đầu).
- Không còn tên nào → `400` "Danh sách tên trường không được để trống". Loại văn bản không tồn tại → `301`.
- Thứ tự: lớn nhất (kể cả trường đã xoá) `+ 1` cho tên đầu, tăng dần theo thứ tự trong chuỗi.
- **Tất cả hoặc không**: một tên đã tồn tại → `409` nêu tên đó, không trường nào được thêm. Chạy trong transaction, có
  `LockOrderAsync` như tạo thường; một bản ghi audit "Thêm nhanh trường của loại văn bản" chứa danh sách trường mới.

### Xoá nhanh

Body (gửi kèm `DELETE`): `{ "documentTypeId": 1, "ids": [1, 2, 3] }` — xoá **theo một loại văn bản**.

- Bỏ id lặp; danh sách rỗng → `400` "Danh sách trường cần xóa không được để trống". Loại văn bản không tồn tại → `301`.
- **Tất cả hoặc không**: có id không tồn tại, đã xoá, hoặc thuộc loại văn bản khác → `302` "Trường không tồn tại trong loại
  văn bản: Id = …", không xoá trường nào.
- Khoá loại văn bản (`LockOrderAsync`) **trước** khi nạp các trường, trong cùng transaction.
- Như xoá một trường: xoá mềm, **không đổi thứ tự** của trường nào. Một bản ghi audit "Xóa nhanh trường của loại văn bản"
  chứa dữ liệu các trường trước khi xoá.

### Cập nhật cấu hình

Body: `{ "isShow": true, "isChargeable": false, "isFieldOcr": true, "fieldNameOcr": "so_hieu" }` — **một** trường mỗi lần.

- Chỉ ghi đè bốn cột `IsShow`, `IsChargeable`, `IsFieldOcr`, `FieldNameOcr` qua `DocumentField.UpdateSetting`; tên, `Field`,
  thứ tự giữ nguyên, nên không kiểm `Field` trùng và không `LockOrderAsync`.
- `fieldNameOcr` chỉ được ghi khi `isFieldOcr = true`; gửi `isFieldOcr = false` thì `FieldNameOcr` **giữ nguyên giá trị cũ**
  (FE không cần gửi), để bật lại OCR không phải nhập lại tên.
- Trường không tồn tại hoặc đã xoá → `302`. Một `SaveChanges`, không transaction; audit kèm giá trị cũ và mới.
- Chưa gọi thử API thật (người dùng tự kiểm).

### Header từ Google Sheet

- `sheet-header?url=` → `[{ "sheetName": "Sheet1", "headers": ["Số hiệu"] }]`: mọi sheet theo thứ tự, dòng `1` bỏ ô trống, trim.
- `map-field-import?documentTypeId=&url=&sheetName=&headerStartIndex=` → **mọi** trường chưa xoá của loại văn bản (theo
  `OrderTableView`, `Id`) dạng `{ fieldImport, headers }`; `headers` là các header ở dòng `headerStartIndex`
  (đếm từ `1`, mặc định `1`) của sheet `sheetName` khớp **đủ từng từ** với `fieldImport`, không khớp thì `[]`.
  `DocumentFieldDomainService.IsFieldImportMatch`: tách theo khoảng trắng, chuẩn hoá NFC, không phân biệt hoa thường, đúng số từ và thứ tự —
  `"  ngày   BAN hành "` khớp `"Ngày ban hành"`, `"Người"` không khớp `"Người ký"`.
- Chỉ đọc, không audit. `301` loại văn bản không tồn tại, `400` `headerStartIndex < 1`, `202` link sai, `204` không có sheet
  đúng tên (phân biệt hoa thường), `203` chưa chia sẻ cho service account. Cơ chế đọc: [../architecture/05-infrastructure-external.md](../architecture/05-infrastructure-external.md).

### Thứ tự

Hai cột `OrderTableView` (dạng bảng) và `OrderListView` (dạng danh sách) **độc lập**: lúc tạo bằng nhau, kéo thả cột nào
chỉ đổi cột đó. Trong một loại văn bản, mỗi cột của các trường chưa xoá **không trùng**, bắt đầu từ `1`, **không bắt buộc
liên tục** (xoá để lại chỗ hở). Entity đổi từng cột qua `ChangeOrderTableView` / `ChangeOrderListView`.

| Thao tác | Thứ tự |
|---|---|
| Tạo | Số lớn nhất **của cả hai cột** trong loại văn bản `+ 1`, tính cả trường đã xoá mềm, gán cho cả hai cột; chưa có trường nào thì `1` |
| Kéo thả | Xem bảng dưới; chỉ cột ứng với API |
| Sửa (`PUT {id}`) | **Không đổi** thứ tự |
| Xoá | **Không đổi thứ tự của trường nào**: trường bị xoá giữ thứ tự cũ, các trường khác giữ nguyên |

**Kéo thả** — body `{ "targetOrder": n }`; `from` là thứ tự hiện tại của trường được kéo, `to = targetOrder` kẹp vào
`[1, số lớn nhất của cột đó trong các trường chưa xoá]`:

| Trường hợp | Trường được kéo | Các trường chưa xoá khác |
|---|---|---|
| Kéo xuống (`from < to`) | thành `to` | thứ tự trong `(from, to]` giảm `1`; lớn hơn `to` giữ nguyên |
| Kéo lên (`from > to`) | thành `to` | thứ tự trong `[to, from)` tăng `1`; nhỏ hơn `to` giữ nguyên |
| `from = to` | không đổi | không đổi |

Ví dụ `1..6`, kéo trường `1` tới `5` → trường đó thành `5`, `2..5` thành `1..4`, `6` giữ nguyên. Luật nằm ở
`DocumentFieldDomainService.MoveOrderAsync` (dùng chung cho hai cột); audit chỉ ghi trường được kéo, không ghi trường bị dịch.
Trường không tồn tại hoặc đã xoá → `302`. Chưa gọi thử API thật (người dùng tự kiểm).
Kéo thả chỉ dịch giá trị trong khoảng giữa nên trường đang dùng không trùng nhau, nhưng có thể trùng số với trường đã xoá.

Lưu ý: Tạo mới phải lấy `MAX + 1`, **không** lấy `COUNT + 1`: khi đã có chỗ hở (còn `3, 4, 5`), `COUNT + 1 = 4` trùng thứ tự
đang dùng. `MAX` tính cả trường đã xoá (`GetMaxOrderAsync` dùng `IgnoreQueryFilters()`) và lấy **cột lớn hơn** của mỗi dòng:
kéo lên có thể làm số lớn nhất của một cột giảm (`1, 3, 5` kéo `5` lên `1` → `1, 2, 4`), chỉ lấy một cột thì trường mới
trùng ở cột kia.

**Không trùng khi ghi đồng thời:** tạo / sửa / xoá / kéo thả chạy trong transaction và mở đầu bằng `LockOrderAsync`, khoá dòng
`DocumentType` cha (`UPDLOCK, HOLDLOCK`). Request cùng loại văn bản xếp hàng, request sau đọc thứ tự request trước đã lưu;
khác loại văn bản thì không chặn nhau. Cũng nhờ khoá này mà kiểm `Field` trùng không lọt khi đồng thời.

Lưu ý: Kéo thả phải nạp trường **sau** khi khoá: service lấy `DocumentTypeId` bằng `FindDocumentTypeIdAsync` (không theo dõi
entity), khoá, rồi mới `FindByIdAsync`. Nạp entity trước khoá thì `from` có thể là số cũ, và EF không nạp lại entity đang
theo dõi khi đọc danh sách trong khoá → dịch sai, trùng thứ tự. Đừng "gọn code" bằng cách gộp về một lần `FindByIdAsync`.

Lưu ý: Không dùng unique index cho cột thứ tự: đánh lại thứ tự cập nhật từng dòng, SQL Server kiểm unique sau mỗi `UPDATE`,
nên lúc hai trường đổi chỗ sẽ trùng tạm thời và báo lỗi. Ghi trường mới mà bỏ `LockOrderAsync` là mở lại lỗi trùng thứ tự.

### Khác

- Tạo: `FieldType` mặc định `"string"`, `IsShowTableView`, `IsShowListView` là `true` (`1`), `Width` rỗng. Body sửa không gửi hai cờ
  hiển thị thì cũng nhận `true`. DB có default `1` cho hai cột, cấu hình `HasDefaultValue(true).HasSentinel(true)`: EF bỏ
  qua giá trị `true` khi insert (DB tự điền `1`) và vẫn gửi `false` khi cần. Đừng bỏ `HasSentinel` — thiếu nó thì `false`
  bị bỏ qua và thành `1` (cùng bẫy với `DocumentType.DefaultView`).
- Dropdown trả `{ id, name }` trường chưa xoá của **một** loại văn bản (sắp `OrderTableView`, `Id`); không có thì trả rỗng, không lỗi.
- Danh sách lọc theo `documentTypeId` (tuỳ chọn) và `keyword` trên `Name` / `Field`; sắp theo loại văn bản, `OrderTableView`, `Id`.
- Sửa không đổi được `DocumentTypeId`. Xoá là xoá mềm; xem lại sau xoá trả `302`. Mỗi thao tác ghi để lại audit kèm giá trị cũ và mới.
- Cấu hình trường của dự án (`ProjectDocumentTypeDocumentField`, [07](07-du-an.md)) đi theo trường, cùng transaction, **chỉ ở dự án đang mở** `DOING` / `EXPIRED`
  (`ProjectConst.NEW_FIELD_STATUSES`); dự án `ACCEPTING` / `DONE` đã chốt giữ nguyên dòng và cờ Tính tiền của dòng (`IsChargeable` lưu theo dự án, Task 109).
  Tạo (một / nhanh) thêm dòng: `FieldImport` + cờ của trường, thứ tự import nối sau số lớn nhất của cặp kể cả dòng đã xoá mềm (`AppendDocumentFields`; phải
  `SaveChanges` trước để có `Id`; cột sheet từng dự án sửa ở wizard import, [30](30-import-ghep-truong.md)). Đổi cờ Tính tiền (`PUT {id}`, `{id}/setting`) đổi cờ dòng,
  cờ không đổi thì không đụng dự án; xoá (một / nhanh) xoá mềm dòng. Trước khi đọc trạng thái, khoá dòng `Project` của mọi dự án gắn loại theo `Id` tăng dần
  (`DocumentFieldService.LockProjectsAsync`, sau khoá thứ tự loại văn bản) để không chen giữa lúc dự án vào nghiệm thu. Đổi tên / kiểu / danh mục / cờ hiển thị vẫn áp mọi dự án.
- Mở lại từ nghiệm thu (reopen, Chuyển Hết hạn) đồng bộ dòng theo trường hiện tại ([22](22-nghiem-thu-du-an.md)); gia hạn Hết hạn → Đang triển khai bù trường thiếu ([15](15-han-du-an.md)).
  Tiền công, số ô, thống kê và hiển thị trường của cặp đọc dòng cấu hình ([24](24-don-gia-tien-cong.md) K1); màn Loại văn bản đọc cờ của `DocumentField`.

## Đã kiểm thực tế

> Các bước "chuyển thứ tự", `order = 99`, `order = 0` dưới đây kiểm luật **cũ** của `PUT {id}`, nay đã thay bằng kéo thả.

Ngày 2026-10-12, API thật bằng `admin`: tạo 2 trường (`1`, `2`), trùng `Field` `409`, loại văn bản không tồn tại `301`, phân trang lọc, chi tiết, xoá, xem lại
`302`, seeder đủ 5 quyền. Thứ tự: tạo 4 ra `1–4`; chuyển cuối lên `1` rồi xuống `3`; `order = 99` về cuối; xoá thì dồn lên; tạo tiếp `n + 1`; hai cột thứ tự bằng nhau.
Ngày 2026-10-13, bắn đồng thời 20 tạo, 10 chuyển thứ tự, 5 xoá + 5 tạo: thứ tự đúng `1..20`, không trùng, không deadlock.

Cùng ngày, sau khi đổi luật xoá, DB sạch, kiểm `GET paging` sau **mỗi** bước: tạo `1..5`, chuyển lên / xuống, `order = 99` / `0`; xoá `2` rồi `1` → còn `3, 4, 5`;
tạo ra `6`; xoá `6` rồi tạo ra `7`; trùng `Field` `409`; hai loại văn bản đếm riêng; ba lượt đồng thời — đúng hết, số thứ tự khác nhau = số dòng mỗi loại.

Thêm nhanh: `SoHieu;NgayKy;TrichYeu` → `1, 2, 3`; ` NguoiKy ; ;CoQuan;nguoiky;` → đúng 2 trường `4, 5`; xoá `5` rồi thêm 2 → `6, 7`; tên đã có → `409`, không
thêm gì; toàn `;` → `400`; `301`; tạo thường sau đó → `8`; 5 lệnh đồng thời × 3 trường → `1..15` không trùng; `name = field = fieldImport`; đủ 8 audit.

Xoá nhanh: có `1..6`, xoá `2, 4` → `1, 3, 5, 6`; kèm id loại khác → `302`, không đổi; xoá `6` (gửi lặp) → `1, 3, 5`; thêm → `7`; `301`; rỗng `400`; id không có /
đã xoá → `302`, không xoá gì; `DELETE {id}` cũ vẫn chạy; 4 xoá + 2 thêm nhanh đồng thời → `200`, thứ tự không trùng; đủ 7 audit; trường đã xoá giữ thứ tự.

Dropdown, đối chiếu `GET paging`: đủ 4 trường đúng thứ tự, đổi theo khi chuyển / xoá; loại khác chỉ ra trường của nó; loại rỗng / không tồn tại → `[]`;
`GET {id}` không bị route `dropdown` che; không token → `401`.

Map `fieldImport` (2026-10-14, sheet thật 2 tab, 7 trường): khớp cả khi khác hoa thường / thừa khoảng trắng, `"Người"` không
khớp `"Người ký"`, `fieldImport` rỗng hoặc dòng header trống → `[]`, đổi tab đổi kết quả; `400`, `202`, `204`, `301`, `401` đúng.

Gắn trường thêm sau vào dự án (2026-11-21, `ZZTEST42S0` đã dọn) 12/12: thứ tự `3` / `4, 5` ở dự án thường, `51` / `52, 53` ở dự án có dòng đã xoá thứ tự `50`; dự án đã
xoá, cặp đã gỡ không được thêm; trùng tên `409`; cột paging, kiểm tra, `field-values`, lọc trống chạy với trường mới; DB dev 0 cặp thiếu cấu hình.
Trường + cờ theo dự án (Task 109, 2026-12-05, DB dev chung `ZZTEST109` đã dọn + DB demo) K1–K9 đạt, bảng ở [24](24-don-gia-tien-cong.md#đã-kiểm-thực-tế): xoá trường có
dữ liệu thì dự án Xong còn cột + giá trị ở danh sách, chi tiết, xuất Excel và giữ tiền công; dự án mở mất cột như cũ.

## Giới hạn

Lưu ý: Chưa có unique index cho `(DocumentTypeId, Field)`; trùng `Field` chặn bằng code dưới khoá ở trên, ghi thẳng vào DB thì không.
Lưu ý: Xoá loại văn bản không xoá các trường của nó; trường vẫn còn nhưng không tạo thêm được vào loại văn bản đã xoá.
Thứ tự khoá chung khi đụng trường / loại văn bản / dự án: dòng `DocumentType` (Id tăng dần) → dòng `Project` (Id tăng dần) → khoá import của cặp. Tạo / sửa / xoá
trường khoá loại văn bản trước (`LockOrderAsync`); tạo / sửa dự án, mở lại nghiệm thu và chuyển Hết hạn khoá các loại của dự án (`DocumentTypeDomainService.LockAllAsync`)
trước khi khoá dự án. Khoá giữ tới hết transaction, nên tạo trường đua với gắn loại vào dự án thì một bên chờ bên kia commit rồi mới đọc: dự án không sót dòng cấu hình
cho trường mới. Danh sách loại đọc trước khoá mà lệch với bản đọc sau khoá (người khác vừa gắn thêm loại) → `423`, bấm lại.
Lưu ý: Đổi cờ hiện / Tính tiền / OCR (`UpdateSetting`) không khoá loại văn bản, chỉ khoá các dự án đang gắn khi đổi cờ Tính tiền; không thêm / bớt dòng cấu hình nên
không sót dòng, đã xét và không cần khoá thêm.

> **Tiếp:** [07-du-an.md](07-du-an.md) — danh mục dự án và Google Sheet tự tạo.
