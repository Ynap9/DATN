# Đóng gói — dựng gói TT05 thành ZIP (Task 66)

> Cập nhật 2026-12-26. Luật gốc: [../plans/dong-goi-tt05.plan.md](../plans/dong-goi-tt05.plan.md) (mã C / D), thi công + bảng thuộc
> tính METS từng phần tử: [../plans/dong-goi-tt05-thi-cong-66.plan.md](../plans/dong-goi-tt05-thi-cong-66.plan.md). Đầu vào là phiên đã
> kiểm của [32](32-dong-goi-phien-kiem.md); bộ trường + thứ tự thẻ: [16](16-dong-goi-cau-hinh.md).

Phiên đã kiểm xong (`passed` / `warning` / `failed`) mà còn ≥ 1 gói không lỗi thì dựng được: mỗi gói không lỗi ra **1 ZIP** chứa đúng
1 thư mục gói (METS + EAD + schemas + data, AIP / DIP thêm PREMIS), lưu MinIO, trả link tải tạm.

## Dữ liệu — dùng cột sẵn của Task 65 + 2 cột mới

| Bảng | Cột |
|---|---|
| `PackageSession` | `BuildStatus` (`running` / `done` / `failed`), `BuildTotal` = số gói không lỗi, `BuildDone`, `BuildFailReason`, `FondsCode`, `RegistrationCode` (mã đăng ký nộp, chỉ SIP, trống được), `BuiltBy` (UserName người bấm), **mới** `ArchiveCode` / `ArchiveName` nvarchar(100) null (migration `Packaging/Add_PackageSession_Archive`) |
| `PackageDossier` | `PackageObjid`, `PackageObjectKey`, `PackageFileName`, `PackageSize`; gói dựng lỗi ghi nối vào `ErrorSummary` sau tiền tố "Dựng gói lỗi: " |

Lưu ý: Migration 2 cột **chưa** `database update` lên `SO_HOA_DB` (DB chung của nhóm), PM chạy khi merge.

## API — `api/packaging/session`, quyền `FUNCTION_PACKAGE_BUILD`

| API | Việc |
|---|---|
| `POST {id}/build` | `{fondsCode, archiveCode?, archiveName?, registrationCode?}` → trả tiến độ. Lỗi: không có phiên `706`; phiên chưa kiểm xong hoặc không còn gói không lỗi `710`; đang dựng `711`; `fondsCode` trống / > 50 ký tự / ngoài `[A-Za-z0-9_-]` `712`; cơ quan lưu trữ chỉ nhập một nửa hoặc > 100 ký tự `713`; mã đăng ký nộp > 100 ký tự `714`; không có server Hangfire queue `default` → `211` (kiểm trước khi đổi gì) |
| `GET {id}/build-progress` | `buildStatus`, `buildTotal`, `buildDone`, `buildFailReason`, `backgroundTaskId`, `backgroundTaskStatus` (như `progress` ở [32](32-dong-goi-phien-kiem.md)) |
| `GET {id}/packages` | Gói đã có ZIP: `packageCode`, `packageObjid`, `packageFileName`, `packageSize`, `downloadUrl` (link ký sẵn 1 giờ) |
| `GET {id}/result` (Task 65) | Trả thêm `fondsCode`, `archiveCode`, `archiveName`, `registrationCode` để FE điền sẵn form dựng lại |

`archiveCode` / `archiveName` được trim, chuỗi trắng coi như không nhập; nhập đủ cả hai thì AIP / DIP phát agent `ARCHIVIST`.

## Luồng

1. `Build` (`PackageSession.StartBuild`): kiểm điều kiện + giá trị, ghi `FondsCode`, `ArchiveCode`, `ArchiveName`, `BuiltBy`, đặt
   `running`, `BuildDone = 0`. Mọi gói `ResetBuild`: xoá 4 cột `Package*` và phần "Dựng gói lỗi" cũ trong `ErrorSummary`.
