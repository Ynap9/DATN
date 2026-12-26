# Module lưu trữ

> **Phần 8/10** · trước: [07-module-nghiep-vu.md](07-module-nghiep-vu.md) · tiếp: [09-module-su-dung.md](09-module-su-dung.md) · mục lục: [README.md](README.md)

Service của module `Module/Archive` (bảo quản, nạp gói, hồ sơ, kiểm tra), nằm trên khuôn chung ở [03-applications.md](03-applications.md).

## Bảo quản (`Module/Archive`)

`PreservationEventService.Add` chỉ `Add` vào `KhoDbContext`, không `SaveChanges`: người gọi lưu sự kiện cùng lần lưu / transaction của
việc gây ra nó, việc lỗi thì sự kiện cũng không có. Loại sự kiện (mã PREMIS + nhãn) ở `PreservationEventConst`; thêm loại mới, không sửa
loại cũ. `FindByDossier` gom sự kiện của hồ sơ và văn bản của nó, mới → cũ; đối tượng văn bản ghi "Văn bản .<OrderNo>".

`FondsService`: phông / công trình / sưu tập (TT05 Đ4.1a) và phương án phân loại. Mọi thao tác ghi một `SaveChanges` kèm nhật ký
`ACTION_FONDS_UPDATE`, đóng phông ghi `ACTION_FONDS_CLOSE`.

- Tạo phông kèm nhóm "Chưa phân loại" (`IsSystem`), hai lần lưu trong một transaction vì nhóm cần Id phông (không có navigation).
- Mã phông là mã ngắn riêng của phông (`FondsConst.CODE_PATTERN` = `[A-Z0-9_]`), không phải mã định danh cơ quan: TT05 chỉ cho ví dụ
  `urn:G09:uuid:…` / `urn:Phong_BNV:uuid-…`, gói thật Đồng Nai ghi `P_BN` ở `IDENTIFICATIONCODE` của CREATOR trong khi mã hồ sơ dùng
  mã cơ quan `BN25`. Dữ liệu test theo khuôn này: phông Chi cục Biển `P_H49_24` (mã hồ sơ vẫn `H49.24…`).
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
| `ArchiveImportService` | Nhận ZIP SIP_hoso, tác vụ `ARCHIVE_IMPORT` đọc / kiểm (SHA-256, thẻ, luật giá trị, thời hạn 01), tách PDF, ghi hồ sơ vào nhóm "Chưa phân loại" |
| `ArchiveAipService` | Dựng AIP_hoso / AIP_tailieu theo `Kind` từ giá trị DB + PDF đã tách, PREMIS đủ sự kiện, niêm phong bằng dấu thời gian; khoá `ARCHIVE_AIP_{id}`; mỗi hồ sơ giữ gói đầu tiên + gói mới nhất |
| `ArchiveDossierService` | Cây kho, danh sách / chi tiết hồ sơ, văn bản của hồ sơ, URL tạm PDF / AIP, so trùng (kết quả so SHA-256, RECORDSTATUS gói khai, gợi ý, mã phụ tố dự kiến) và quyết Không tiếp nhận / Tiếp nhận thay thế / Tiếp nhận thêm phụ tố |
| `ArchiveEditService` | Sửa đặc tả hồ sơ (bộ trường SIP theo `Kind`: hồ sơ 13 trường, gói tài liệu tiêu đề / nguồn / ghi chú; trường ngoài bộ giữ nguyên; lý do bắt buộc) / văn bản (chỉ trường "Cho sửa", lý do tùy), lịch sử sửa, xem trước + khôi phục, khung màn sửa văn bản, chuyển nhóm nhiều hồ sơ, đưa Cập nhật AIP vào tác vụ nền |
| `ArchiveDocumentService` | Tìm văn bản của hồ sơ Đang lưu: từ khoá + điều kiện theo kiểu trường (mỗi điều kiện một EXISTS), cột theo loại; trường danh mục hiện "mã · tên", trường nhiều giá trị ("01,02") khớp từng mã; `filter-fields` kèm danh sách mã của trường danh mục, `document-types` trả loại văn bản cho ô lọc |
| `DocumentFileLinkService` | Hồ sơ gốc (TT05 PL I, tài liệu liên kết): tệp tính là "có ở nhiều hồ sơ" khi cùng `Sha256` + phông ở ≥ 2 hồ sơ Đang lưu (hai văn bản cùng tệp trong MỘT hồ sơ thì không); đặt / đổi gốc lý do bắt buộc (`2301`–`2305`), hai người đặt cùng lúc thì người sau nhận `423`, ghi "metadata modification" cho MỌI văn bản trong nhóm, không bật `AipOutdated`. `Decide` Thay thế gọi `RemoveByOriginalDossier` (không `SaveChanges`) để gỡ khi hồ sơ gốc sang Xem xét hủy |
| `TopicService` | Chuyên đề (TT05 Đ35.1đ) chỉ tham chiếu hồ sơ qua `TopicDossier`, hồ sơ không đổi phông / nhóm; không ghi PREMIS, nhật ký `ACTION_TOPIC_UPDATE`. Gắn mới chỉ hồ sơ Đang lưu (`2203`, một hồ sơ sai là từ chối cả lượt); hồ sơ sang Xem xét hủy vẫn giữ tham chiếu và bỏ ra được; xoá chuyên đề xoá mềm cả tham chiếu |

