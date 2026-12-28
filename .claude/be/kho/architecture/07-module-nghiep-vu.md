# Module nghiệp vụ

> **Phần 7/10** · trước: [06-conventions.md](06-conventions.md) · tiếp: [08-module-luu-tru.md](08-module-luu-tru.md) · mục lục: [README.md](README.md)

Service của từng module nghiệp vụ kho, nằm trên khuôn chung ở [03-applications.md](03-applications.md).

## Ký số (`Module/DigitalSignature`)

| Service | Việc |
|---|---|
| `TemplateService` | Mẫu chữ ký, ảnh dấu / chữ ký tay lên MinIO, vị trí theo tỉ lệ trang; mẫu TT05 khoá vị trí |
| `SigningBatchService` | Lô ký PDF tải lên (phẳng: chỉ giữ tên file, trùng tên bỏ qua), mở / đóng phiên chứng thư, xem file đã ký, ZIP |
| `SigningRunService` (singleton) | Vòng ký nền: lấy file, gửi hash cho plugin qua long-poll, nhận chữ ký, nhúng TSA / OCSP; `RecoverAsync` khi khởi động trả lô dở về tạm dừng |
| `PluginService`, `SignatureToolService` | Phát bộ cài plugin, đối chiếu phiên bản; Kiểm tra chữ ký PDF bất kỳ |
| `SystemSigningService` | Ký văn bản trên kho bằng lô ký thường (token qua plugin): tệp chưa ký của một lần nạp gói, văn bản hệ thống sinh (`CreateBatch`); giao bản đã ký cho đối tượng nghiệp vụ |

- Quyền xem lô: người tạo và quản trị. ZIP chạy tác vụ nền `SIGNING_BATCH_ZIP` nhưng giữ route / DTO của sh: `jobId` là id tác vụ,
  trạng thái đổi về 0–3 (`SigningBatchConst.ZIP_STATUS_*`).
- `SigningRunService` ghi bằng scope `KhoDbContext` riêng và `ExecuteUpdate` có điều kiện trạng thái, đếm file đã ký / lỗi trong cùng
  transaction với lần đổi trạng thái file.
- `SigningBatchCleanupJob` (2:30 sáng): lô còn Mới quá hạn bỏ dở thì xoá mềm và xoá thư mục MinIO của lô.

### Ký văn bản trên kho

- Quyền `Function.DigitalSignature.SystemSign` (Viên chức lưu trữ, Lãnh đạo, Viên chức phục vụ độc giả): mở màn Ký số / Lịch sử ký số
  / Mẫu chữ ký (API lô ký và mẫu nhận key này cạnh key cũ), không tự tải file lên lô. Mẫu mặc định là mẫu TT05 có sẵn.
- Lần nạp gói: `CreateForAccession` tạo lô rỗng rồi chạy tác vụ nền `SYSTEM_SIGNING_PREPARE`: kiểm từng tệp văn bản của hồ sơ Đang lưu /
  Chờ duyệt, tệp đã có chữ ký số (`IPdfSignerExternal.HasSignature`) giữ nguyên, tệp chưa ký chép vào lô (tên file = mã định danh văn
  bản). Chỉ lấy tệp `.pdf`; tệp tải lỗi bỏ qua và đếm "không đọc được", không làm hỏng cả tác vụ. Không còn tệp chưa ký thì
  xoá mềm lô rỗng. Một lần nạp chỉ một lô chưa xong (`5663`); lô còn đang chuẩn bị thì chưa cho ký (`5665`), tránh runner chốt Xong khi
  chưa đủ tệp.
- Bảng `kyso.SystemSigningItem` nối file của lô với đối tượng (`RefType`, `RefId`): một đối tượng ký được nhiều lần (ký lại).
- `SigningRunService` chốt một file Đã ký thì gọi `ApplySignedFile`: lấy `ISystemSigningTargetService` keyed theo `RefType` để đối tượng nhận
  bản đã ký; lỗi ghi `ApplyError`, file vẫn Đã ký. Module khác (biên bản thu nộp, bản sao xác thực) thêm `RefType` + target của mình,
  gọi `CreateBatch` với tệp nguồn trên MinIO, đọc bản đã ký bằng `FindLatestSignedObjectKey`; target `SubmissionMinutes`: [10-3](10-3-thu-nop-phe-duyet.md).
