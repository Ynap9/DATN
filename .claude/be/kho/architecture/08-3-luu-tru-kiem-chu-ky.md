# Lưu trữ: kiểm chữ ký số định kỳ, gia hạn dấu thời gian lưu trữ, phiên bản văn bản

> **Phần 8.3 của module lưu trữ** · trước: [08-2-luu-tru-sao-luu.md](08-2-luu-tru-sao-luu.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-22 (KHO-BQ-C, NĐ 113 Đ16.6, Đ18.2, ETSI EN 319 142-1 PAdES-B-LTA).

## Lượt kiểm (`SignatureCheckService`, `baoquan.SignatureCheckItem`)

Một lượt = một tác vụ nền `SIGNATURE_CHECK` (khoá độc quyền `SIGNATURE_CHECK`, không có bảng lượt). Tạo bằng "Kiểm ngay"
(`Signature.Update`) hoặc job tháng `SignatureCheck` (`0 2 2 * *`, tạo dưới tên `system`; đang có lượt thì bỏ qua kỳ đó).

- Duyệt văn bản PDF của hồ sơ Đang lưu theo Id, tải tệp hiện hành, gọi `ISignatureValidatorExternal.ValidateAsync(pdf, online: true,
  lastOnly: false)`. Lỗi tải / đọc một tệp: dòng "Lỗi đọc tệp" rồi đi tiếp. Lưu theo nhóm 50 văn bản; lần thử lại của tác vụ xoá
  kết quả dở rồi kiểm lại từ đầu.
- Mỗi chữ ký một dòng; văn bản không chữ ký một dòng "Không có chữ ký". Dòng không xoá mềm, giữ mọi lượt (vết kiểm tra).
- Trạng thái (`SignatureCheckConst`, số nhỏ là nặng hơn): 1 Bị thu hồi > 2 Không hợp lệ > 3 Hết hạn bảo vệ > 4 Sắp hết hạn bảo vệ
  (còn ≤ `SIGNATURE_EXPIRY_WARNING` ngày lịch, tính theo ngày Việt Nam) > 5 Không xác định > 6 Hợp lệ; 7 Không có chữ ký, 8 Lỗi đọc tệp.
- Chữ ký được xét tại lúc ký (giờ dấu thời gian), không xét theo hôm nay. Bị thu hồi chỉ khi điều kiện hiệu lực FAIL (thu hồi trước lúc
  ký); thu hồi sau lúc ký mà tệp có bằng chứng thì vẫn Hợp lệ, đúng PAdES.
- "Hạn bảo vệ" (`ProtectedUntilUtc` của bộ kiểm) là hạn chứng thư TSA của dấu thời gian mới nhất phủ chữ ký. Tệp có bằng chứng (B-LT /
  B-LTA) thì chỉ xét hạn này, chứng thư người ký hết hạn không sao; tệp chưa có bằng chứng thì lấy ngày sớm hơn giữa hạn chứng thư người
  ký và hạn bảo vệ. Hết / sắp hết hạn bảo vệ thì gia hạn dấu thời gian lưu trữ.
- Hết lượt: có dòng trạng thái 1–4 thì một thông báo `SIGNATURE_CHECK_WARNING` (số từng loại, RefId = id tác vụ) tới người có
  `Signature.Update` kèm Admin. Không xác định không vào thông báo (máy không ra mạng hỏi OCSP thì ra trạng thái này, không phải lỗi).

## Gia hạn dấu thời gian lưu trữ và phiên bản

Không ký đè chữ ký mới lên văn bản. Theo PAdES-B-LTA, kho nối vào tệp (cập nhật tăng dần, byte cũ giữ nguyên, TT05 Đ26.2) bằng chứng
kiểm tra (/DSS: chứng thư, OCSP, CRL của mọi chữ ký và dấu thời gian đã có) và một dấu thời gian tài liệu (`/DocTimeStamp`,
`ETSI.RFC3161`) phủ cả tệp. Chữ ký cũ được xét tại lúc ký nhờ bằng chứng; dấu mới chứng minh bằng chứng có trước hạn chứng thư TSA cũ.
Hết hạn bảo vệ lần nữa thì gia hạn tiếp, mỗi lần thêm một dấu.

- `StartArchiveTimestamp` (tối đa 200 văn bản, hồ sơ Đang lưu, tệp PDF, không ở lô ký chưa xong 2487) tạo tác vụ nền `ARCHIVE_TIMESTAMP`
  (khoá độc quyền `ARCHIVE_TIMESTAMP`, `RequestId` bấm lại trả tác vụ cũ), trả id tác vụ. Cần `Signature.Update`, không cần quyền ký vì
  không dùng chứng thư cá nhân.
- `RunArchiveTimestampFromTask` mỗi văn bản: tải tệp → `IArchiveTimestampExternal.ApplyAsync` (gom bằng chứng từng chữ ký / dấu, lỗi gom
  chỉ ghi log; xin token TSA theo SHA-256 phần ByteRange) → ghi bản mới `_v{n}`, tệp cũ sang `ArchiveDocumentVersion` lý do 3 "Gia hạn dấu
  thời gian", cập nhật `ObjectKey` / `FileSize` / `Sha256`, bật `AipOutdated`, PREMIS `digital signature generation`, rồi `SaveChanges`.
  Lỗi một văn bản: bỏ thay đổi, đếm lỗi, đi tiếp; kết quả tác vụ `DoneCount` / `ErrorCount` / vài lỗi đầu.
- Ký lại cũ (lý do 2) không còn đường vào, giữ hằng để đọc phiên bản của dữ liệu cũ. Ký số lần đầu vẫn qua lô ký K02.
- `ArchiveDocumentService.FindDocumentVersions` (phiên bản là của văn bản nên ở service văn bản; route vẫn dưới `signature-check`): mới nhất trước, dòng hiện hành (`VersionId` null) rồi các tệp cũ. Dòng `ArchiveDocumentVersion` n lưu tệp cũ kèm lý do,
  ngày, người của lần thay nó, nên đó là thông tin của phiên bản n+1; phiên bản 1 là "Nạp gói" với ngày, người tạo văn bản.
  `FindVersionFileUrl`: URL tạm mở PDF phiên bản cũ, ghi `AccessLog` hành động 1 như mở văn bản. Hai API này theo `Archive.View`.

## API `api/v1/archive/signature-check`

| API | Quyền | Việc |
|---|---|---|
| `POST run` | Signature.Update | Kiểm ngay (`RequestId` bấm lại trả lượt cũ, không ghi AuditLog lần nữa) |
| `GET run/latest` · `run/{id}` · `run/paging` | Signature.View | Lượt gần nhất (null nếu chưa kiểm; `succeededOnly=true` chỉ lấy lượt đã xong) / một lượt kèm số liệu 8 trạng thái / danh sách lượt |
| `GET run/{id}/item/paging` | Signature.View | Dòng kết quả, nặng nhất trước; lọc `status` (lặp lại được), `fondsId`, `keyword` (mã hồ sơ, mã văn bản, trích yếu, tên tệp, người ký). Kèm `openBatch`, `signedDate` (ký sau lượt kiểm), `isArchived` để màn khoá ô chọn |
| `POST archive-timestamp` | Signature.Update | Tạo tác vụ gia hạn dấu thời gian lưu trữ, trả id tác vụ |
| `GET document/{id}/version` · `version/{id}/file-url` | Archive.View | Lịch sử phiên bản, mở phiên bản cũ |
| `POST dev-job` | Signature.Update | Chạy việc của job tháng (chỉ Development) |

Mã lỗi 2481–2487: không thấy lượt, chưa chọn văn bản, quá 200 văn bản, văn bản không có / hồ sơ không Đang lưu, không phải PDF,
không thấy phiên bản, văn bản đang ở lô ký chưa xong. Đang có lượt chạy thì `Enqueue` trả 212 như mọi tác vụ độc quyền.

## Giới hạn đã biết

Lưu ý: tệp đã nhúng dữ liệu thu hồi (DSS, mọi tệp ký bằng hệ thống) thì bộ kiểm dùng bằng chứng trong tệp, không hỏi OCSP lại dù
`online: true`, nên chứng thư bị thu hồi sau khi ký sẽ không phát hiện được. Sửa phải ở module DigitalSignature (H5, Cường giữ): đã đề
nghị thêm tuỳ chọn bắt buộc hỏi OCSP. Đừng tự hỏi OCSP trong `SignatureCheckService`, vì DTO kết quả không mang chuỗi chứng thư.
Lưu ý: `CreateBatch` của K02 chưa tự chặn văn bản đang nằm trong lô chưa xong; luồng gia hạn chặn ở `StartArchiveTimestamp`, luồng ký theo lần nạp
chặn riêng. Đã đề nghị Cường thêm ở K02 cho mọi luồng.
Lưu ý: gia hạn chỉ có nghĩa khi TSA cấu hình ở `DigitalSignature:Tsa` là TSA tin cậy; TSA không tin cậy thì bộ kiểm không tính dấu đó, văn bản
vẫn Hết hạn bảo vệ.
Lưu ý: chữ ký Không hợp lệ / thu hồi trước lúc ký không gia hạn được (màn khoá dòng): đóng thêm dấu không sửa được chữ ký sai.

## Đã kiểm

LocalDB `KHO_DB_N01`, PDF ký bằng PKI thử (Root thử ghim qua `DigitalSignature:Trust:Cas`): 74 ca end-to-end (quyền, 8 trạng thái
gồm thu hồi trước / sau ký, bị sửa, hai chữ ký, tệp thiếu; lọc, thông báo, job `system`, ký lại 2 lần → phiên bản 1 Ký số / 2 Ký lại,
URL phiên bản cũ đúng SHA, AccessLog) + 12 ca đường biên của hàm phân loại (60 / 61 ngày, ngày theo giờ Việt Nam, thứ tự ưu tiên).
Gia hạn: thử đóng dấu tài liệu bằng TSA tự ký trên 3 PDF có chữ ký CAdES thật và một lần gia hạn thứ hai: byte chữ ký cũ giữ nguyên, token
khớp ByteRange, phần nối sau chữ ký cũ chỉ gồm DSS + dấu (không lẫn đối tượng lạ), PDFsharp mở được. Kho thật 28/12/2026, TSA Ban Cơ yếu: tác vụ gia hạn đạt,
OpenSSL xác nhận chữ ký gốc và dấu mới nguyên vẹn, Edge 159 báo mọi chữ ký hợp lệ (sửa 1 byte thì báo không hợp lệ). Chưa mở bằng Adobe.
