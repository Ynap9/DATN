# Lô ký (DigitalSignature)

> **Phần 10/22** · trước: [09-mau-chu-ky.md](09-mau-chu-ky.md) · mục lục: [README.md](README.md)

Lô ký (`digitalsignature.SigningBatch`) gom các file PDF người dùng tải lên để ký số hàng loạt bằng USB token qua plugin
theo một mẫu chữ ký. Mỗi file là một dòng `digitalsignature.SigningBatchFile`. Kiến trúc ký và thứ tự thi công:
[../plans/ky-so-local.plan.md](../plans/ky-so-local.plan.md). Cập nhật 2026-10-17: đã thi công bước 2–7.

## Các chức năng

Mọi route có gốc `api/digital-signature/signing-batch`; quyền viết tắt `...SigningBatch.X` = `Function.DigitalSignature.SigningBatch.X`.

| Nghiệp vụ | Endpoint | Quyền |
|---|---|---|
| Lô đang dở của chính mình (`SIGNING` / `PAUSED` mới nhất, không có → `data = null`) | `GET running` | `.View` |
| Danh sách **toàn bộ** file của lô, theo `Order` | `GET {id}/files` | `.View` |
| Tạo lô (`templateId`, `signedFolderName`) / thêm file (multipart `files`) | `POST` / `POST {id}/files` | `.Create` |
| Xoá một file | `DELETE {id}/files/{fileId}` | `.Delete` |
| Mở phiên (`certificateBase64` do plugin đọc từ token) / đóng phiên | `POST {id}/session` / `DELETE {id}/session` | `.Sign` |
| Bắt đầu hoặc ký tiếp / tạm dừng / huỷ, trả lô | `POST {id}/start` / `pause` / `cancel` | `.Sign` |
| Lấy đợt yêu cầu ký (long-poll 25 s, tối đa 8, hết giờ → `[]`) | `GET {id}/requests` | `.Sign` |
| Nộp chữ ký (`[{requestId, signatureBase64, error, isSessionLost}]`), trả luôn đợt kế | `POST {id}/signatures` | `.Sign` |
| Tiến độ `{id, status, totalFiles, signedFiles, failedFiles, stopReason, isRunning}` | `GET {id}/progress` | `.View` |
| Link tải bản ký (ký sẵn, sống 15 phút) | `GET {id}/files/{fileId}/signed-url` | `.View` |

Lô trả về (`FindSigningBatchByIdDto`): `id`, `templateId`, `signedFolderName`, `certificateThumbprint`, `status`
(`SigningBatchConst`: `0` NEW · `1` SIGNING · `2` DONE · `3` CANCELLED · `4` FAILED · `5` PAUSED), `totalFiles`,
`signedFiles`, `failedFiles`, `stopReason`, `startedAt`, `finishedAt`, `createdDate`.

## Vòng ký phía FE

1. `POST session` → `POST start`.
2. Lặp: `GET requests` → plugin ký từng `dataBase64` (RSA-SHA256 trên token) → `POST signatures` nhận luôn đợt kế; mảng
   rỗng là hết giờ chờ, gọi lại. Lỗi `619` là phiên đã đóng: dừng vòng.
3. Song song hỏi `GET progress` mỗi 2 s; lô hết `SIGNING` thì dừng.

`dataBase64` là `SignedAttributes` DER (vài trăm byte), không phải file PDF. Plugin báo mất phiên (rút token, hết 15 phút
rảnh) bằng `isSessionLost = true` → server đóng phiên, lô tự `PAUSED`.

## Luật