- Target văn bản lưu trữ `ArchiveDocumentSigningService`: chép bản đã ký thành `<tệp gốc>_v<n>.pdf` (xoá lô ký không mất tệp lưu trữ),
  tệp cũ vào `baoquan.ArchiveDocumentVersion` (lần đầu Ký số, sau đó Ký lại), cập nhật `ObjectKey` / `FileSize` / `Sha256`, bật
  `AipOutdated`, sự kiện PREMIS `digital signature generation`.
  Lưu ý: ký đổi `Sha256` của văn bản nên văn bản có tệp dùng chung nhiều hồ sơ (`DocumentFileLink` theo `FondsId + Sha256`) sau khi ký
  không còn khớp dòng liên kết; tệp thuộc nhiều hồ sơ đang là hướng phát triển, chưa xử lý.

## Danh mục (`Module/Category`)

`DocumentTypeService`: danh sách / chi tiết loại văn bản, lưu cả bảng trường một lần (tên hiển thị, thứ tự, 3 cờ Cho sửa / Hiện trên
bảng / Tìm kiếm), thêm / sửa / xoá mềm trường nội bộ, chép cấu hình từ loại khác (ghi đè phần hiển thị trường TT05, thêm trường nội bộ
còn thiếu, không xoá). Mỗi thao tác ghi một `SaveChanges` kèm nhật ký `ACTION_DOCUMENT_TYPE_UPDATE`.

- `FindFields(documentTypeId)` và `FindCommonFields()` (21 trường TT05, tên của loại 01, lọc được khi ít nhất một loại bật Tìm kiếm) để
  module nạp gói / sửa văn bản dùng, không có route riêng.
- `docId`, `typeName`, `mode` không bật được "Cho sửa" (`DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS`, mã `4105`).
- `DocumentCount` đếm văn bản của hồ sơ Đang lưu; `FieldHasData` có giá trị ở `ArchiveDocumentData` thì khoá đổi mã / kiểu và xoá (`4104`).

Lưu ý: so trùng mã trường không phân biệt hoa thường (khớp collation của DB), nên `docid` cũng trùng `docId` và trả `4103`.

`BusinessRuleService`: tab Hạn và giới hạn chỉ sửa giá trị (ngưỡng tỉ lệ trong (0, 1], còn lại số nguyên dương), nhật ký cũ → mới;
`GetValue(code)` cho thu nộp / khai thác dùng sau. `HolidayService` và `WorkingDayService` lo lịch nghỉ:

- Âm lịch đổi bằng `LunarCalendarUtils` (thuật toán Hồ Ngọc Đức, múi giờ +7). Sinh năm Y: quy tắc âm thử năm âm Y−1 rồi Y, lấy ngày
  rơi vào Y (Tết lưu 28 Chạp). Mỗi ngày lễ trùng cuối tuần sinh một Nghỉ bù vào ngày làm việc kế tiếp sau cả khối nghỉ.
- Sinh lại chỉ khi Dự kiến (`4203`): xoá mềm dòng Tự sinh, giữ Sửa tay / Thêm tay. Quy tắc đã có dòng Lễ sửa tay thì không sinh lại
  Lễ của nó, và Nghỉ bù chỉ tính từ dòng Lễ vừa sinh (dòng sửa tay như Tết theo thông báo đã gộp sẵn ngày bù).
- `HolidayGenerateJob` (1 giờ sáng, chạy mỗi ngày): tới ngày chạy cài đặt mà năm sau chưa có lịch thì sinh và báo `HOLIDAY_GENERATED`
  cho người dùng thuộc vai trò cài đặt; không có người đăng nhập nên người làm ghi `system`.
- Ngày làm việc tính cả lịch Dự kiến; năm chưa có lịch chỉ trừ cuối tuần và ghi log cảnh báo. `AddWorkingDays(d, n)` không tính
  chính ngày `d`, `CountWorkingDays` tính cả hai đầu. Dòng lịch lấy theo khoảng ngày, không theo cột `Year`.

Bẫy: đừng đổi sang `ChineseLunisolarCalendar` của .NET: nó tính theo múi giờ +8 nên có năm lệch lịch Việt Nam (Tết 2030 là 02/02, lịch
Trung Quốc là 03/02).

