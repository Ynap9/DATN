# Module nghiệp vụ

> **Phần 7/10** · trước: [06-conventions.md](06-conventions.md) · tiếp: [08-module-luu-tru.md](08-module-luu-tru.md) · mục lục: [README.md](README.md)

Service của từng module nghiệp vụ kho, nằm trên khuôn chung ở [03-applications.md](03-applications.md).

## Ký số (`Module/DigitalSignature`)

| Service | Việc |
|---|---|
| `TemplateService` | Mẫu chữ ký, ảnh dấu / chữ ký tay lên MinIO, vị trí theo tỉ lệ trang; mẫu TT05 khoá vị trí |
| `SigningBatchService` | Lô ký PDF tải lên (phẳng: chỉ giữ tên file, trùng tên bỏ qua), mở / đóng phiên chứng thư, xem file đã ký, ZIP |
| `SigningRunner` (singleton) | Vòng ký nền: lấy file, gửi hash cho plugin qua long-poll, nhận chữ ký, nhúng TSA / OCSP; `RecoverAsync` khi khởi động trả lô dở về tạm dừng |
| `PluginService`, `SignatureToolService` | Phát bộ cài plugin, đối chiếu phiên bản; Kiểm tra chữ ký PDF bất kỳ |

- Quyền xem lô: người tạo và quản trị. ZIP chạy tác vụ nền `SIGNING_BATCH_ZIP` nhưng giữ route / DTO của sh: `jobId` là id tác vụ,
  trạng thái đổi về 0–3 (`SigningBatchConst.ZIP_STATUS_*`).
- `SigningRunner` ghi bằng scope `KhoDbContext` riêng và `ExecuteUpdate` có điều kiện trạng thái, đếm file đã ký / lỗi trong cùng
  transaction với lần đổi trạng thái file.
- `SigningBatchCleanupJob` (2:30 sáng): lô còn Mới quá hạn bỏ dở thì xoá mềm và xoá thư mục MinIO của lô.

## Danh mục (`Module/Category`)

`DocumentTypeService`: danh sách / chi tiết loại văn bản, lưu cả bảng trường một lần (tên hiển thị, thứ tự, 3 cờ Cho sửa / Hiện trên
bảng / Tìm kiếm), thêm / sửa / xoá mềm trường nội bộ, chép cấu hình từ loại khác (ghi đè phần hiển thị trường TT05, thêm trường nội bộ
còn thiếu, không xoá). Mỗi thao tác ghi một `SaveChanges` kèm nhật ký `ACTION_DOCUMENT_TYPE_UPDATE`.

- `FindFields(documentTypeId)` và `FindCommonFields()` (21 trường TT05, tên của loại 01, lọc được khi ít nhất một loại bật Tìm kiếm) để
  module nạp gói / sửa văn bản dùng, không có route riêng.
- `docId`, `typeName` không bật được "Cho sửa" (`DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS`, mã `4105`).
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


## Đóng gói (`Module/Packaging`)

Luật TT05 giữ y sh, nguồn ở [../../sh/dong-goi/README.md](../../sh/dong-goi/README.md). Không đổi luật nào khi chưa có nguồn.

| Service | Việc |
|---|---|
| `PackageConfigService` | Loại gói, trường theo lược đồ, xuất Excel mẫu, cấu hình kiểm |
| `PackageSessionService` | Tạo phiên, tải thư mục, chạy kiểm (`PACKAGE_VERIFY`), kết quả và danh sách văn bản, huỷ |
| `PackageBuildService` | Dựng gói (`PACKAGE_BUILD`), tiến độ, danh sách ZIP kèm link tải |

- `PackageFieldValidator.Validate` là nguồn luật giá trị duy nhất (bắt buộc, độ dài, kiểu, mã danh mục), dùng chung cho đóng gói
  và nạp gói. Luật dạng docCode trả Warnings: đóng gói coi là lỗi như cũ, nạp gói chỉ cảnh báo.