2. Lưu DB + audit "Dựng gói TT05", **rồi** `DeleteByPrefixAsync("packaging/{id}/packages/")` xoá ZIP lần trước, rồi mới tạo tác vụ
   nền `PACKAGE_BUILD` (xoá trước để không xoá nhầm ZIP tác vụ mới vừa tải lên). Tạo tác vụ lỗi → `FailBuild` + câu lỗi, ném lại.
3. `BuildFromJob` (handler `PackageBuildBackgroundTaskHandler`, queue `default`, tham số `{ SessionId }`, khoá `PACKAGE_SESSION:{id}`
   chung với kiểm phiên, tên "Dựng gói TT05 · phiên #id"): phiên không còn `running` thì thôi. Đọc bộ trường đủ 4 loại metadata (luôn sinh đủ 4 file `ead*.xsd`), đọc Excel của từng gói
   (cache theo file Excel), ghép cột lại bằng `MatchSheetColumns` (cùng hàm Task 65, kết quả trùng `MatchReport` khi cấu hình không đổi).
4. Mỗi gói: đọc lại `BuildStatus` từ DB, không còn `running` thì dừng (watchdog đã chốt). Dựng `PackageArchiveDto` →
   `IPackageArchiveExternal.BuildAsync` (callback `onStepDone` báo nhịp sống sau mỗi file tải xong và sau khi nén, gói ghi hình lớn
   không bị watchdog coi là chết) → `CompleteBuild`; lỗi thì `PackageDossier.FailBuild`, gói khác chạy tiếp. Mỗi gói xong
   `AddBuildProgress` + `SaveChanges` + báo tiến độ "Đã dựng x/y gói".
5. Hết: `done` nếu ≥ 1 gói có ZIP, không thì `failed` "Không dựng được gói nào, xem lỗi từng gói". Lỗi bất ngờ → `FailBuild` cả phiên.
   Tác vụ: `done` → Thành công, `ResultJson` = `{ SessionId, BuildTotal, BuildDone, FailedPackages }`, tin `PACKAGE_BUILD_DONE`;
   `failed` → Lỗi câu `BuildFailReason`, tin `PACKAGE_BUILD_FAILED` cho người chạy + mọi Admin. Không thử lại lỗi tạm (dựng lại tải
   ZIP mới cho cả gói đã xong). Tác vụ chốt mà phiên còn đang dựng (watchdog) → `FailBuild` cùng câu của tác vụ, đọc DB trước khi chốt.

`PackageArchiveExternal.BuildAsync` (thư mục tạm `%TEMP%/sh-package-{guid}/`, xoá trong `finally`):

- Tải PDF / ảnh / âm thanh từ MinIO bằng `DownloadToAsync` (ghi thẳng ra file, không nạp RAM), so lại SHA-256 với `Sha256` đã lưu
  lúc kiểm; lệch → gói lỗi.
- Ghi file theo thứ tự data → `EAD_*` → `EAD.xml` → schemas → hai PREMIS → `METS` đại diện → `METS` gốc (METS chứa checksum
  của file ghi trước nó), băm lại 100% file trên đĩa, nén `ZipFile.CreateFromDirectory`, `UploadPrivateAsync`
  `packaging/{id}/packages/{guid}.zip` (`application/zip`).

## Cây gói

| Đường dẫn | Loại gói |
|---|---|
| `METS.xml`, `metadata/descriptive/EAD.xml`, `schemas/` (8 file; AIP 10 file, thêm `METS.xsd` + `premis.xsd`; DIP 9 file, thêm `METS.xsd`) | mọi loại |
| Thư mục đại diện: `representations/rep1/`, riêng AIP là `representations/uuid-{UUID HOA}/` như gói Đồng Nai | |
| `rep1/METS.xml`, `rep1/metadata/descriptive/EAD_{DOC\|PIC\|MEDIA}_{DocKey}.xml`, `rep1/data/{DocKey}{đuôi}` | mọi loại |
| `metadata/preservation/PREMIS.xml`, `rep1/metadata/preservation/PREMIS_{tên thư mục đại diện}.xml` (hai file cùng nội dung) | AIP_hoso, AIP_tailieu, DIP |
| `documentation/{requestID}.pdf` (file xác thực người dùng đưa) | DIP |

