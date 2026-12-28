# Module sử dụng: bản cấp cho độc giả

> **Phần 14** · trước: [13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md) · liên quan: [09-module-su-dung.md](09-module-su-dung.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-21 (KHO-KT-E).

Từ dòng phiếu đã duyệt ([13](13-module-phieu-yeu-cau.md)) cấp bản đọc, bản sao, bản sao có xác thực, gói DIP, bản giấy (TT05 Đ37, 40–43).
`UsageCopyService`, `UsageDipService`, `UsageCopySigningService` (báo bản sẵn sàng qua `UsageCopyService.NotifyCopiesReady`), job `UsageCopyPurgeJob`.

## Bảng `sudung.UsageCopy`

Mỗi dòng phiếu một bản (Kind 6 là của cả phiếu, `RequestItemId` / `DossierId` trống). Bản Lỗi được cấp lại trên chính dòng đó (đặt lại trạng thái), không sinh dòng mới.

| Kind | Khi nào có | Tệp |
|---|---|---|
| 1 Bản đọc | Lãnh đạo duyệt đợt của phiếu đọc (`ApproveBatch` gọi `SyncReadingCopies`) | Không lưu tệp |
| 2 Bản sao | Dòng sao số, không xác thực; viên chức bấm Cấp | `usage/copy/{id}.pdf` |
| 3 Bản sao có xác thực | Dòng sao số, có xác thực; Cấp → ký qua K02 | `{id}.pdf` chờ ký, `{id}-signed.pdf` |
| 4 Gói DIP | Dòng hình thức DIP; Dựng DIP → ký → Đóng gói | `{id}-auth.pdf`, `{id}-signed.pdf`, `{id}.zip` |
| 5 Bản giấy | Dòng định dạng giấy; viên chức ghi "Đã cấp" | Không |
| 6 Kết quả cung cấp thông tin | Kết quả phiếu `Kind` 3 được trả ([15](15-module-cung-cap-thong-tin.md)); không có dòng / hồ sơ | PDF kết quả hoặc bản đã ký |

Trạng thái: 1 Đang tạo, 2 Chờ ký, 3 Sẵn sàng, 4 Hết hạn, 5 Đã xoá, 6 Lỗi, 7 Chờ đóng gói. Ngoài task có thêm `SigningBatchId`,
`PackageObjectKey`, `Note` (ghi chú bản giấy). `AuthNo` có unique lọc `IS NOT NULL`.

## Luồng

- **Bản đọc**: `DownloadUntil = ReadUntil`, `PurgeDate = ReadUntil + READING_COPY_PURGE`. Đợt sau đặt lại `ReadUntil` thì mọi bản đọc chưa
  xoá của phiếu theo hạn mới. `OpenReadingCopy` đóng tên lưu trữ, trả luồng inline, ghi `AccessLog` hành động 4; không xét mức công bố.
- **Bản sao**: tác vụ nền cắt trang `FromPage–ToPage`, đóng tên lưu trữ, chữ "BẢN SAO" (TNR 10, góc trên phải trang đầu). Hạn tải =
  ngày duyệt dòng + `COPY_DOWNLOAD_DURATION`, `PurgeDate` = hạn tải + `READING_COPY_PURGE`.
- **Có xác thực**: như bản sao nhưng không đóng chữ: chữ ký số tự hiện bằng chữ "BẢN SAO" (Đ41.2) qua mẫu chữ ký kiểu 3 Bản sao có xác thực
  (`TemplateConst.KIND_COPY`, có sẵn một mẫu do seed tạo); trình ký bằng mẫu kiểu khác bị `3174`; ngược lại mẫu này không ký được tài liệu lưu trữ / văn bản hành chính (`5666`). Chữ nằm dưới khối chữ ký của bản gốc. `CreateSigningBatch`
  cấp `AuthNo` rồi gọi `ISystemSigningService.CreateBatch` với mẫu do FE chọn. `ApplyAsync` chép bản ký sang khoá riêng, ghi
  `SignedBy` / `SignedDate`, sang Sẵn sàng và báo độc giả; không `SaveChanges` (runner lưu).
- **DIP**: bước 1 cấp `AuthNo`, hạn tải, tạo tệp xác thực PDF/A 11 thông tin Đ42.2 → Chờ ký. Ký xong → Chờ đóng gói. Viên chức bấm Đóng gói
  → tác vụ nền dựng ZIP Phụ lục V qua `IPackageArchiveExternal`: tệp gốc nguyên byte (giữ chữ ký gốc), tệp xác thực đã ký ở
  `documentation/<mã phiếu>.pdf` như `FILE_ROLE_DIP_AUTH`. DIP luôn cả văn bản: lập phiếu dòng DIP có khoảng trang bị `3150`.
- **Thư**: phiếu nhận qua thư điện tử thì gửi link trang Phiếu của tôi, không đính tệp; thư lỗi chỉ ghi log.

- **Cấp lại** (`ReissueCopies`): bản Kind 3 / 4 đang Chờ ký mà tệp hoặc lô ký không dùng được thì tạo lại tệp, giữ `AuthNo`, bỏ
  `SigningBatchId`. Lô đang ký dở thì chặn `3175`. `ApplyAsync` chỉ nhận bản Chờ ký thuộc đúng lô (`3176`), nên lô cũ ký sau không ghi đè.

Số xác thực `XT-yyyy-nnnn` dùng chung cho Kind 3 và 4, cấp trong transaction có `sp_getapplock` (`AUTH_NO_LOCK_SQL`).

Lưu ý: `ApplyAsync` không lưu được nên không đóng gói DIP ngay lúc ký; vì thế có trạng thái 7 và nút Đóng gói riêng.

Bẫy: `SetPdfA()` của PDFsharp 6.2 bật luôn PDF/UA; vẽ chữ ngoài cây cấu trúc thì ném "DrawString issued outside of document
structure". Mọi `DrawString` của tệp xác thực phải nằm giữa `StructureBuilder.BeginElement` / `End`. Đừng bỏ `SetPdfA` để né lỗi.

## Phục vụ và xoá

- H1: mở bản đọc, tải, cấp bản mới, tác vụ nền đều kiểm hồ sơ Đang lưu ngay lúc chạy, không còn thì `3162`.
- `Download`: chỉ chủ phiếu, Kind 2/3/4, Sẵn sàng, còn hạn; tăng `DownloadCount`, không ghi `AccessLog`.
- Độc giả không thấy bản Lỗi, `ErrorText`, `SigningBatchId`.
- `UsageCopyPurgeJob` "30 1 * * *": Sẵn sàng quá hạn → Hết hạn; Hết hạn tới `PurgeDate` → xoá object, Đã xoá, `PurgedDate` (bản đọc
  ghi `PurgedDate = PurgeDate`). Xoá object lỗi thì để lại, hôm sau chạy lại.
- Tác vụ chốt (kể cả watchdog) mà bản còn Đang tạo thì `OnFinishedAsync` → `FailInterrupted` chốt Lỗi.

## Quyền, route, mã lỗi

| Route `api/v1/usage/copy` | Quyền |
|---|---|
| `GET read/{documentId}` (luồng inline), `GET {id}/download` (attachment) | `Request.Create` |
| `GET request/{requestId}` | `Copy.Issue`, `Request.Review`, `Request.Approve`, `Info.Approve`, `Request.Create` (độc giả chỉ phiếu mình) |
| `POST issue`, `reissue`, `dip`, `dip/package`, `signing-batch`, `paper` | `Copy.Issue` |

Tác vụ nền `USAGE_COPY_ISSUE`, `USAGE_DIP_BUILD` (cùng handler); thông báo `USAGE_COPY_READY`.

Mã lỗi 3161–3173: 3161 không thấy bản, 3162 tài liệu không còn phục vụ, 3163 không có phiếu đọc được duyệt, 3164 hết hạn đọc, 3165 dòng
không cấp được, 3166 đã có bản, 3167 bản chưa sẵn sàng, 3168 hết hạn tải, 3169 không trình ký được, 3170 không đóng gói được, 3171 không
chọn dòng, 3172 không tạo được bản cấp, 3173 dữ liệu sai (ghi chú dài, lô ký nhiều phiếu), 3175 không cấp lại được, 3176 lô ký đã bị thay.

Bẫy: in tên lưu trữ làm đổi byte nên chữ ký gốc trong bản sao thành không hợp lệ, runner lại chặn ký tệp đã có chữ ký. `AddArchiveName` gọi
`PdfSignatureFlattener.Flatten`: bỏ dữ liệu chữ ký, giữ hình khối (Đ40.2; chỉ DIP giữ chữ ký gốc, Đ42.1). Đừng bật "ký đè" cho mẫu để né lỗi.

Đã ký token thật 28/12: bản sao có xác thực, tệp xác thực và gói DIP đều Hợp lệ, B-LT; độc giả tải được.