`FormTemplateService` + `FormTemplatePdfExternal`: PDF biểu mẫu bằng PDFsharp theo NĐ 30/2020, bố cục ở `FormTemplateLayouts`; bảng sang trang lặp
tiêu đề, dòng cao hơn trang tách tiếp. `Render(code, data)` cho luồng nghiệp vụ: chuỗi / số / ngày (vi-VN; `NgayLap` kiểu ngày in "ngày 08 tháng
02 năm 2026"), bảng là danh sách dòng; thiếu in `{{TenTruong}}`, bảng null in `{{TenBang}}`, rỗng in "Không có". Ô chữ trống: xem trước in
`{{Khoa}}`, văn bản thật để trống; lưu ô chữ: đủ ô, không trống, ≤ 200 ký tự (`4302`–`4304`). Lưu ý: khối ký không chẻ nên có thể sang trang một mình; dựng PDF giữ `PdfSharpSetup.Lock` chung với ký số.
`RenderDocx(code, data)` dựng cùng bố cục ra DOCX (OpenXml) để sửa tiếp trong Word: `FormTemplateLayouts` vẽ qua lớp trừu tượng `FormWriter`,
hai lớp con `FormPdfWriter` / `FormDocxWriter`; bản DOCX vẫn đo chữ bằng PDFsharp (gạch dưới quốc hiệu, độ rộng cột) nên cũng giữ khoá. Số trang
là trường PAGE ở header, trang đầu không đánh số; bảng lặp tiêu đề khi sang trang, dòng không tách.

Nguồn bố cục từng mẫu kho soạn (mẫu TT05 PL VII giữ nguyên):

| Mẫu | Nguồn |
|---|---|
| 4 biên bản (`BB_NHANGOI`, `BB_THUNOP`, `BB_GIAONHAN`, `BB_TRALAI`) | Mục nội dung đúng TT05 (Đ22.2đ, Đ25.2, Đ25.4–5a); khung TT16/2014 Phụ lục III: căn cứ (TT05 + `CanCu` hoặc Quyết định phê duyệt), "Chúng tôi gồm" bên giao / bên nhận (người thứ nhất từ dữ liệu, người thứ hai dòng chấm), câu lập 03 bản, ký "Đại diện bên giao / bên nhận" |
| `BB_GIAONHAN` | Đủ 8 mục TT16 PL III (hộp / mét giá đổi sang số hồ sơ, dung lượng); bảng mục lục theo cột TT06/2025 PL I (bỏ hộp số, tờ sang trang); thêm hàng xác nhận của cơ quan và của lưu trữ lịch sử |
| `QD_PHEDUYET` | NĐ 30/2020 Mẫu 1.2: căn cứ Luật Lưu trữ 2024 + TT05 (ghi ngày 14/5/2025), "Theo đề nghị của" là ô chữ riêng `NguoiDeNghi` (chỉ mẫu này, `TextKeysOf(code, source)`), Điều 2 hiệu lực, Điều 3 thi hành |
| `BC_XULY` | NĐ 30/2020 Mẫu 1.4: người ký là viên chức lập (`NguoiLap` = người tiếp nhận hồ sơ, chức vụ dòng chấm), có Nơi nhận |
| `DM_HETGT` | Cột TT05 Đ48.4b, c; dòng "Phông (khối)" theo TT06/2025 PL II (danh mục nhiều phông ghi các phông) |

Văn bản thật thiếu ô điền tay (`FormRenderContext.Fill`) in dòng chấm, xem trước vẫn in `{{TenTruong}}`. Seeder đồng bộ lại cột `Basis` của mẫu
đã có theo `DEFINITIONS` (màn quản trị không sửa cột này).


## Đóng gói (`Module/Packaging`)

Luật TT05 giữ y sh, nguồn ở [../../sh/dong-goi/README.md](../../sh/dong-goi/README.md). Không đổi luật nào khi chưa có nguồn.

| Service | Việc |
|---|---|
| `PackageConfigService` | Loại gói, trường theo lược đồ, xuất Excel mẫu, cấu hình kiểm |
| `PackageSessionService` | Tạo phiên, tải thư mục, chạy kiểm (`PACKAGE_VERIFY`), kết quả và danh sách văn bản, huỷ |
| `PackageBuildService` | Dựng gói (`PACKAGE_BUILD`), tiến độ, danh sách ZIP kèm link tải |

- `PackageConfigService.ValidateFields` là nguồn luật giá trị duy nhất (bắt buộc, độ dài, kiểu, mã danh mục), dùng chung cho đóng gói
  và nạp gói. Luật dạng docCode trả Warnings: đóng gói coi là lỗi như cũ, nạp gói chỉ cảnh báo.
- Logic thuần của `PackageSessionDomainService` (sh) nằm trong service dạng `public static` (`MatchSheetColumns`, `FindDocumentRow`,
  `GetCell`...), dùng chung giữa kiểm và dựng.
- Trạng thái cuối của phiên ghi bằng `ExecuteUpdate` có điều kiện `Status == RUNNING` / `BuildStatus == RUNNING`: người dùng huỷ giữa
  chừng thì job không đè lại.
- `PackageSessionCleanupJob` (2 giờ sáng) dọn phiên hết hạn và file trên MinIO.

> **Tiếp:** [08-module-luu-tru.md](08-module-luu-tru.md) — module lưu trữ: phông, nạp gói, hồ sơ, chuyên đề, kiểm tra tài liệu.
