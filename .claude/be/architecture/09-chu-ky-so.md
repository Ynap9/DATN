# Hạ tầng ký số — pipeline lô ký, PDF, CMS, TSA

> **Phần 9/9** · trước: [08-them-chuc-nang.md](08-them-chuc-nang.md) · mục lục: [README.md](README.md)

Phần kỹ thuật của ký số PDF. Nghiệp vụ lô ký xem [../nghiep-vu/10-lo-ky.md](../nghiep-vu/10-lo-ky.md), mẫu chữ ký
xem [../nghiep-vu/09-mau-chu-ky.md](../nghiep-vu/09-mau-chu-ky.md). Đây là phần duy nhất có pipeline chạy nền **trong RAM** (`Channel`); job lưu DB thì dùng Hangfire ([05](05-infrastructure-external.md#backgroundjob--hangfire)).

## Thư mục

| Thư mục / file | Chứa gì |
|---|---|
| `applications/.../DigitalSignature/Implements/SigningRunner.cs` | Điều phối pipeline lô ký (singleton, chạy bằng `Task.Run`) |
Mọi file kỹ thuật nằm ở `infrastructure.external/DigitalSignature/` (`Implements/`, `Base/`), cổng ra ở
`applications/Base/Interfaces/External/DigitalSignature/`, DTO ở `applications/Base/Dtos/DigitalSignature/`.

| File | Chứa gì |
|---|---|
| `Implements/PdfSignerExternal` | `IPdfSignerExternal`: `CreateContext`, `Prepare`, `Complete`, `HasSignature` |
| `Base/PdfPreparer` | Thêm một **revision mới** vào cuối PDF: widget chữ ký, ô hình, ô chữ; giữ nguyên byte cũ |
| `Base/PdfAppearanceBuilder`, `ImageSizeReader`, `AppearanceFontResolver`, `HexColorReader` | Dựng appearance stream: chữ, con dấu, chữ ký tay |
| `Base/PdfRevisionReader`, `PdfSignatureReader`, `PdfObjectWriter` (kèm class dữ liệu `Pdf*` cuối mỗi file) | Đọc revision / xref, liệt kê mọi chữ ký (`ReadAll`), phân loại phần nối sau chữ ký (`ClassifyAppended`), đọc `/DSS` (`ReadDss`), ghi object |
| `Implements/SignatureValidatorExternal` | `ISignatureValidatorExternal.ValidateAsync(pdf, online, lastOnly)`: báo cáo từng chữ ký theo 5 điều kiện (toàn vẹn, người ký, thời điểm TSA, hiệu lực lúc ký, chuỗi về Root ghim), mức PAdES, cảnh báo; `Hợp lệ` chỉ khi đủ 5, thiếu dữ liệu điều kiện 4 → `Chưa xác định`. `SigningRunner` gọi với `online=false, lastOnly=true` sau khi ghép CMS, kết luận `Không hợp lệ` → lỗi file |
| `Base/CmsBuilder` | Dựng `SigningCertificateV2`, signed attributes, gói CMS (detached, CAdES) |
| `Implements/SigningQueueExternal` | `ISigningQueueExternal`: phiên ký **trong bộ nhớ**, một phiên mỗi lô |
| `Implements/TimestampExternal` | `ITimestampExternal`: TSA RFC 3161 Ban Cơ yếu (URL từ `DigitalSignatureSettings.Tsa.Url`, mặc định `TimestampConst.DEFAULT_URL`), băm SHA-256, nonce, retry; client `TimestampConst.HTTP_CLIENT_NAME`, timeout 180 s |
| `Implements/CertificateValidatorExternal` | `ICertificateValidatorExternal`: đọc chứng thư base64 (`LoadTrusted`), dựng chuỗi về CA ghim (`IsTrusted`, `BuildTrustedChain` cho CMS), kiểm trước khi ký (`CheckForSigningAsync`) |
| `Implements/RevocationExternal` | `IRevocationExternal`: OCSP có nonce (BouncyCastle) tới host trong `Revocation:AllowedHosts`, kiểm chữ ký responder / nonce / thời hiệu, trả good / revoked / unknown |

## Pipeline của một lô

```text
ClaimAsync ──> PrepareAsync ──> SignAsync ──────────> FinishAsync
DB: PENDING→SIGNING  tải PDF, dựng signedAttributes   chờ plugin ký   TSA → ghép CMS → lưu MinIO → DB DONE
   1 worker          PREPARE_WORKERS = 4              REQUEST_BATCH_SIZE = 8   TSA_CONNECTIONS = 4
```

Ba kênh có giới hạn: `claimed` (8), `prepared` (16), `signed` (8). Giới hạn toàn cục: `MAX_RUNNING_BATCHES = 3`
lô song song, số worker prepare = số core CPU, `FINISH_SLOTS = 4` cho bước lưu.

1. **CreateContext** — nạp `Template`, vị trí, ảnh con dấu / chữ ký tay. Chứng thư lấy bản **copy** từ phiên
   (`CopySessionCertificate`).
2. **Prepare** — `PdfPreparer` đọc revision, từ chối PDF không hỗ trợ / mã hoá / khoá (`625`–`627`). PDF đã có chữ ký
   chỉ được ký khi template cho phép (`628`). Kết quả: `signedAttributes` = băm phần byte theo `ByteRange`.
3. **Sign** — `RequestSignatureAsync` đưa `signedAttributes` vào hàng đợi phiên. Plugin trên máy người dùng long-poll
   `TakeRequestsAsync` (25 giây) rồi trả về `SubmitSignatures`. Quá 120 giây → `634`.
4. **Finish** — `RequestTimestampAsync` xin token TSA trên băm chữ ký, retry với thời gian chờ nhân đôi.
   `PdfSignerExternal.Complete` ghép CMS vào vùng placeholder hex (quá chỗ → `629`), kiểm lại chữ ký phủ toàn file và token
   timestamp (`631`). Upload private với key `SigningBatchDomainService.BuildSignedObjectKey(lô, thứ tự)`, ghi DB qua
   `MarkFileSignedAsync`, rồi xoá file nguồn.

Hết file: lô `DONE`, `CloseSession`. Lô dừng giữa chừng thì `Pause` hoặc `Fail`.

## Lỗi và cách lô phản ứng

| Tình huống | Kết quả |
|---|---|
| Phiên plugin đóng (rút token, đóng tab, plugin tắt) — `619` | Lô `PAUSED`, lý do `PAUSED_BY_SESSION_REASON` |
| TSA lỗi liên tiếp ≥ `TSA_FAILURES_TO_PAUSE` (5) | Lô `PAUSED`, file lỗi `FAILED`, đếm lại khi TSA phục hồi |
| Lỗi riêng một file (PDF hỏng, timeout, ghi DB lỗi) | Chỉ file đó `FAILED`, lô chạy tiếp |
| Lỗi không lường trước ở `RunAsync` | File `SIGNING` trả về `PENDING`, lô `FAILED` (`FAILED_BY_SYSTEM_REASON`) |
| Máy chủ khởi động lại | `RecoverAsync` pause mọi lô đang `SIGNING` (`PAUSED_BY_RESTART_REASON`) |

## Được / không được

- **Được:** chỉ `SigningRunner` gọi `ISigningQueueExternal` và `ITimestampExternal`. Controller chỉ mở / đóng phiên và đọc tiến độ.
- **Không được:** thêm I/O DB hoặc gọi chậm vào `SignAsync` — nó giữ phiên plugin, làm chậm mọi file của lô.
- **Không được:** tin cờ "đã tin cậy" từ client. Chứng thư chỉ qua `ICertificateValidatorExternal` (`LoadTrusted`, `CheckForSigningAsync`).

## Chứng thư tin cậy

`CertificateValidatorExternal` (singleton) nạp **một lần** danh sách CA ghim từ `DigitalSignatureSettings.Trust.Cas` (mỗi dòng `File`, `Sha256`, `Role`
= `Root` hoặc `Intermediate`); cấu hình rỗng thì dùng `CertificateConst.DEFAULT_CAS` (5 file `sh.be.api/Cert/*.crt` của Ban Cơ yếu). Mỗi file đối chiếu
SHA-256 — thiếu file / sai pin thì dòng đó bị bỏ (fail-closed, log cảnh báo). `LoadTrusted(base64)` hỏng → `614`. `IsTrusted` đạt khi dựng được chuỗi
tới **một** Root ghim, `ExtraStore` là mọi Intermediate ghim; `CustomRootTrust` nên **không** tin kho chứng thư Windows, chuỗi dựng với `NoCheck`;
trạng thái thu hồi kiểm riêng bằng OCSP ở `CheckForSigningAsync` (người ký và từng CA trung gian, fail-closed `636` / `637`). Thêm CA mới = thêm dòng cấu hình + file `.crt`, không sửa mã. Plugin liệt kê chứng thư ở máy người dùng, server không đọc kho chứng thư.

Lưu ý: `Trust:Cas` trong `appsettings.json` **thay** danh sách mặc định (mặc định nằm trong mã vì binder .NET nối thêm vào danh sách có sẵn, khai cả hai sẽ trùng dòng).

Lưu ý: Container Linux không có font: `sh.be.api/Dockerfile` chép `Fonts/*.ttf` (Times New Roman lấy từ Windows, **không** đưa lên git) vào `/usr/share/fonts/truetype/times/`
cho `AppearanceFontResolver`. Thiếu font thì khởi động có log cảnh báo và file lỗi `635` nêu tên font; đừng rơi sang font khác, TT05 Điều 8.1.c đòi Times New Roman.

Lưu ý: RAM của chặng chuẩn bị tính theo cỡ file. `PdfPreparer.PatchByteRange` và `PdfSignatureReader` so khớp **byte** (`Span.LastIndexOf`, regex theo đoạn
`ArrayPool`), băm hai đoạn ByteRange bằng `IncrementalHash`; đừng quay lại `Encoding.Latin1.GetString(cả file)` — mỗi lần là 2 byte / ký tự và từng đẩy
tổng cấp phát lên 11 lần cỡ file (sau sửa còn 6). `ByteBudget` của runner cấp RAM cho từng file đang bay (xem [10](../nghiep-vu/10-lo-ky.md)).

Lưu ý: PDFsharp giữ font resolver + cache toàn tiến trình, dùng chung với `PdfExternal` (biên bản nghiệm thu, Task 34): mọi lệnh đo / vẽ khoá `PdfSharpSetup.Lock`,
resolver chỉ gán qua `PdfSharpSetup.EnsureFontResolver` (bỏ qua khi đã có — đổi sau lần dùng font đầu là lỗi); đừng gán `GlobalFontSettings` thẳng. Lưu ý: Model `PdfIndirectObject` không được đặt tên `PdfObject` (trùng `PdfSharp.Pdf.PdfObject`).

Lưu ý: Phiên ký (`SigningQueueExternal`) và slot của `SigningRunner` nằm trong bộ nhớ tiến trình. Hệ thống chỉ chạy đúng với
**một** instance API. Muốn scale ngang phải đưa hàng đợi và trạng thái phiên ra ngoài (Redis hoặc DB). Đừng nhân bản API
mà không sửa phần này.

Lưu ý: `SaveSignedFileAsync` upload MinIO **trước**, ghi DB **sau** trong scope khác. Nếu ghi DB lỗi, file thành `FAILED` nhưng
object đã có trên MinIO. Key xác định theo (lô, thứ tự) nên lần ký lại ghi đè đúng object đó. Đừng đổi sang key ngẫu nhiên
mà không xét lại chuyện này.

Lưu ý: Đừng dùng `GetSession(...).Certificate` ngoài phiên. Dùng `CopySessionCertificate`, vì pipeline dispose bản
copy của nó khi kết thúc (`using var certificate`).

Lưu ý: `signedAttributes` chỉ có `contentType`, `messageDigest`, `signingCertificateV2`, **không** có `signing-time` (ETSI EN 319 142-1 cấm); giờ ký là `/M` (`signedAt`, giờ Việt Nam,
hiện trong mặt chữ ký) và `genTime` của token TSA. Đừng thêm lại signing-time.