- Logic thuần của `PackageSessionDomainService` (sh) nằm trong service dạng `public static` (`MatchSheetColumns`, `FindDocumentRow`,
  `GetCell`...), dùng chung giữa kiểm và dựng.
- Trạng thái cuối của phiên ghi bằng `ExecuteUpdate` có điều kiện `Status == RUNNING` / `BuildStatus == RUNNING`: người dùng huỷ giữa
  chừng thì job không đè lại.
- `PackageSessionCleanupJob` (2 giờ sáng) dọn phiên hết hạn và file trên MinIO.

> **Tiếp:** [08-module-luu-tru.md](08-module-luu-tru.md) — module lưu trữ: phông, nạp gói, hồ sơ, chuyên đề, kiểm tra tài liệu.
## Bảo quản (`Module/Archive`)

`PreservationEventService.Add` chỉ `Add` vào `KhoDbContext`, không `SaveChanges`: người gọi lưu sự kiện cùng lần lưu / transaction của
việc gây ra nó, việc lỗi thì sự kiện cũng không có. Loại sự kiện (mã PREMIS + nhãn) ở `PreservationEventConst`; thêm loại mới, không sửa
loại cũ. `FindByDossier` gom sự kiện của hồ sơ và văn bản của nó, mới → cũ; đối tượng văn bản ghi "Văn bản .<OrderNo>".

`FondsService`: phông / công trình / sưu tập (TT05 Đ4.1a) và phương án phân loại. Mọi thao tác ghi một `SaveChanges` kèm nhật ký
`ACTION_FONDS_UPDATE`, đóng phông ghi `ACTION_FONDS_CLOSE`.

- Tạo phông kèm nhóm "Chưa phân loại" (`IsSystem`), hai lần lưu trong một transaction vì nhóm cần Id phông (không có navigation).
- Phông đã có lần nộp thì khoá mã, loại phông và cơ quan hình thành (`2005`), vì lần nộp đã ghi phải giữ cơ quan nộp là cơ quan hình thành.
- Cơ quan hình thành bắt buộc với Phông, Công trình; Sưu tập luôn để trống. Chọn cơ quan mới phải đang hoạt động (`4003`); phông
  cũ giữ nguyên cơ quan đã ngừng nộp vẫn sửa được. Ngôn ngữ lưu chuỗi mã bảng mã `language` cách nhau dấu phẩy.
  `GET fonds/languages` trả danh mục mã ngôn ngữ (bảng mã đóng gói nhóm `language`) theo quyền xem phông, vì người lưu trữ
  không có quyền xem cấu hình đóng gói.
- Đóng phông là trạng thái cuối, không có mở lại; phông đóng vẫn sửa đặc tả và cây nhóm được. Phông còn lần nộp Đang xử lý thì chưa
  đóng được (`CoreErrorBackgroundTaskRunning`), vì tác vụ nạp không kiểm lại trạng thái phông.
- Cây nhóm tối đa 3 cấp, trả phẳng theo thứ tự hiển thị. Số không lưu: cấp 1 La Mã "II.", cấp 2 / 3 lấy thứ tự Ả Rập của cha
  ("2.1.", "2.1.1."). Lên / xuống chỉ trong cùng cha, đánh lại `SortOrder` cả nhóm anh em.
- Số liệu tính từ hồ sơ Đang lưu; lần nộp chỉ tính lần được cấp số. `CountGroupDossiers` (`2008`, `2009`) đếm mọi trạng thái vì
  hồ sơ Xem xét hủy vẫn thuộc nhóm.