- Mã hồ sơ lấy `fileCode` của EAD.xml. `altRecordID` của METS theo TT05 là mã đăng ký yêu cầu nộp (gói mẫu FPT lại ghi mã hồ sơ): khớp mã hồ sơ
  hoặc mã đăng ký của lần nộp (đường thu nộp truyền vào `ArchivePackageReadContext.RegistrationCode`) là đúng, khác cả hai hoặc thiếu thì chỉ cảnh báo.
- PDF `data/<docId>.pdf` phải khai trong `fileSec` của METS biểu diễn; không khai thì lỗi gói, vì không có mã băm để kiểm toàn vẹn.
- Một mã hồ sơ chỉ có một hồ sơ Đang lưu: unique index có lọc `IX_ArchiveDossier_FileCode_Active`. `Decide` Thay thế lưu hồ sơ cũ sang Xem xét
  hủy trước (một `SaveChanges` riêng trong cùng transaction) rồi mới đổi hồ sơ mới sang Đang lưu. Cùng lần lưu đó thêm dòng Trùng lặp vào danh mục
  hết giá trị (`DisposalListService.AddForDuplicate`, xem [11-module-huy.md](11-module-huy.md)).
- `Decide` nhận `decision` 1 Không tiếp nhận / 2 Thay thế / 3 Thêm phụ tố (`2133` ngoài dải). Thêm phụ tố (CV 903 mục 3d): hồ sơ cũ giữ
  Đang lưu; hồ sơ mới đổi mã `<mã cũ>.<n>` (`FindSuffixFileCode`, n nhỏ nhất chưa có ở mọi trạng thái kể cả đã xoá), mọi văn bản đổi
  `DocId` + giá trị trường `docId` sang `<mã mới>.<số thứ tự>` (docCode giữ như gói), giữ Chưa phân loại, không ghi Lịch sử sửa; quá 100 ký
  tự `2134`, docId quá 25 `2135`. Đổi mã cùng lần lưu với sang Đang lưu; `ObjectKey` PDF giữ khoá cũ. Phần đổi mã nằm ở `ApplySuffixFileCode`,
  bước tiếp nhận thu nộp gọi lại cho hồ sơ Chờ duyệt.
- So trùng (`GET {id}/duplicate`) mở cho cả `Function.ThuNop.Receive`; `Undecided` đúng khi hồ sơ Chờ xử lý trùng hoặc hồ sơ thu nộp Chờ duyệt
  chưa ghi lựa chọn, gợi ý và mã phụ tố dự kiến chỉ tính khi chưa quyết. `CanViewInternal` gồm cả `Receive` để viên chức tiếp nhận mở văn bản / PDF
  của hồ sơ Chờ duyệt.
- So tệp của so trùng tính mọi phiên bản (`ArchiveDocumentVersion`), vì ký lại / gia hạn dấu thời gian đổi mã băm bản hiện hành; so mỗi bản hiện
  hành thì gói nộp lại y hệt bị coi là khác.
- Gợi ý của so trùng: Giống hết → Không tiếp nhận; gói khai `REPLACEMENT` / `SUPPLEMENT` → Thay thế; còn lại → Thêm phụ tố. RECORDSTATUS
  đọc từ `metsHdr` gốc vào cột `ArchiveDossier.RecordStatus`, giá trị ngoài 5 mã TT05 thì cảnh báo và coi như NEW.
