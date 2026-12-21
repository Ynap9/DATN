# Lưu trữ: kiểm chữ ký số định kỳ, ký lại, phiên bản văn bản

> **Phần 8.3 của module lưu trữ** · trước: [08-2-luu-tru-sao-luu.md](08-2-luu-tru-sao-luu.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-21 (KHO-BQ-C, NĐ 113 Đ16.6, Đ18.2).

## Lượt kiểm (`SignatureCheckService`, `baoquan.SignatureCheckItem`)

Một lượt = một tác vụ nền `SIGNATURE_CHECK` (khoá độc quyền `SIGNATURE_CHECK`, không có bảng lượt). Tạo bằng "Kiểm ngay"
(`Signature.Update`) hoặc job tháng `SignatureCheck` (`0 2 2 * *`, tạo dưới tên `system`; đang có lượt thì bỏ qua kỳ đó).

- Duyệt văn bản PDF của hồ sơ Đang lưu theo Id, tải tệp hiện hành, gọi `ISignatureValidatorExternal.ValidateAsync(pdf, online: true,
  lastOnly: false)`. Lỗi tải / đọc một tệp: dòng "Lỗi đọc tệp" rồi đi tiếp. Lưu theo nhóm 50 văn bản; lần thử lại của tác vụ xoá
  kết quả dở rồi kiểm lại từ đầu.
- Mỗi chữ ký một dòng; văn bản không chữ ký một dòng "Không có chữ ký". Dòng không xoá mềm, giữ mọi lượt (vết kiểm tra).
- Trạng thái (`SignatureCheckConst`, số nhỏ là nặng hơn): 1 Bị thu hồi > 2 Không hợp lệ > 3 Đã hết hạn > 4 Sắp hết hạn
  (còn ≤ `SIGNATURE_EXPIRY_WARNING` ngày lịch, tính theo ngày Việt Nam) > 5 Không xác định > 6 Hợp lệ; 7 Không có chữ ký, 8 Lỗi đọc tệp.
- Bị thu hồi gồm cả thu hồi SAU lúc ký: bộ kiểm coi chữ ký vẫn hợp lệ, chỉ thêm cảnh báo, nhưng kho vẫn cần ký lại.
- Hết lượt: có dòng trạng thái 1–4 thì một thông báo `SIGNATURE_CHECK_WARNING` (số từng loại, RefId = id tác vụ) tới người có
  `Signature.Update` kèm Admin. Không xác định không vào thông báo (máy không ra mạng hỏi OCSP thì ra trạng thái này, không phải lỗi).

## Ký lại và phiên bản

- `CreateResignBatch` (tối đa 200 văn bản, hồ sơ Đang lưu, tệp PDF) gọi `ISystemSigningService.CreateBatch` với RefType
  `ArchiveDocument`, trả id lô để mở màn Ký số `?batchId=`. Văn bản đang ở lô ký chưa xong thì từ chối (2487, nêu mã văn bản và số lô):
  tính theo lô còn sống ở trạng thái chưa kết thúc và tệp chưa giao, nên lô đã huỷ / đã xoá thì chọn lại được. Đừng xét `SigningBatchId` có
  hay không. Kiểm và tạo lô nằm trong `ResignLock`, hai người gửi cùng lúc chỉ một người được. Ký xong, `ArchiveDocumentSigningService` (K02) chuyển tệp cũ sang
  `ArchiveDocumentVersion`, ghi bản mới `_v{n}`, bật `AipOutdated`, ghi PREMIS (lần đầu Ký số, các lần sau Ký lại).
- `ArchiveDocumentService.FindDocumentVersions` (phiên bản là của văn bản nên ở service văn bản; route vẫn dưới `signature-check`): mới nhất trước, dòng hiện hành (`VersionId` null) rồi các tệp cũ. Dòng `ArchiveDocumentVersion` n lưu tệp cũ kèm lý do,
  ngày, người của lần thay nó, nên đó là thông tin của phiên bản n+1; phiên bản 1 là "Nạp gói" với ngày, người tạo văn bản.
  `FindVersionFileUrl`: URL tạm mở PDF phiên bản cũ, ghi `AccessLog` hành động 1 như mở văn bản. Hai API này theo `Archive.View`.

## API `api/v1/archive/signature-check`

| API | Quyền | Việc |
|---|---|---|
| `POST run` | Signature.Update | Kiểm ngay (`RequestId` bấm lại trả lượt cũ, không ghi AuditLog lần nữa) |
| `GET run/latest` · `run/{id}` · `run/paging` | Signature.View | Lượt gần nhất (null nếu chưa kiểm; `succeededOnly=true` chỉ lấy lượt đã xong) / một lượt kèm số liệu 8 trạng thái / danh sách lượt |
| `GET run/{id}/item/paging` | Signature.View | Dòng kết quả, nặng nhất trước; lọc `status` (lặp lại được), `fondsId`, `keyword` (mã hồ sơ, mã văn bản, trích yếu, tên tệp, người ký). Kèm `openBatch`, `signedDate` (ký sau lượt kiểm), `isArchived` để màn khoá ô chọn |
| `POST resign` | Signature.Update | Tạo lô ký lại |
| `GET document/{id}/version` · `version/{id}/file-url` | Archive.View | Lịch sử phiên bản, mở phiên bản cũ |
| `POST dev-job` | Signature.Update | Chạy việc của job tháng (chỉ Development) |

Mã lỗi 2481–2487: không thấy lượt, chưa chọn văn bản, quá 200 văn bản, văn bản không có / hồ sơ không Đang lưu, không phải PDF,
không thấy phiên bản, văn bản đang ở lô ký chưa xong. Đang có lượt chạy thì `Enqueue` trả 212 như mọi tác vụ độc quyền.

## Giới hạn đã biết

Lưu ý: tệp đã nhúng dữ liệu thu hồi (DSS, mọi tệp ký bằng hệ thống) thì bộ kiểm dùng bằng chứng trong tệp, không hỏi OCSP lại dù
`online: true`, nên chứng thư bị thu hồi sau khi ký sẽ không phát hiện được. Sửa phải ở module DigitalSignature (H5, Cường giữ): đã đề
nghị thêm tuỳ chọn bắt buộc hỏi OCSP. Đừng tự hỏi OCSP trong `SignatureCheckService`, vì DTO kết quả không mang chuỗi chứng thư.
Lưu ý: `CreateBatch` của K02 chưa tự chặn văn bản đang nằm trong lô chưa xong; luồng ký lại chặn ở `CreateResignBatch`, luồng ký theo lần nạp
chặn riêng. Đã đề nghị Cường thêm ở K02 cho mọi luồng.
Lưu ý: ký lại thêm chữ ký mới, chữ ký cũ vẫn nằm trong tệp, nên các lượt sau vẫn ra dòng Sắp / Đã hết hạn / Bị thu hồi cho chữ ký cũ và vẫn vào
thông báo dù văn bản đã có chữ ký mới Hợp lệ. Chờ quyết, chưa sửa.

## Đã kiểm

LocalDB `KHO_DB_N01`, PDF ký bằng PKI thử (Root thử ghim qua `DigitalSignature:Trust:Cas`): 74 ca end-to-end (quyền, 8 trạng thái
gồm thu hồi trước / sau ký, bị sửa, hai chữ ký, tệp thiếu; lọc, thông báo, job `system`, ký lại 2 lần → phiên bản 1 Ký số / 2 Ký lại,
URL phiên bản cũ đúng SHA, AccessLog) + 12 ca đường biên của hàm phân loại (60 / 61 ngày, ngày theo giờ Việt Nam, thứ tự ưu tiên).
