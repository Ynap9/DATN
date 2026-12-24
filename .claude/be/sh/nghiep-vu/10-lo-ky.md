# Lô ký (DigitalSignature)

> **Phần 10/22** · trước: [09-mau-chu-ky.md](09-mau-chu-ky.md) · mục lục: [README.md](README.md)

Lô ký (`digitalsignature.SigningBatch`) gom các file PDF (tải lên hoặc lấy từ dự án) để ký số hàng loạt bằng USB token qua plugin theo một mẫu chữ ký. Mỗi file là một dòng `digitalsignature.SigningBatchFile`. Kiến trúc ký và thứ tự thi công:
[../plans/ky-so-local.plan.md](../plans/ky-so-local.plan.md). Cập nhật 2026-12-04: đã chạy với USB token thật.

## Các chức năng

Mọi route có gốc `api/digital-signature/signing-batch`; quyền viết tắt `...SigningBatch.X` = `Function.DigitalSignature.SigningBatch.X`.

| Nghiệp vụ | Endpoint | Quyền |
|---|---|---|
| Lô đang dở của chính mình (`SIGNING` / `PAUSED` mới nhất, không có → `data = null`) | `GET running` | `.View` |
| Danh sách lô phân trang, lọc `status`, `fromDate` / `toDate` (theo ngày tạo, trọn ngày cuối), `keyword` (tên thư mục ký), `createdBy` (chỉ Admin dùng); mới nhất trước. **Admin / SuperAdmin thấy mọi lô, người khác chỉ lô mình tạo** | `GET paging` | `.View` |
| Chi tiết một lô (chủ lô hoặc Admin, chỉ đọc; không thấy lô → `604`) | `GET {id:int}` | `.View` |
| Xoá lô: chỉ chủ lô, lô phải `NEW` / `DONE` / `CANCELLED` / `FAILED` (đang `SIGNING` / `PAUSED` → `647`, hủy trước) | `DELETE {id:int}` | `.Delete` |
| Nén file đã ký thành ZIP ở nền, trả `jobId` (lô chưa có file ký xong → `645`) / hỏi tiến độ (không có `jobId` → `646`), xong có `downloadUrl` sống 15 phút | `POST {id}/zip` / `GET zip/{jobId}` | `.View` |
| Danh sách **toàn bộ** file của lô, theo `Order` (chủ lô hoặc Admin) | `GET {id}/files` | `.View` |
| Tạo lô (`templateId`, `signedFolderName`) / thêm file (multipart `files`) | `POST` / `POST {id}/files` | `.Create` |
| Dự án ký được của người gọi (đang nghiệm thu / đã xong; Admin mọi dự án, Leader dự án mình quản lý): số văn bản có PDF, đã ký, còn phải ký, chưa đạt điều kiện nghiệm thu | `GET project` | `.Create` |
| Tạo lô từ dự án (`projectId`, `templateId`, `signedFolderName` tuỳ chọn, mặc định tên dự án) | `POST project` | `.Create` |
| Xoá một file | `DELETE {id}/files/{fileId}` | `.Delete` |
| Mở phiên (`certificateBase64` do plugin đọc từ token, `isOwnerConfirmed` bắt buộc `true`, sai → `651`, ghi vào nhật ký) / đóng phiên | `POST {id}/session` / `DELETE {id}/session` | `.Sign` |
| Bắt đầu hoặc ký tiếp / tạm dừng / huỷ, trả lô | `POST {id}/start` / `pause` / `cancel` | `.Sign` |
| Lấy đợt yêu cầu ký (long-poll 25 s, tối đa 8, hết giờ → `[]`) | `GET {id}/requests` | `.Sign` |
| Nộp chữ ký (`[{requestId, signatureBase64, error, isSessionLost}]`), trả luôn đợt kế | `POST {id}/signatures` | `.Sign` |
| Tiến độ `{id, status, totalFiles, signedFiles, failedFiles, stopReason, isRunning}` | `GET {id}/progress` | `.View` |
| Link tải bản ký (ký sẵn, sống 15 phút; chủ lô hoặc Admin) | `GET {id}/files/{fileId}/signed-url` | `.View` |
| PDF nguồn của một file để xem trước khối chữ ký (trả thẳng byte, lỗi vẫn là `ApiResponse`; lô tải lên đọc `source/` trên kho, lô dự án đọc PDF văn bản qua `ISigningSourceService.ReadPdf` như runner, cùng trần `Files:MaxMegabytes`; chủ lô hoặc Admin) | `GET {id}/files/{fileId}/source` | `.View` |