- Tiếp nhận thay thế: hồ sơ mới vào đúng nhóm của hồ sơ cũ khi cùng phông (khác phông thì giữ Chưa phân loại), chuyên đề không chép. Quyết xong thì
  lần nộp của hồ sơ mới bớt một `PendingDuplicateCount`; Thay thế / Thêm phụ tố cộng thêm vào `DossierCount` / `DocumentCount`.
- Một lần nạp chạy một lúc (khoá `ARCHIVE_IMPORT`) để hai lần song song không cùng thấy "chưa trùng". Mã hồ sơ trùng hồ sơ Đang lưu
  thì hồ sơ mới Chờ xử lý trùng, chưa dựng AIP. MinIO chỉ gọi ngoài transaction: PDF tách trước, ghi DB lỗi thì xoá prefix `files/`.
- Chạy lại an toàn: lần nộp đã Thành công thì chỉ dựng AIP còn cũ; còn Đang xử lý thì xoá PDF lần trước rồi làm lại.
- Sửa đặc tả: một `SaveChanges` gồm giá trị, dòng `ArchiveEditLog`, sự kiện PREMIS "metadata modification", nhật ký và `AipOutdated`; kiểm giá trị
  bằng `PackageConfigService.ValidateFields` (chỉ trường đổi + bắt buộc). Chỉ khi ĐỔI thời hạn mới so: hồ sơ không ngắn hơn văn bản dài nhất (`2143`),
  văn bản không dài hơn hồ sơ (`2144`); mã 07 Khác không so. Khôi phục đặt về giá trị cũ của lần đó và qua đủ kiểm như lần sửa.
- Chuyển nhóm: hồ sơ Đang lưu cùng phông sang nhóm nhỏ nhất hoặc Chưa phân loại (`2161`–`2166`), hồ sơ đã ở đích bỏ qua; mỗi hồ sơ một
  dòng `ArchiveEditLog` Chuyển nhóm, một dòng nhật ký; không ghi PREMIS, không đụng `AipOutdated` / `ModifiedDate` (nhóm không có trong AIP).
- AIP không dựng lại sau mỗi lần sửa: viên chức bấm Cập nhật AIP; bấm Tải AIP khi gói đang cũ thì FE cập nhật rồi mới tải. Cấu trúc gói, niêm phong: [12-goi-aip-dong-nai.md](../../sh/dong-goi/12-goi-aip-dong-nai.md).
- `PreservationEvent.EventId` là mã ghi ra PREMIS nên giữ nguyên qua các lần dựng. `AipSealedDate` trống là gói chưa niêm phong, vẫn cho Cập nhật AIP.
- Nạp gói chỉ nhận `OAISPACKAGETYPE` SIP (METS không khai thì coi là SIP); gói AIP / DIP báo lỗi rõ.

Lưu ý: mọi lần lưu sửa phải gán `ArchiveDossier.ModifiedDate` (kể cả khi cờ đã bật), vì `ArchiveAipService` chỉ tắt cờ khi mốc này
không đổi trong lúc dựng; bỏ gán thì lần sửa chen giữa lúc dựng bị mất cờ.
- Cơ quan (`AgencyService`): khoá mã / ký hiệu khi có lần nộp (`4002`), `GET agency/{id}/fonds` (tab Phông của cơ quan).

Bẫy: luồng giải nén `ZipArchiveEntry.Open()` không biết độ dài nên S3 từ chối ("Could not determine content length"); giải ra tệp tạm
rồi mới tải lên. Đừng tải thẳng luồng của entry.

Bẫy: DbSet `Fonds` trùng tên entity, nên trong `KhoDbContext` phải viết đầy đủ `kho.be.domain.Module.Archive.Entities.Fonds`;
đừng đổi tên DbSet khác khuôn số nhiều chỉ để né.

## Kiểm tra tài liệu (`IntegrityCheckService`, TT05 Đ29)

Kế hoạch năm theo phông (một năm một kế hoạch, `2401`; lưu Id phông), đợt kiểm một phông trong kế hoạch, lỗi từng hồ sơ / văn bản,
biên bản PL7_01. Route `api/v1/archive/integrity`, quyền `Integrity.View` / `Integrity.Update`, nhật ký `ACTION_INTEGRITY_CHECK_UPDATE`.