Thư mục gói = `OBJID` đổi `:` thành `_`. `OBJID`: AIP `urn:{fondsCode}:uuid:{UUID HOA}`, SIP / DIP `uuid-{UUID HOA}`. Tên ZIP: SIP
`{số thứ tự}_{OBJID}.zip` (tr.238, 291), AIP `AIP_ho-so_{mã}.zip` / `AIP_tai-lieu_{mã}.zip` (như gói Đồng Nai), DIP `{OBJID}.zip`; khoá trên MinIO vẫn là
GUID nên tên trùng không đè nhau.

## Khuôn byte và XML

- UTF-8 không BOM, LF, thụt 4 cách, file XML kết thúc bằng `\n`. METS `standalone="yes"`, EAD `standalone="no"`, PREMIS không có
  `standalone`. Mốc giờ `yyyy-MM-ddTHH:mm:ss.fff+07:00`. `CHECKSUM` SHA-256 HOA; ID `uuid-{UUID HOA}`, file `ID-{UUID HOA}`.
- Ghi bằng `Storage/Base/PackageXmlBuilder` (StringBuilder), **không** `XmlWriter`: `XmlWriter` ghi `encoding="utf-8"` và `<x />` có
  cách, lệch byte gói mẫu. Thẻ trống ra `<x/>`; thuộc tính `null` thì bỏ, chuỗi rỗng vẫn ghi (`OTHERTYPE=""`).
- METS theo loại:

| | AIP_hoso | AIP_tailieu | SIP_hoso | SIP_tailieu | DIP |
|---|---|---|---|---|---|
| `TYPE` | Mixed | Collection | Mixed | Collection | MIXED |
| `PROFILE` gốc (đại diện: AIP như gốc, còn lại E-ARK-CSIP) | ra.ee IP | ra.ee IP | E-ARK-CSIP | E-ARK-CSIP | E-ARK-DIP |
| div rep1 | NORMALIZED | NORMALIZED | ORIGINAL | ORIGINAL | ORIGINAL |
| `amdSec` | digiprovMD → PREMIS | như trái | rỗng có ID | rỗng có ID | digiprovMD → PREMIS |
| agent rep1 | phần mềm, CREATOR / ORGANIZATION + fondsCode (+ ARCHIVIST) | như trái | CREATOR + fondsCode | như trái | DISSEMINATOR + requestID (+ ARCHIVIST) |

  Agent gốc mọi loại: `CREATOR / OTHER / SOFTWARE`, `name` = `Packaging:SoftwareName`, note `IDENTIFICATIONCODE` = fondsCode
  (AIP không ghi) + note `SOFTWARE VERSION`. `altRecordID SUBMISSIONAGREEMENT` chỉ có ở SIP: mã đăng ký nộp, trống thì mã gói. `LABEL` gốc = ô `title` cấp gói, DIP để `""`.
- EAD: bộ thẻ = trường seed của schema, ghi **nguyên ô** Excel. Thứ tự: SIP_hoso cấp gói + văn bản theo gói mẫu
  (`PackageBuildConst.SIP_HOSO_ELEMENT_ORDERS`), còn lại theo `SortOrder`.
- Schemas: 4 file `mets1_12.xsd`, `xlink.xsd`, `DILCISExtension*.xsd` là EmbeddedResource `Storage/Files/*.xsd` chép nguyên byte gói
  mẫu; 4 file `ead*.xsd` sinh theo bộ trường của đúng loại gói, khuôn byte gói mẫu, **không** xuống dòng cuối, thẻ theo `SortOrder`
  (không theo thứ tự EAD: `ead.xsd` gói mẫu khác thứ tự `EAD.xml`).
- PREMIS v3 ([11 §4](../dong-goi/11-premis-amdsec-structmap.md)): thẻ không tiền tố, khai cả `xmlns` mặc định lẫn `xmlns:premis`.
  Hai file cùng nội dung: 1 `representation`, mỗi file data 1 `file` (Doc / Pic / Media = ID file trong METS đại diện, digest chữ thường,
  size, mimetype), có `objectCategory`; 1 event (`transfer` AIP, `dissemination` DIP); tác nhân phần mềm và người đóng gói.