Lô trả về (`FindSigningBatchByIdDto`): `id`, `templateId`, `projectId` / `projectName` (lô theo dự án, còn lại `null`), `signedFolderName`, `certificateThumbprint`, `status` (`SigningBatchConst`: `0` NEW · `1` SIGNING · `2` DONE · `3` CANCELLED · `4` FAILED · `5` PAUSED), `totalFiles`,
`signedFiles`, `failedFiles`, `stopReason`, `startedAt`, `finishedAt`, `createdDate`, `certificateSerialNumber`, `certificateSubject`, `certificateIssuer`.

File của lô (`GetListSigningBatchFileDto`): `id`, `order`, `fileName`, `status`, `errorMessage`, `signedAt`, `timestampedAt`, `padesLevel`, `sourceSha256`, `signedSha256`, `ocspProducedAt`, `isSignatureValid`, `signatureValidationMessage`.

## Vòng ký phía FE

1. `POST session` → `POST start`.
2. Lặp: `GET requests` → plugin ký từng `dataBase64` (RSA-SHA256 trên token) → `POST signatures` nhận luôn đợt kế; mảng rỗng là hết giờ chờ, gọi lại. Lỗi `619` là phiên đã đóng: dừng vòng.
3. Song song hỏi `GET progress` mỗi 2 s; lô hết `SIGNING` thì dừng.

`dataBase64` là `SignedAttributes` DER (vài trăm byte), không phải file PDF. Plugin báo mất phiên (rút token, hết 15 phút
rảnh) bằng `isSessionLost = true` → server đóng phiên, lô tự `PAUSED`.

## Luật