- Cờ "Chưa kiểm / Quá 3 năm" (Đ29.2) chỉ cảnh báo: năm nay − năm đợt Hoàn thành gần nhất ≥ 3. Không chặn lập kế hoạch hay chạy kiểm.
- `StartRun` ghi đợt Đang kiểm rồi `Enqueue` tác vụ `INTEGRITY_CHECK` (queue export, khoá `INTEGRITY_CHECK_<fondsId>`); đưa vào tác vụ lỗi
  thì chốt đợt Lỗi để không chặn lần sau. Gửi lại cùng `RequestId` trả đợt cũ.
- `CheckFromJob` kiểm hồ sơ Đang lưu + Xem xét hủy theo Id tăng dần: còn tệp, SHA-256 băm theo luồng, gói AIP (chưa dựng / thiếu tệp,
  mã băm ZIP so `AipSha256`, niêm phong nêu đúng tệp khác hoặc mất), dữ liệu chủ theo lược đồ AIP của `Kind` (chỉ bắt buộc / sai kiểu) + số văn bản / tổng số trang. Mỗi hồ sơ một `SaveChanges`
  (lỗi, số đếm, `LastDossierId`), không transaction cả đợt.
- Văn bản lỗi tệp, gói AIP sai mã băm / niêm phong ghi PREMIS "fixity check" thất bại; các lỗi đó và thiếu gói AIP bật `AipOutdated`; hồ sơ không lỗi nào ghi một sự kiện "fixity check" thành công. Đợt có lỗi thì báo
  `INTEGRITY_CHECK_ERRORS` cho vai trò có `Integrity.Update` (kể cả cấp qua key cha) và quản trị.
- Khắc phục chỉ ghi nhận (ghi chú bắt buộc `2406`, một lần `2407`), không tự sửa dữ liệu. Đề xuất và biên bản chỉ khi Hoàn thành (`2405`).
- Biên bản dựng mỗi lần tải qua `IFormTemplateService.Render`: mỗi lỗi một dòng (tên tệp + địa chỉ lưu trữ, câu lỗi, trạng thái xử lý).

Lưu ý: lỗi tạm thời (MinIO, mạng) ném ra để khung tác vụ thử lại; lần sau bỏ các hồ sơ có Id ≤ `LastDossierId` nên không ghi lỗi trùng.
Tác vụ chốt Lỗi (kể cả watchdog) thì `OnFinishedAsync` → `FailInterrupted` chốt đợt Lỗi, lỗi đã ghi vẫn giữ.

Bẫy: sau mỗi hồ sơ phải detach mọi entity đã lưu trừ đợt kiểm, không thì phông hàng nghìn hồ sơ làm ChangeTracker phình và `SaveChanges`
chậm dần. Đừng bỏ vòng detach để "gọn code".

## Sổ phương tiện lưu trữ (`StorageMedium`, KHO-BQ-D)


`StorageMediumService` (`Module/Archive`): sổ thiết bị chứa dữ liệu số của kho (TT05 Đ30.4, NĐ 113 Đ18.2b–c). Kho chỉ số hoá nên
sổ chỉ có thiết bị / vật mang tin, không có kho giấy. Mỗi thao tác ghi một `SaveChanges`, không transaction.

### Entity `baoquan.StorageMedium`

| Trường | Ý nghĩa |
|---|---|
| `Code` | Mã, unique có lọc `[Deleted] = 0` (xoá rồi dùng lại mã được) |
| `Type` | 1 Ổ cứng máy chủ · 2 Mảng lưu trữ · 3 Băng từ · 4 Đĩa quang · 5 Khác |
| `Purpose` | 1 Lưu chính · 2 Sao lưu |
| `CapacityGb` | `decimal(18,2)`, FE hiện TB từ 1000 GB |
| `InUseDate` | Ngày đưa vào sử dụng, chỉ lưu ngày |
| `DurabilityYears` / `DurabilityEndDate` | Phải có ít nhất một; có cả hai thì **ngày hết độ bền thắng** |
| `Status` | 1 Đang dùng · 2 Đã chuyển đổi · 3 Ngừng dùng |
| `ReplacedById`, `ConvertedDate` | Chỉ ghi khi sang Đã chuyển đổi; Id thuần, không FK |

Hằng ở `StorageMediumConst` (shared/Constants/Archive). Migration `Add_StorageMedium` chỉ tạo bảng này.