| Luật | Nằm ở |
|---|---|
| **Chỉ người tạo lô** xem / sửa được lô, người khác → `616` (kssm không kiểm) | `SigningBatch.EnsureOwnedBy` |
| Mẫu chữ ký phải còn → `601`; tên đợt ký bỏ `/`, `\`, ký tự điều khiển rồi trim, rỗng → `605` | `SigningBatchService.Create`, `NameSignedFolder` |
| Chỉ thêm file khi lô `NEW` → `607`; lô dự án → `606`; tối đa **200 file / lượt** → `617`, thân request ≤ 512 MB | `CreateFile`, `EnsureAcceptUpload`, `SigningBatchDomainService` |
| File rỗng, không đuôi `.pdf`, lớn hơn `Files:MaxMegabytes` (mặc định 150 MB) hoặc **trùng tên trong lô** (không phân biệt hoa thường) không được nhận; `AddFiles` trả `skippedFiles` `[{ fileName, reason }]` (rỗng ở API khác) | `SigningBatchDomainService.FindRejectReason`, `SigningBatchService.AddFiles` |
| Xoá file: lô `SIGNING` → `608`; không thuộc lô → `610`; chỉ file `PENDING` / `FAILED` → `611`. Xoá file cuối **không** xoá lô | `RemoveFile`, `SigningBatchFile.Delete` |
| Mở phiên: mỗi người một lô còn phiên, lô khác đang giữ phiên → `640` (plugin chỉ có một phiên cho cả máy); chứng thư hỏng hoặc không có `digitalSignature` / `nonRepudiation` → `614`, không chuỗi về CA Ban Cơ yếu đã ghim hoặc hết hạn → `615`, khoá không phải RSA → `641`, policy ngoài `Trust:AllowedPolicies` → `642` (chỉ chặn khi `Trust:EnforcePolicies`, mặc định chỉ cảnh báo), OCSP của người ký **hoặc CA trung gian** báo thu hồi → `636`, không gọi được / không hợp lệ / `unknown` → `637` (không có chế độ bỏ qua); lô phải `NEW` / `PAUSED` / `FAILED` → `618`; lưu thumbprint | `ICertificateValidatorExternal.LoadTrusted`, `ChangeCertificate` |
| Bắt đầu: đúng trạng thái trên → `618`; chưa chọn chứng thư → `609`; không có phiên → `619`; phiên khác chứng thư đã lưu → `620`; không còn file chờ → `621`; runner còn đang chạy lô → `608`. File `FAILED` được đưa lại `PENDING` | `SigningBatch.Start`, `ISigningRunner.EnsureNotRunning` |
| Tạm dừng chỉ khi `SIGNING` → `622`; huỷ khi chưa `DONE` / `CANCELLED` → `623` (huỷ đóng luôn phiên) | `Pause`, `Cancel` |
| Hết file: còn file lỗi → `FAILED` kèm lý do (ký tiếp để ký lại), không thì `DONE`; đóng phiên | `SigningBatch.Complete` |
| File đã có chữ ký mà mẫu tắt "cho phép ký đè" → `628` | `SigningBatchDomainService.EnsureSignable` |
| Link bản ký chỉ cho file `DONE` → `624` | `SigningBatchFile.GetSignedObjectKey` |
| Chữ ký plugin nộp lên được kiểm ngay bằng khoá công khai của chứng thư phiên; sai hoặc rác → file `632`, **không gọi TSA** | `SigningQueueExternal.SubmitSignatures` |
| Lô chạy tới hạn kiểm lại (`NextCheckAtUtc` = `nextUpdate` sớm nhất của các phản hồi OCSP trừ 10 phút, lô nhiều giờ): kiểm lại lỗi thì lô `PAUSED` kèm lý do `636` / `637` | `SigningRunner.ClaimAsync` |

## Runner — một file đi qua 3 chặng

`SigningRunner` (singleton) chạy mỗi lô bằng các task `async` nối qua `Channel` có trần; trần dùng chung **toàn server**
(`SigningBatchConst`): 3 lô chạy cùng lúc (lô sau chờ), chuẩn bị = số CPU, TSA = 4 kết nối, hoàn tất = 4.
RAM mỗi lô giới hạn bằng `ByteBudget` = `Files:InflightMegabytes` (mặc định 512) chia cho số lô chạy cùng lúc: chuẩn bị một file xin trước `cỡ file × PREPARE_BYTES_FACTOR`
(5; đỉnh sống ước tính 4 lần: file nguồn + chuỗi Latin1 của `PdfRevisionReader` + bản ghi mới), xong chuẩn bị trả bớt còn đúng cỡ file cho tới khi file xong chặng hoàn tất.
Yêu cầu lớn hơn cả ngân sách được cấp đúng ngân sách, nên file lớn chỉ chạy một mình thay vì kẹt mãi.

| Chặng | Việc | Lỗi của file |
|---|---|---|
| Nhận việc | Một `UPDATE` chuyển 8 file `PENDING` → `SIGNING` | — |
| Chuẩn bị (4 worker / lô) | Tải nguồn MinIO, kiểm đã ký, `IPdfSignerExternal.Prepare` (ảnh dấu / chữ ký tay đã vẽ cache theo lô) | PDF hỏng `625`, mã hoá `626`, `/DocMDP /P 1` `627`, `628`, ảnh mẫu `633`, vẽ chữ `635` |
| Ký (8 yêu cầu đang bay) | `ISigningQueueExternal.RequestSignatureAsync`, chờ plugin tối đa 120 s | Plugin báo lỗi `632`, quá giờ `634`; mất phiên → lô `PAUSED` |
| Hoàn tất (4 worker / lô) | TSA (3 lần thử) → ghép CMS → tự kiểm (`ISignatureValidatorExternal`, 5 điều kiện, không gọi mạng; chỉ `Không hợp lệ` mới chặn, `Chưa xác định` vì chưa có DSS vẫn qua) → đẩy bản ký riêng tư → ghi DB → xoá nguồn | TSA `630`, chữ ký sai / không phủ trọn file `631`, chữ ký quá chỗ trống `629` |

- **Cầu dao TSA**: 5 file lỗi TSA **liên tiếp** → lô `PAUSED` lý do TSA; file đó đã `FAILED`, ký tiếp sẽ ký lại.
- Kết quả và bộ đếm ghi bằng `ExecuteUpdate`; DB ghi trước rồi mới cộng tiến độ trong RAM. `progress` đọc RAM khi lô chạy.
- Tạm dừng / huỷ / mất phiên: file `SIGNING` trả về `PENDING`. Lỗi hệ thống (DB, MinIO sập) → lô `FAILED` lý do chung.
- **Khởi động server**: lô `SIGNING` → `PAUSED` ("máy chủ khởi động lại"), file `SIGNING` → `PENDING` (`RecoverAsync`).

## Lưu file

| Object MinIO | Khi nào |
|---|---|
| `digital-signature/signing-batch/{id}/source/{order:D6}.pdf` | Tải lên (riêng tư, đẩy song song 4 trước `SaveChanges`); **xoá ngay khi file `DONE`** |
| `digital-signature/signing-batch/{id}/signed/{order:D6}.pdf` | Bản ký, riêng tư; tải qua link ký sẵn có `Content-Disposition` mang tên gốc |

Bẫy đã sập: lấy `Order = TotalFiles + 1` thì xoá một file xong thêm file mới **trùng số thứ tự và ghi đè object
nguồn** của file khác. `Order` mới = `Order` lớn nhất của lô **kể cả file đã xoá mềm**
(`SigningBatchRepository.GetLastFileOrderAsync`, `IgnoreQueryFilters`) — đừng quay lại đếm theo `TotalFiles`.

## Nhật ký

| Thao tác | `ActionType` | Dữ liệu |
|---|---|---|
| Tạo lô ký / thêm file / xóa file khỏi lô | Create / Create / Delete | `TemplateId`, `SignedFolderName` / `Id`, `AddedFiles`, `TotalFiles` / `Id`, `FileId`, `FileName` |
| Mở phiên ký | Update | thumbprint cũ → mới, `Subject` |
| Bắt đầu ký lô / tạm dừng / hủy | Update | trạng thái, số file đưa lại hàng chờ, bộ đếm |

Runner **không** ghi nhật ký từng file (lô 1000 file sẽ là 1000 dòng); kết quả nằm ở chính `SigningBatchFile`.

## Giới hạn đã biết

- Lưu ý: Hàng đợi phiên và runner nằm trong RAM: chỉ chạy **một instance**; restart thì lô phải ký tiếp.
- Số đo 02/12/2026 (`sh.be/tools/ky-so-corpus`, chứng thư tự ký, TSA Ban Cơ yếu thật): 195 PDF thật (137 file gói SIP mẫu, 10 file gói urn mẫu, 11 file H49 Attachment, 37 file rời; 160 file xref stream, 155 file đã có chữ ký, 1 file trang xoay,
  3 file CropBox) → **193 đạt**, 2 lỗi `625` đều là PDF có `/AcroForm` dạng tham chiếu gián tiếp (không phải tài liệu lưu trữ); pyHanko xác nhận 188 file ≤ 10 MB: nguyên vẹn, hợp lệ, phủ toàn file.
  Thời gian một file 70 MB khoảng 0,2 giây (không tính token). Cấp phát bộ nhớ trước sửa: 11 lần cỡ file; sau sửa so khớp byte: 6 lần; đỉnh working set đo được tới ~6 lần cỡ file do GC chưa kịp thu, vì vậy
  trần RAM dựa vào `ByteBudget` chứ không dựa vào số file.
- Lưu ý: Đồng hồ responder OCSP `ocsp.ca.gov.vn` chạy **nhanh hơn giờ thật 87–153 giây**, nhiều node lệch khác nhau (6 lần gọi liền, 02/12). Khi kiểm `thisUpdate` / `nextUpdate` phải có dung sai, đừng so chặt với giờ máy chủ.
- Lưu ý: Chưa có WYSIWYS: plugin ký mọi yêu cầu nhận được (plan đợt C lọc SET OF và mã phiên). OCSP của Ban Cơ yếu cần mạng: không ra được `ocsp.ca.gov.vn` thì không mở được phiên, kể cả máy dev.
- Lưu ý: Hai lượt thêm file **đồng thời** vào cùng lô có thể lấy trùng `Order`; FE phải gửi tuần tự từng đợt.
- Huỷ lô chưa dọn bản nguồn còn lại; lô `NEW` bỏ dở không bị dọn; chưa có API xoá lô, danh sách lô.
- Luồng đầy đủ qua API với USB token thật **chưa chạy thử**; phần mật mã đã ký thật qua TSA và OpenSSL xác nhận
  (chương trình thử gọi thẳng `PdfSignerExternal`, chứng thư tự ký).

> **Tiếp:** [11-ho-so-import.md](11-ho-so-import.md) — import hồ sơ từ Google Sheet và xem file.