| Luật | Nằm ở |
|---|---|
| **Chỉ người tạo lô** xem / sửa được lô, người khác → `616` (kssm không kiểm) | `SigningBatch.EnsureOwnedBy` |
| Mẫu chữ ký phải còn → `601`; tên đợt ký bỏ `/`, `\`, ký tự điều khiển rồi trim, rỗng → `605` | `SigningBatchService.Create`, `NameSignedFolder` |
| Mẫu phải cho ra khối chữ ký nhìn thấy được: có vị trí chữ ký số và bật hiển thị, hoặc bật đặt chữ ký số vào ảnh và có vị trí dấu / chữ ký tay đã có ảnh; không thì `652`; xét khi tạo lô (tải tay và từ dự án) và khi mở phiên (mẫu đã xoá → `601`) | `TemplateDomainService.EnsureConfigured`, `SigningBatchService.EnsureSigningTemplateAsync` |
| Chỉ thêm file khi lô `NEW` → `607`; lô dự án → `606`; tối đa **200 file / lượt** → `617`, thân request ≤ 512 MB | `CreateFile`, `EnsureAcceptUpload`, `SigningBatchDomainService` |
| File rỗng, không đuôi `.pdf`, lớn hơn `Files:MaxMegabytes` (mặc định 150 MB) hoặc **trùng tên trong lô** (không phân biệt hoa thường) không được nhận; `AddFiles` trả `skippedFiles` `[{ fileName, reason }]` (rỗng ở API khác). Mỗi file nhận được băm SHA-256 (HOA) lưu ở `SourceSha256` | `SigningBatchDomainService.FindRejectReason`, `SigningBatchService.AddFiles` |
| Xoá file: lô `SIGNING` → `608`; không thuộc lô → `610`; chỉ file `PENDING` / `FAILED` → `611`. Xoá file cuối **không** xoá lô | `RemoveFile`, `SigningBatchFile.Delete` |
| Mở phiên: mỗi người một lô còn phiên, lô khác đang giữ phiên → `640` (plugin chỉ có một phiên cho cả máy); chứng thư hỏng hoặc không có `digitalSignature` / `nonRepudiation` → `614`, không chuỗi về CA Ban Cơ yếu đã ghim hoặc hết hạn → `615`, khoá không phải RSA → `641`, khoá RSA ngắn hơn 3072 bit → `653` (QCVN 16:2025 bảng 5; chỉ chặn lúc ký, bộ kiểm file chỉ cảnh báo), policy ngoài `Trust:AllowedPolicies` → `642` (chỉ chặn khi `Trust:EnforcePolicies`, mặc định chỉ cảnh báo), OCSP của người ký **hoặc CA trung gian** báo thu hồi → `636`, không gọi được / không hợp lệ / `unknown` → `637` (không có chế độ bỏ qua); lô phải `NEW` / `PAUSED` / `FAILED` → `618`; lưu thumbprint, serial, subject, issuer của chứng thư | `ICertificateValidatorExternal.LoadTrusted`, `ChangeCertificate` |
| Bắt đầu: lô dự án kiểm lại người gọi còn là Admin hoặc Leader của dự án (`337`) và dự án còn `ACCEPTING` / `DONE` (`648`); đúng trạng thái trên → `618`; chưa chọn chứng thư → `609`; không có phiên → `619`; phiên khác chứng thư đã lưu → `620`; không còn file chờ → `621`; runner còn đang chạy lô → `608`. File `FAILED` được đưa lại `PENDING` | `SigningBatch.Start`, `ISigningRunner.EnsureNotRunning`, `SigningBatchService.EnsureProjectStillSignableAsync` |
| Tạm dừng chỉ khi `SIGNING` → `622`; huỷ khi chưa `DONE` / `CANCELLED` → `623`; tạm dừng và huỷ đều đóng phiên, để người ký mở được lô khác ngay (không vướng `640`) | `Pause`, `Cancel` |
| Hết file: còn file lỗi → `FAILED` kèm lý do (ký tiếp để ký lại), không thì `DONE`; đóng phiên | `SigningBatch.Complete` |
| File đã có chữ ký mà mẫu tắt "cho phép ký đè" → `628` | `SigningBatchDomainService.EnsureSignable` |
| Link bản ký chỉ cho file `DONE` → `624` | `SigningBatchFile.GetSignedObjectKey` |
| Chữ ký plugin nộp lên được kiểm ngay bằng khoá công khai của chứng thư phiên; sai hoặc rác → file `632`, **không gọi TSA** | `SigningQueueExternal.SubmitSignatures` |
| Lô chạy tới hạn kiểm lại (`NextCheckAtUtc` = `nextUpdate` sớm nhất của các phản hồi OCSP trừ 10 phút, lô nhiều giờ): kiểm lại lỗi thì lô `PAUSED` kèm lý do `636` / `637` | `SigningRunner.ClaimAsync` |

## Ký theo dự án

Lô theo dự án (`SigningBatch.ProjectId` có giá trị) ký các văn bản của dự án đang nghiệm thu / đã xong. Văn bản ở Construction, lô ở DigitalSignature, nên hai module nói chuyện qua hai cổng khai ở DigitalSignature (không thêm tham chiếu `.csproj`, cùng `ShDbContext`):
`ISigningSourceQuery` (đọc, `SigningSourceQuery` ở `infrastructure.data/Module/Construction/Queries`) và `ISigningSourceService`
(ghi, `SigningSourceService` ở `applications/Module/Construction/Implements`, không mở và không commit transaction). `ReadPdf` của cổng ghi
là chỗ **duy nhất** đọc PDF văn bản (object key trên kho của hệ thống trước, không khớp thì tải HTTP, cắt khi vượt trần), dùng chung cho runner
và route xem trước. Link trỏ vào mạng nội bộ bị bộ tải HTTP chặn → `354` ([05-infrastructure-external](../architecture/05-infrastructure-external.md)).

| Luật | Nằm ở |
|---|---|
| Người tạo là Admin / SuperAdmin hoặc Leader đang hoạt động của dự án, không thì `337` | `EnsureAdminOrProjectLeaderAsync` |
| Dự án phải `ACCEPTING` / `DONE` (`ProjectConst.SIGNABLE_STATUSES`), không thì `648` | `Project.EnsureSignable` |
| Dự án còn lô chưa xong (`NEW` / `SIGNING` / `PAUSED` / `FAILED`) thì không tạo lô mới → `650` kèm số lô; tạo lô khoá dòng dự án rồi mới xét, hai lần tạo cùng lúc không cùng lấy văn bản chưa ký | `SigningBatchService.CreateFromProject`, `FindUnfinishedProjectBatchIdAsync`, `ProjectDomainService.LockProjectAsync` |
| Danh sách là **ảnh chụp lúc tạo lô**: văn bản chưa xoá, có link PDF, `SignedObjectKey` còn trống. Không còn văn bản nào → `649`. Lô thứ hai cùng dự án vì thế chỉ lấy văn bản chưa ký | `ISigningSourceQuery.FindUnsignedDocuments` |
| **Gộp theo link**: văn bản dùng chung một link PDF (không phân biệt hoa thường) thành **một** file ký, `SigningBatchFile.DocumentId` = Id văn bản nhỏ nhất của nhóm | `SigningBatchDomainService.BuildProjectFiles` |
| Tên file trong lô: giữ nguyên nếu duy nhất; trùng thì cả nhóm trùng đổi thành `Hộp_Hồ sơ_tên` (bỏ `/`, `\`, ký tự điều khiển); vẫn trùng hoặc không có hộp / hồ sơ thì thêm `Id_` đứng trước | `BuildProjectFiles` |
| Lô dự án không nhận file tải tay → `606`; file của lô dự án có `SourceObjectKey` rỗng, **không có bản nguồn riêng trên MinIO** | `EnsureAcceptUpload`, `SigningBatchFile.HasProjectSource` |
| Mỗi file ký xong thì mọi văn bản **cùng dự án và cùng link** được ghi `SignedObjectKey`, `SignedDate`, `SigningBatchId`; dự án đã rời `ACCEPTING` / `DONE` thì bỏ qua; gọi lại cho cùng kết quả | `ISubmissionRepository.MarkSignedByFileUrlAsync` (một `ExecuteUpdate`, không đổi `ModifiedBy` / `ModifiedDate` của văn bản) |
| Xoá lô thì gỡ dấu đã ký của mọi văn bản thuộc lô (bản ký bị xoá theo); lô có văn bản đã giải phóng file gốc / dự án đang giải phóng → `372` ([45](45-giai-phong-kho-luu-tru.md)) | `SigningBatchService.Delete`, `ClearSignedBySigningBatchAsync`, `EnsureBatchDeletable` |

Runner đọc PDF của file dự án lúc **chuẩn bị file**, không chép sang MinIO: lấy link hiện tại của văn bản đại diện (`FindFileUrl`); link thuộc đúng
kho của hệ thống (`{S3_URL}/{bucket}/{key}`, `IFileStorageExternal.TryGetObjectKey`) thì đọc thẳng object, link kho khác hoặc có query thì tải qua HTTP
(`IFileDownloadExternal`). Lớn hơn `Files:MaxMegabytes` thì file lỗi. `SourceSha256` tính **ngay lúc đọc**, trước khi ký. Ký xong **không xoá** nguồn
(nguồn là file của văn bản). Đọc không được (link hỏng, văn bản đã xoá) thì chỉ file đó lỗi, lô không dừng, ký tiếp để thử lại.

Lưu ý: chốt file `DONE` (`MarkFileSignedAsync`) phải là bước ghi cuối có thể làm file lỗi. Nếu bước sau đó lỗi (đánh dấu văn bản, xoá nguồn
lô tải tay) mà vẫn đi vào nhánh đánh lỗi, file `DONE` bị lật sang `FAILED`, lô cộng cả `SignedFiles` lẫn `FailedFiles`, làm số file còn phải ký và số
lượt xin plugin bị sai. Vì vậy `SaveSignedFileAsync` đánh dấu văn bản **trước**; xoá nguồn lỗi thì chỉ ghi log, phần nguồn còn sót được dọn khi huỷ hoặc xoá lô.

Lưu ý: Vì bản nguồn không chép lúc tạo lô, `SourceSha256` là băm của file **lúc ký**, không phải lúc tạo lô; file gốc đổi giữa hai lúc đó thì hồ sơ bằng chứng
vẫn khớp với file đã ký nhưng không chứng minh được "file lúc bấm tạo lô".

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
| Ký (8 yêu cầu đang bay) | `ISigningQueueExternal.RequestSignatureAsync`, chờ plugin tối đa 120 s | Chữ ký sai `632` → chỉ file đó lỗi; mất phiên hoặc quá giờ `634` (trình duyệt / plugin ngừng trả lời) → lô `PAUSED`, đóng phiên |
| Hoàn tất (4 worker / lô) | TSA (3 lần thử) → ghép CMS (`/DSS` đã ghi từ lúc chuẩn bị, thiếu mới nối bổ sung: [09-chu-ky-so](../architecture/09-chu-ky-so.md#dữ-liệu-kiểm-tra-dài-hạn-dss-pades-b-lt)) → tự kiểm (`ISignatureValidatorExternal`, 5 điều kiện, không gọi mạng; chỉ `Không hợp lệ` mới chặn, `Chưa xác định` vẫn qua) → đẩy bản ký riêng tư → ghi DB (kèm `SignedSha256` của bản cuối, `PadesLevel`, `OcspProducedAt`) → xoá nguồn | TSA `630`, chữ ký sai / không phủ trọn file `631`, chữ ký quá chỗ trống `629` |

- **Cầu dao TSA**: 5 file lỗi TSA **liên tiếp** → lô `PAUSED` lý do TSA; file đó đã `FAILED`, ký tiếp sẽ ký lại.
- Kết quả và bộ đếm ghi bằng `ExecuteUpdate`; DB ghi trước rồi mới cộng tiến độ trong RAM. `progress` đọc RAM khi lô chạy.
- Tạm dừng / huỷ / mất phiên / quá giờ chờ chữ ký: file `SIGNING` trả về `PENDING`. Lỗi hệ thống (DB, MinIO sập) → lô `FAILED` lý do chung. Máy chủ tự dừng lô thì đóng phiên **trước** khi ghi `PAUSED` / `FAILED`, vì lúc lô còn `SIGNING` chưa ai mở được phiên mới nên không đóng nhầm phiên của lần ký tiếp.
- Lưu ý: trình duyệt mất (rớt mạng, sập tab, `pagehide` bị bỏ) thì máy chủ chỉ biết khi yêu cầu chờ chữ ký quá 120 s (`634`), nên lô có thể còn `SIGNING` tới 2 phút. Token thật chậm tới mức 8 chữ ký không xong trong 120 s sẽ làm lô tạm dừng lặp lại; KS-07 đo `T_token` để xem có cần nới.
- Lưu ý: người dùng Tạm dừng / Huỷ thì service dừng runner rồi đóng phiên, worker cũ gặp lỗi phiên → `RunningBatch.Pause` bỏ qua khi runner đã bị huỷ; không bỏ qua thì runner lúc thoát đóng phiên lần nữa, trúng phiên mới vừa mở cho lần Ký tiếp (người dùng phải đồng ý plugin + PIN lại).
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

## Xoá, dọn và nén lô

- Chỉ **đọc và tải** (danh sách, chi tiết, file, link bản ký, ZIP) cho phép chủ lô hoặc Admin (`FindViewableSigningBatchAsync`). Mọi thao tác ghi vẫn qua `FindOwnedSigningBatchAsync`: Admin không ký, xoá hay huỷ thay người khác.
- **Hủy lô** xoá thư mục `source/` trên kho (lô đã hủy không ký tiếp được); file đã ký giữ lại để tải.
- **Xoá lô** xoá mềm lô và mọi `SigningBatchFile` (`DeleteFilesAsync`, một câu `ExecuteUpdate`), gỡ dấu đã ký của văn bản thuộc lô, ghi nhật ký (bốn bước chung một transaction vì xoá file và gỡ dấu là `ExecuteUpdate`; kiểm 04/12 trên LocalDB riêng: ép ghi nhật ký lỗi thì lô, file và dấu đã ký giữ nguyên), commit xong mới xoá cả thư mục `digital-signature/signing-batch/{id}/` trên kho (nguồn, bản ký, ZIP). Kho xoá sau khi DB đã lưu: lỗi kho chỉ để lại file mồ côi, không để lại lô "xoá nửa chừng".
- **Job dọn** `SigningBatchCleanupJob` (`BackgroundJob:Jobs:SigningBatchCleanup`, mặc định `30 2 * * *`): lô còn `NEW` mà lần thao tác cuối (hoặc lúc tạo) quá `SigningBatchConst.ABANDONED_DAYS` = 7 ngày thì xoá như trên. Không đụng lô `SIGNING` / `PAUSED`.
- **ZIP** `SigningBatchZipJob` chạy queue `export` (cùng cách `SubmissionExportJob`: `IBackgroundJobExternal.Enqueue`, hỏi bằng `FindJob`, chỉ người tạo job hỏi được). Dựng ZIP ra file tạm trên đĩa (`DeleteOnClose`) rồi đưa lên kho; file đã ký tải trước song song `SigningBatchConst.ZIP_PARALLEL_DOWNLOADS` lượt, mỗi file ra tệp tạm riêng (luồng entry ZIP không tua lại được nên phải có tệp tạm mới thử lại được), ghi vào ZIP đúng thứ tự lô; mức nén `NoCompression` vì PDF đã nén sẵn; tên file trong ZIP là `FileName`, đã duy nhất trong lô.

Lưu ý: ZIP và lịch sử đi theo `SigningBatchConst` / `BackgroundJobConst`, chưa chuyển sang khung `core.BackgroundTask` ([36](36-tac-vu-nen.md)): khung đó giới hạn người xem theo dự án, còn lô ký không gắn dự án. Chuyển khi khung có phạm vi theo người tạo.

## Công cụ Admin: kiểm chữ ký và chẩn đoán

`SignatureToolController` (`api/digital-signature`), quyền duy nhất `Function.DigitalSignature.Verify` (seed cho Admin, Leader / Data không có):

| Nghiệp vụ | Endpoint |
|---|---|
| Kiểm chữ ký một PDF (multipart `file`, `.pdf`, > 0 byte, ≤ `Files:MaxMegabytes`, sai → `644`). Đọc từ luồng, **không lưu file, không ghi DB**. Trả `fileName`, `sizeBytes`, `sha256`, `message`, `reports` (`SignatureReportDto`: 5 điều kiện từng chữ ký, kết luận Hợp lệ / Chưa xác định / Không hợp lệ). Gọi `ValidateAsync(online: true, lastOnly: false)` nên hỏi OCSP thật. File chưa ký hoặc không đọc được trả `message`, không báo lỗi HTTP | `POST verify` |
| Chẩn đoán: font Times New Roman, CA ghim đã nạp so với cấu hình, OCSP của CA trung gian đầu tiên, TSA (xin dấu thời gian thử trên 32 byte ngẫu nhiên, giới hạn 20 giây mỗi mục), phiên bản plugin được hỗ trợ. Mỗi mục `Status` `1` bình thường · `2` cần xem lại · `3` lỗi, một mục lỗi không chặn mục khác | `GET diagnostics` |

Lưu ý: `diagnostics` gọi mạng thật tới OCSP và TSA của Ban Cơ yếu nên mỗi lần chạy mất vài giây và có thể tốn một lượt xin dấu thời gian; FE chỉ chạy khi mở tab hoặc bấm "Chạy lại", không tự lặp.

## Giới hạn đã biết

- Lưu ý: PDF có thể để `/AcroForm`, `/Fields` hoặc `/Annots` ở object riêng (`N 0 R`); `PdfPreparer` ghi lại đúng object đó trong bản nối thêm. Chỉ chèn thẳng vào catalog thì lỗi `625`.
- Lưu ý: file lô dự án thiếu đuôi `.pdf` được bù đuôi **trước** khi so trùng tên (`SigningBatchDomainService.BuildProjectFiles`); thiếu đuôi thì ZIP và gói TT05 không nhận ra file.
- Lưu ý: không nối gì sau chữ ký. Microsoft Edge 158 báo **invalid** với mọi file có bản nối sau chữ ký, kể cả bản chỉ chứa `/DSS`, nên `/DSS` được ghi trong phần được ký. Bản ký đã có phần nối sau chữ ký thì Edge vẫn báo invalid; muốn hết phải ký lại từ bản gốc.
- Lưu ý: `PadesLevel` là mức của bản đã lưu: `B-LT` khi nhúng đủ OCSP của người ký và CA trung gian, `B-T` khi không lấy được OCSP cả trước lẫn sau ký. File ký trước khi có các cột bằng chứng (`SourceSha256`, `SignedSha256`, `OcspProducedAt`, `PadesLevel`) để `null`, không chạy bù.
- Lưu ý: Hàng đợi phiên và runner nằm trong RAM: chỉ chạy **một instance**; restart thì lô phải ký tiếp.
- Số đo 02/12/2026 (`sh.be/tools/ky-so-corpus`, chứng thư tự ký, TSA Ban Cơ yếu thật): 195 PDF thật (137 file gói SIP mẫu, 10 file gói urn mẫu, 11 file H49 Attachment, 37 file rời; 160 file xref stream, 155 file đã có chữ ký, 1 file trang xoay,
  3 file CropBox) → **193 đạt**, 2 lỗi `625` đều là PDF có `/AcroForm` dạng tham chiếu gián tiếp (nay đã ký được, một trong hai file có `startxref` sai nên vẫn `625`); pyHanko xác nhận 188 file ≤ 10 MB: nguyên vẹn, hợp lệ, phủ toàn file. Thời gian một file 70 MB khoảng 0,2 giây (không tính token). Cấp phát bộ nhớ trước sửa: 11 lần cỡ file; sau sửa so khớp byte: 6 lần; đỉnh working set đo được tới ~6 lần cỡ file do GC chưa kịp thu, vì vậy trần RAM dựa vào `ByteBudget` chứ không dựa vào số file.
- Lưu ý: Đồng hồ responder OCSP `ocsp.ca.gov.vn` chạy **nhanh hơn giờ thật 87–153 giây**, nhiều node lệch khác nhau (6 lần gọi liền, 02/12). Khi kiểm `thisUpdate` / `nextUpdate` phải có dung sai, đừng so chặt với giờ máy chủ.
- Lưu ý: đo lại 04/12 (máy đo lệch giờ thật 0,6 giây): sau một IP `ocsp.ca.gov.vn` có các node nhanh khoảng 86, 154 và **395 giây**; 3 / 12 lần gọi trúng node 395 giây, vượt `ClockSkewMinutes = 5` nên mở phiên ký từng bị `637` chập chờn. Cách xử lý: `Revocation:FutureToleranceMinutes = 15` chỉ nới cho `thisUpdate` đi trước giờ thật (OCSP và CRL), hạn `nextUpdate` vẫn xét theo `ClockSkewMinutes = 5`. `ksts` / `kssm` không gặp vì dựng chuỗi với `X509RevocationMode.NoCheck`, không hỏi OCSP.
- Lưu ý: Chưa có WYSIWYS: plugin chỉ ký `signedAttributes` hợp lệ trong phiên có mã và đã được người dùng đồng ý, nhưng không thấy nội dung file. OCSP của Ban Cơ yếu cần mạng: không ra được `ocsp.ca.gov.vn` thì không mở được phiên, kể cả máy dev.
- Lưu ý: Hai lượt thêm file **đồng thời** vào cùng lô có thể lấy trùng `Order`; FE phải gửi tuần tự từng đợt.
- Job dọn chỉ xoá lô `NEW` bỏ dở.
- Kiểm 04/12/2026, ký theo dự án bằng token thật trên DB và kho dùng chung: văn bản chung một link PDF gộp một file, tên trùng được đổi theo hộp / hồ sơ,
  dấu đã ký ghi đủ mọi văn bản, file nguồn giữ nguyên; đã ký hết → `649`, còn lô dở → `650`, Leader ngoài dự án → `337`, lô người khác → `616`;
  xoá lô đã ký gỡ dấu và xoá file ký. Bấm qua màn FE trên Chrome và Edge: xem [18](../../../fe/sh/architecture/18-man-ky-so.md).
- Số đo 04/12/2026, USB token thật (chứng thư CA phục vụ các cơ quan Nhà nước G2, RSA 3072), plugin 3.1.0, 2 PDF thử qua đủ luồng API: ký được cả 2 ở mức `B-LT`, giữ nguyên byte gốc; plugin ký 2 yêu cầu trong 0,97 giây.
  `POST verify` kết luận hợp lệ đủ 5 điều kiện, sửa 1 byte thì không hợp lệ; pyHanko (CA ghim, không mạng, chỉ dùng DSS, `retroactive_revinfo`) xác nhận nguyên vẹn, hợp lệ, tin cậy. Lần ký thứ hai (mẫu TT05 đã lưu cấu hình, 1 file): góc trên phải trang đầu hiện 2 dòng `TRƯỜNG ĐẠI HỌC XÂY DỰNG HÀ NỘI` và giờ ISO 8601 `+07:00`, nhúng Times New Roman; xin chữ ký vượt số lượt bị plugin trả `HET_LUOT`; phản hồi OCSP trúng node đi trước hơn 6 phút vẫn nhận và đạt `B-LT`.
- Kiểm 04/12/2026 bằng token thật: lô 30 file tạm dừng, tải lại trang, ký tiếp, rút token giữa lô (lô về tạm dừng, 0 file lỗi), cắm lại và ký tiếp đủ 30 / 30; lô có file ~100 MB và ~60 MB ký đạt; mẫu có ảnh dấu và chữ ký tay.
  35 bản ký: pyHanko (CA ghim, không mạng) đạt toàn vẹn, hợp lệ, tin cậy, dấu thời gian; bộ kiểm của hệ thống đạt đủ 5 điều kiện, `B-LT`, khoá 3072 bit. Foxit PDF Reader xác nhận file không bị sửa sau khi ký.
- Kiểm PDF/A 04/12/2026: 60 file đạt PDF/A-2b trước khi ký (chứng thư thử, TSA thật) vẫn đạt veraPDF 1.30.4 sau khi ký, 60 / 60.
- Số đo 04/12/2026, lô 100 file (PDF thử 1 trang, API chạy trên máy phát triển, cùng token và plugin): 100 / 100 đạt `B-LT`; cả lô 52,1 giây (~0,52 giây một file), plugin ký 100 chữ ký trong 16 đợt hết 40,5 giây (`T_token` ~0,41 giây), nên 8 chữ ký còn xa hạn 120 giây của `634`; tải 100 file lên 16,1 giây. RAM tiến trình API 297 → đỉnh 321 → 288 MB. Mở phiên cho lô thứ hai khi đang có phiên bị chặn `640`. Cả 100 file giữ nguyên byte gốc, `POST verify` hợp lệ, pyHanko (không mạng, chỉ dùng DSS) đạt. **Chưa kiểm** Adobe, veraPDF, rút token giữa lô, lô ≥ 1.000 file, PDF lớn bằng token, phiên đủ lâu để lấy lại OCSP.
- Số đo 04/12/2026 (`ky-so-corpus`, chứng thư tự ký): trang xoay 0 / 90 / 180 / 270, có và không CropBox lệch gốc (8 file), khối chữ ký đều ở góc trên phải theo hướng nhìn, chữ đứng. Bản nối giữ `OutputIntents`, `Metadata`, nhúng Times New Roman, annotation `/F 4`, chép `/ID` của file gốc.
  Lưu ý: file gốc không có `/ID` thì bản ký cũng không có (PDF/A bắt buộc `/ID`, một file mẫu H49 tự khai PDF/A-2 đã thiếu sẵn); đây mới là soát cấu trúc, **không thay** veraPDF.
- Số đo 05/12/2026, USB token thật, 1 PDF thử với `/DSS` ghi trong phần được ký: không byte nào nối sau chữ ký, DSS đủ 4 chứng thư, 3 OCSP, 1 CRL, không phải nối bổ sung. Edge báo mọi chữ ký hợp lệ, Foxit PDF Reader đánh dấu hợp lệ,
  bộ kiểm của hệ thống đạt đủ 5 điều kiện, `B-LT`; pyHanko (CA ghim, không mạng, `retroactive_revinfo`, `hard-fail`) đạt, còn chế độ không `retroactive_revinfo` báo OCSP quá mới nên không tin cậy.
- Lưu ý: `POST signatures` trả `619` khi lô vừa xong và phiên đã đóng trước lúc lấy đợt yêu cầu kế: client coi đây là kết thúc, đọc lại lô để lấy kết quả.
- Lưu ý: PDF luôn cần một ô chữ ký, nên mẫu không tạo ra ô nhìn thấy được thì ô đó rỗng (`/Rect [0 0 0 0]`): file ký đúng mật mã nhưng người xem không thấy gì. Vì vậy mẫu chưa lưu cấu hình, mẫu ẩn chữ ký số, mẫu chỉ có ảnh dấu mà không đặt chữ ký số vào ảnh đều bị chặn `652`.

> **Tiếp:** [11-ho-so-import.md](11-ho-so-import.md) — import hồ sơ từ Google Sheet và xem file.