### Hạn chuyển đổi

```text
hạn = (DurabilityEndDate ?? InUseDate + DurabilityYears năm) − 1 năm
cờ (chỉ Đang dùng): hạn < hôm nay → 2 Quá hạn (đỏ); hạn < hôm nay + 6 tháng → 1 Sắp tới hạn (vàng); còn lại 0
```

Không lưu cột hạn: `FindPaging` tính lại bằng `let` trong LINQ (SQL dịch được `DATEADD`) để lọc `Deadline`, `Fill` tính lại trong bộ
nhớ cho từng dòng. Hai chỗ phải cùng công thức; sửa công thức thì sửa cả hai. Chỉ tô màu trên màn, không thông báo, không job.

### Luật trạng thái và xoá

| Việc | Luật |
|---|---|
| `ChangeStatus` | Chỉ từ Đang dùng; đích Đã chuyển đổi hoặc Ngừng dùng, cả hai là trạng thái cuối |
| Sang Đã chuyển đổi | Bắt buộc `ReplacedById` + `ConvertedDate`; thay thế phải là phương tiện khác, đang dùng; ngày trong [`InUseDate`, hôm nay] |
| Sang Ngừng dùng | Bỏ qua `ReplacedById` / `ConvertedDate` gửi lên |
| `Update` | Sửa thông tin ở mọi trạng thái (sửa nhầm), không đổi trạng thái; không cho `InUseDate` muộn hơn `ConvertedDate` |
| `Delete` (mềm) | Chặn khi Đã chuyển đổi hoặc đang là `ReplacedById` của phương tiện khác; muốn bỏ thì chuyển Ngừng dùng |

Mã thay thế đọc bằng `IgnoreQueryFilters` để lịch sử không mất mã kể cả dòng đã xoá mềm.

### API `api/v1/archive/storage-medium`

| Method | Đường dẫn | Quyền |
|---|---|---|
| GET | `/` (`keyword`, `type`, `status`, `deadline`, phân trang) · `/{id}` · `/in-use` (ô chọn thay thế) | `Function.BaoQuan.StorageMedium.View` |
| POST / PUT / DELETE | `/` · `/{id}` · `/{id}/status` · `/{id}` | `Function.BaoQuan.StorageMedium.Update` |

Menu `Menu.BaoQuan.StorageMedium` dưới `Menu.BaoQuan`. Không sửa `SeedRolePermission`: luật sẵn có cho Viên chức lưu trữ mọi Function
Bảo quản và Lãnh đạo mọi `.View` Bảo quản tự cấp key mới. Nhật ký: `ACTION_STORAGE_MEDIUM_UPDATE`, loại Create / Update / Delete.

### Mã lỗi

| Mã | Khi |
|---|---|
| 2431 | Không tìm thấy |
| 2432 | Trùng mã |
| 2433 | Thiếu cả độ bền lẫn ngày hết độ bền |
| 2434 | Sang Đã chuyển đổi thiếu phương tiện thay thế hoặc ngày |
| 2435 | Xoá phương tiện đã chuyển đổi hoặc đang là thay thế |
| 2436 | Thay thế là chính nó / không có / không Đang dùng, hoặc ngày chuyển đổi ngoài khoảng |
| 2437 | Đổi trạng thái phương tiện không còn Đang dùng |
| 2438 | Thiếu mã, tên hoặc ngày đưa vào sử dụng |

Lỗi chung 400 cho loại / mục đích lạ, dung lượng âm, độ bền ngoài 1–1000 năm, ngày hết độ bền không sau ngày dùng, chữ quá dài.

### Đã kiểm

Harness 58/58 trên LocalDB riêng (quyền mặc định, kiểm đầu vào, cờ hạn kể cả biên hạn = hôm nay, lọc SQL, đổi trạng thái, xoá,
nhật ký). HTTP trên 5275: 15 lời gọi đủ mã lỗi và đường thành công. Chưa kiểm: gọi bằng tài khoản Lãnh đạo qua HTTP (mới kiểm ở
service), migration chưa áp KHO_DB.

> **Tiếp:** [08-2-luu-tru-sao-luu.md](08-2-luu-tru-sao-luu.md) — sao lưu 2 bộ, khoá ghi, sự cố và phục hồi, xuất lịch sử hồ sơ; sau đó [09-module-su-dung.md](09-module-su-dung.md).