| Service (nạp gói, hồ sơ, chuyên đề) | Việc |
|---|---|
| `ArchiveImportService` + `ArchivePackageReader` | Nhận ZIP SIP_hoso, tác vụ `ARCHIVE_IMPORT` đọc / kiểm (SHA-256, thẻ, luật giá trị, thời hạn 01), tách PDF, ghi hồ sơ vào nhóm "Chưa phân loại" |
| `ArchiveAipService` | Dựng AIP_hoso từ giá trị DB + PDF đã tách, PREMIS đủ sự kiện; khoá `ARCHIVE_AIP_{id}` |
| `ArchiveDossierService` | Cây kho, danh sách / chi tiết hồ sơ, văn bản của hồ sơ, URL tạm PDF / AIP, so trùng (kết quả so SHA-256, RECORDSTATUS gói khai, gợi ý, mã phụ tố dự kiến) và quyết Không tiếp nhận / Tiếp nhận thay thế / Tiếp nhận thêm phụ tố |
| `ArchiveEditService` | Sửa đặc tả hồ sơ (13 trường, lý do bắt buộc) / văn bản (chỉ trường "Cho sửa", lý do tùy), lịch sử sửa, xem trước + khôi phục, khung màn sửa văn bản, chuyển nhóm nhiều hồ sơ, đưa Cập nhật AIP vào tác vụ nền |
| `ArchiveDocumentService` | Tìm văn bản của hồ sơ Đang lưu: từ khoá + điều kiện theo kiểu trường (mỗi điều kiện một EXISTS), cột theo loại; trường danh mục hiện "mã · tên", trường nhiều giá trị ("01,02") khớp từng mã; `filter-fields` kèm danh sách mã của trường danh mục, `document-types` trả loại văn bản cho ô lọc |
| `DocumentFileLinkService` | Hồ sơ gốc (TT05 PL I, tài liệu liên kết): tệp tính là "có ở nhiều hồ sơ" khi cùng `Sha256` + phông ở ≥ 2 hồ sơ Đang lưu (hai văn bản cùng tệp trong MỘT hồ sơ thì không); đặt / đổi gốc lý do bắt buộc (`2301`–`2305`), hai người đặt cùng lúc thì người sau nhận `423`, ghi "metadata modification" cho MỌI văn bản trong nhóm, không bật `AipOutdated`. `Decide` Thay thế gọi `RemoveByOriginalDossier` (không `SaveChanges`) để gỡ khi hồ sơ gốc sang Xem xét hủy |
| `TopicService` | Chuyên đề (TT05 Đ35.1đ) chỉ tham chiếu hồ sơ qua `TopicDossier`, hồ sơ không đổi phông / nhóm; không ghi PREMIS, nhật ký `ACTION_TOPIC_UPDATE`. Gắn mới chỉ hồ sơ Đang lưu (`2203`, một hồ sơ sai là từ chối cả lượt); hồ sơ sang Xem xét hủy vẫn giữ tham chiếu và bỏ ra được; xoá chuyên đề xoá mềm cả tham chiếu |

- PDF `data/<docId>.pdf` phải khai trong `fileSec` của METS biểu diễn; không khai thì lỗi gói, vì không có mã băm để kiểm toàn vẹn.
- Một mã hồ sơ chỉ có một hồ sơ Đang lưu: unique index có lọc `IX_ArchiveDossier_FileCode_Active`. `Decide` Thay thế lưu hồ sơ cũ sang Xem xét
  hủy trước (một `SaveChanges` riêng trong cùng transaction) rồi mới đổi hồ sơ mới sang Đang lưu.
- `Decide` nhận `decision` 1 Không tiếp nhận / 2 Thay thế / 3 Thêm phụ tố (`2133` ngoài dải). Thêm phụ tố (CV 903 mục 3d): hồ sơ cũ giữ
  Đang lưu; hồ sơ mới đổi mã `<mã cũ>.<n>` (`FindSuffixFileCode`, n nhỏ nhất chưa có ở mọi trạng thái kể cả đã xoá), mọi văn bản đổi
  `DocId` + giá trị trường `docId` sang `<mã mới>.<số thứ tự>` (docCode giữ như gói), giữ Chưa phân loại, không ghi Lịch sử sửa; quá 100 ký
  tự `2134`, docId quá 25 `2135`. Đổi mã cùng lần lưu với sang Đang lưu; `ObjectKey` PDF giữ khoá cũ.
