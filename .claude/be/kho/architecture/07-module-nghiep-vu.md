# Module nghiệp vụ

> **Phần 7/7** · trước: [06-conventions.md](06-conventions.md) · mục lục: [README.md](README.md)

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
- Chỗ chờ module văn bản lưu trữ: `DocumentCount` ở danh sách trả 0, `FieldHasData` trả `false` (mã / kiểu trường nội bộ đổi được, xoá được).
  Khi có bảng giá trị văn bản thì điền hai chỗ này.

Lưu ý: so trùng mã trường không phân biệt hoa thường (khớp collation của DB), nên `docid` cũng trùng `docId` và trả `4103`.

## Đóng gói (`Module/Packaging`)

Luật TT05 giữ y sh, nguồn ở [../../sh/dong-goi/README.md](../../sh/dong-goi/README.md). Không đổi luật nào khi chưa có nguồn.

| Service | Việc |
|---|---|
| `PackageConfigService` | Loại gói, trường theo lược đồ, xuất Excel mẫu, cấu hình kiểm |
| `PackageSessionService` | Tạo phiên, tải thư mục, chạy kiểm (`PACKAGE_VERIFY`), kết quả và danh sách văn bản, huỷ |
| `PackageBuildService` | Dựng gói (`PACKAGE_BUILD`), tiến độ, danh sách ZIP kèm link tải |

- Logic thuần của `PackageSessionDomainService` (sh) nằm trong service dạng `public static` (`MatchSheetColumns`, `FindDocumentRow`,
  `GetCell`...), dùng chung giữa kiểm và dựng.
- Trạng thái cuối của phiên ghi bằng `ExecuteUpdate` có điều kiện `Status == RUNNING` / `BuildStatus == RUNNING`: người dùng huỷ giữa
  chừng thì job không đè lại.
- `PackageSessionCleanupJob` (2 giờ sáng) dọn phiên hết hạn và file trên MinIO.

## Bảo quản (`Module/Archive`)

`PreservationEventService.Add` chỉ `Add` vào `KhoDbContext`, không `SaveChanges`: người gọi lưu sự kiện cùng lần lưu / transaction của
việc gây ra nó, việc lỗi thì sự kiện cũng không có. Loại sự kiện (mã PREMIS + nhãn) ở `PreservationEventConst`; thêm loại mới, không sửa
loại cũ. `FindByDossier` gom sự kiện của hồ sơ và văn bản của nó, mới → cũ; nhãn đối tượng văn bản chờ bảng văn bản lưu trữ để ghi số thứ tự.

`FondsService`: phông / công trình / sưu tập (TT05 Đ4.1a) và phương án phân loại. Mọi thao tác ghi một `SaveChanges` kèm nhật ký
`ACTION_FONDS_UPDATE`, đóng phông ghi `ACTION_FONDS_CLOSE`.

- Tạo phông kèm nhóm "Chưa phân loại" (`IsSystem`), hai lần lưu trong một transaction vì nhóm cần Id phông (không có navigation).
- Cơ quan hình thành bắt buộc với Phông, Công trình; Sưu tập luôn để trống. Chọn cơ quan mới phải đang hoạt động (`4003`); phông
  cũ giữ nguyên cơ quan đã ngừng nộp vẫn sửa được. Ngôn ngữ lưu chuỗi mã bảng mã `language` cách nhau dấu phẩy.
- Đóng phông là trạng thái cuối, không có mở lại; phông đóng vẫn sửa đặc tả và cây nhóm được.
- Cây nhóm tối đa 3 cấp, trả phẳng theo thứ tự hiển thị. Số không lưu: cấp 1 La Mã "II.", cấp 2 / 3 lấy thứ tự Ả Rập của cha
  ("2.1.", "2.1.1."). Lên / xuống chỉ trong cùng cha, đánh lại `SortOrder` cả nhóm anh em.
- Chỗ chờ bảng hồ sơ / lần nộp: `HasAccession` (khoá mã, `2005`), `FindFondsStatistics` (năm, số hồ sơ, tổng văn bản, số lần nộp),
  `FindGroupDossierCounts`, `CountGroupDossiers` (`2008`, `2009`) đang trả `false` / rỗng / 0. Khi có bảng thì chỉ thay thân các hàm này.

Bẫy: DbSet `Fonds` trùng tên entity, nên trong `KhoDbContext` phải viết đầy đủ `kho.be.domain.Module.Archive.Entities.Fonds`;
đừng đổi tên DbSet khác khuôn số nhiều chỉ để né.