- `appsettings` `Packaging`: `SoftwareName` "Thi công số hoá", `SoftwareVersion` "1.0.0" (`IOptions<PackagingSettings>`).

## Sửa kèm của Task 65

- M2-G18: khối catch của `VerifyFromJob` đọc lại trạng thái; phiên đã `cancelled` (huỷ xoá file làm job đọc Excel lỗi) thì không `Fail`.
- M2-G19: `ObjectKey` file nguồn = `packaging/{id}/source/{Guid N}{đuôi}` thay số thứ tự, 2 đợt `files` song song không còn trùng khoá.

## Đã kiểm thực tế — 2026-11-28

Chạy BE thật trên LocalDB riêng + `s3rver` giả MinIO (MinIO dev đầy ổ), công cụ C# ngoài repo giải nén + kiểm:

- SIP_hoso dựng lại từ dữ liệu gói mẫu (66.10): cây, tên file, bộ thẻ + thứ tự thẻ mọi XML, thuộc tính METS trùng gói mẫu; 4 xsd chép +
  `ead.xsd` trùng byte; chỉ khác UUID, giờ, checksum, agent (giá trị hệ thống) và 3 lỗi gói mẫu đã sửa.
- Đủ 5 loại gói + phiên văn bản + ảnh: checksum trong 2 METS khớp 100%, METS qua `mets1_12.xsd`, EAD qua `ead*.xsd`, PREMIS qua
  `premis.xsd` v3 LOC (tải về chỉ để test), TYPE / PROFILE / OAIS / div rep1 / amdSec / ARCHIVIST / Documentation đúng bảng trên.
- `710`–`713`, `706`; dựng lại xoá ZIP cũ, bỏ trống cơ quan lưu trữ thì DB về null và gói mới không còn ARCHIVIST; Leader `403` cả
  3 API; xoá tay PDF trên kho → gói đó lỗi, gói kia vẫn có ZIP, `BuildDone` đủ; cả 2 gói lỗi → `failed`, dựng lại không nhân đôi lỗi;
  huỷ đúng lúc job kiểm đang đọc Excel → giữ `cancelled`; 2 đợt tải song song 191 file → 191 khoá khác nhau; không sót thư mục tạm.

- MinIO thật (Task 98, 2026-12-05, LocalDB `ZZTEST98`, màn thật + Chrome, bản build hạ link gói còn 3 phút): ZIP SIP_hoso 250 văn bản và DIP 3 văn bản
  tải qua link ký sẵn, giải nén đúng cây (DIP có PREMIS + `documentation/YC98001.pdf`), mọi `CHECKSUM` trong METS gốc + rep1 khớp file, data trùng
  `Sha256` lúc kiểm; link chưa ai mở quá hạn → `403 Request has expired`, mở lại tab "Gói đã đóng" → link mới tải được; Đóng gói lại → MinIO chỉ còn
  ZIP mới; không sót `%TEMP%/sh-package-*`.

Lưu ý: Link **đã tải một lần** vẫn tải được sau hạn vì Cloudflare trước MinIO lưu đệm theo nguyên URL (bẫy ở [14](14-ho-so-xoa-xuat.md#xuất-excel-chạy-nền)).

## Giới hạn đã biết

- Dựng tuần tự từng gói trong 1 job, mỗi gói tải hết file về đĩa tạm: gói ghi âm / ghi hình lớn cần đủ chỗ trống ở `%TEMP%`.
- Đổi cấu hình trường giữa lúc kiểm và lúc dựng thì job ghép cột theo cấu hình mới, có thể khác `MatchReport`: nên kiểm lại phiên.
- Ngoài phạm vi: `.fetch.txt`, sinh file xác thực DIP, chuyển PDF/A, ký số gói, chuyển SIP → AIP, nộp kho M3.
- FE: Task 79, màn Kiểm tra & đóng gói ([../../fe/architecture/17-man-kiem-tra-dong-goi.md](../../../fe/sh/architecture/17-man-kiem-tra-dong-goi.md)).

> **Tiếp:** [README.md](README.md) — mục lục nghiệp vụ.