- Gợi ý của so trùng: Giống hết → Không tiếp nhận; gói khai `REPLACEMENT` / `SUPPLEMENT` → Thay thế; còn lại → Thêm phụ tố. RECORDSTATUS
  đọc từ `metsHdr` gốc vào cột `ArchiveDossier.RecordStatus`, giá trị ngoài 5 mã TT05 thì cảnh báo và coi như NEW.
- Tiếp nhận thay thế: hồ sơ mới vào đúng nhóm của hồ sơ cũ khi cùng phông (khác phông thì giữ Chưa phân loại), chuyên đề không chép. Quyết xong thì
  lần nộp của hồ sơ mới bớt một `PendingDuplicateCount`; Thay thế / Thêm phụ tố cộng thêm vào `DossierCount` / `DocumentCount`.
- Một lần nạp chạy một lúc (khoá `ARCHIVE_IMPORT`) để hai lần song song không cùng thấy "chưa trùng". Mã hồ sơ trùng hồ sơ Đang lưu
  thì hồ sơ mới Chờ xử lý trùng, chưa dựng AIP. MinIO chỉ gọi ngoài transaction: PDF tách trước, ghi DB lỗi thì xoá prefix `files/`.
- Chạy lại an toàn: lần nộp đã Thành công thì chỉ dựng AIP còn cũ; còn Đang xử lý thì xoá PDF lần trước rồi làm lại.
- Sửa đặc tả: một `SaveChanges` gồm giá trị, dòng `ArchiveEditLog`, sự kiện PREMIS "metadata modification", nhật ký và `AipOutdated`; kiểm giá trị
  bằng `PackageFieldValidator` (chỉ trường đổi + bắt buộc). Chỉ khi ĐỔI thời hạn mới so: hồ sơ không ngắn hơn văn bản dài nhất (`2143`),
  văn bản không dài hơn hồ sơ (`2144`); mã 07 Khác không so. Khôi phục đặt về giá trị cũ của lần đó và qua đủ kiểm như lần sửa.
- Chuyển nhóm: hồ sơ Đang lưu cùng phông sang nhóm nhỏ nhất hoặc Chưa phân loại (`2161`–`2166`), hồ sơ đã ở đích bỏ qua; mỗi hồ sơ một
  dòng `ArchiveEditLog` Chuyển nhóm, một dòng nhật ký; không ghi PREMIS, không đụng `AipOutdated` / `ModifiedDate` (nhóm không có trong AIP).
- AIP không dựng lại sau mỗi lần sửa: viên chức bấm Cập nhật AIP. Xuất gói (luồng sau) phải tự dựng lại nếu hồ sơ còn `AipOutdated`.

Lưu ý: mọi lần lưu sửa phải gán `ArchiveDossier.ModifiedDate` (kể cả khi cờ đã bật), vì `ArchiveAipService` chỉ tắt cờ khi mốc này
không đổi trong lúc dựng; bỏ gán thì lần sửa chen giữa lúc dựng bị mất cờ.
- Cơ quan (`AgencyService`): khoá mã / ký hiệu khi có lần nộp (`4002`), `GET agency/{id}/fonds` (tab Phông của cơ quan).

Bẫy: luồng giải nén `ZipArchiveEntry.Open()` không biết độ dài nên S3 từ chối ("Could not determine content length"); giải ra tệp tạm
rồi mới tải lên. Đừng tải thẳng luồng của entry.

Bẫy: DbSet `Fonds` trùng tên entity, nên trong `KhoDbContext` phải viết đầy đủ `kho.be.domain.Module.Archive.Entities.Fonds`;
đừng đổi tên DbSet khác khuôn số nhiều chỉ để né.
