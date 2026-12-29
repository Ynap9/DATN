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
| `Implements/PdfSignerExternal` | `IPdfSignerExternal`: `CreateContext` (tên hiện trên chữ ký `SignerName` là chủ chứng thư (`CN`) ở cả hai kiểu mẫu), `Prepare` (kèm dữ liệu kiểm tra nếu có), `Complete`, `AppendDss`, `HasSignature` |
| `Base/PdfPreparer` | Thêm một **revision mới** vào cuối PDF: widget chữ ký, ô hình, ô chữ; giữ nguyên byte cũ. Vị trí khối tính theo trang như mắt người thấy (`CropBox`, `/Rotate`) rồi đổi về toạ độ trang gốc, nội dung quay ngược chiều trang bằng `/Matrix` của appearance. `/DSS` ghi trong cùng revision với chữ ký; `AppendDss` nối riêng một revision `/DSS` khi cần bổ sung |
| `Base/PdfAppearanceBuilder`, `ImageSizeReader`, `AppearanceFontResolver`, `HexColorReader` | Dựng appearance stream: chữ, con dấu, chữ ký tay |
| `Base/PdfRevisionReader`, `PdfSignatureReader`, `PdfObjectWriter` (kèm class dữ liệu `Pdf*` cuối mỗi file) | Đọc revision / xref, liệt kê mọi chữ ký (`ReadAll`), phân loại phần nối sau chữ ký (`ClassifyAppended`), đọc `/DSS` (`ReadDss`), ghi object |
| `Implements/SignatureValidatorExternal` | `ISignatureValidatorExternal.ValidateAsync(pdf, online, lastOnly)`: báo cáo từng chữ ký theo 5 điều kiện (toàn vẹn, người ký, thời điểm TSA, hiệu lực lúc ký, chuỗi về Root ghim), mức PAdES, cảnh báo; `Hợp lệ` chỉ khi đủ 5, thiếu dữ liệu điều kiện 4 → `Chưa xác định`. `SigningRunner` gọi với `online=false, lastOnly=true` sau khi ghép CMS, kết luận `Không hợp lệ` → lỗi file |
| `Base/CmsBuilder` | Dựng `SigningCertificateV2`, signed attributes, gói CMS (detached, CAdES) |
| `Implements/SigningQueueExternal` | `ISigningQueueExternal`: phiên ký **trong bộ nhớ**, một phiên mỗi lô |
| `Implements/TimestampExternal` | `ITimestampExternal`: TSA RFC 3161 Ban Cơ yếu (URL từ `DigitalSignatureSettings.Tsa.Url`, mặc định `TimestampConst.DEFAULT_URL`), băm SHA-256, nonce, retry; client `TimestampConst.HTTP_CLIENT_NAME`, timeout 180 s |
| `Implements/CertificateValidatorExternal` | `ICertificateValidatorExternal`: đọc chứng thư base64 (`LoadTrusted`), dựng chuỗi về CA ghim (`IsTrusted`, `BuildTrustedChain` cho CMS), kiểm trước khi ký (`CheckForSigningAsync`) |
| `Implements/RevocationExternal` | `IRevocationExternal`: OCSP có nonce (BouncyCastle) tới host trong `Revocation:AllowedHosts`, kiểm chữ ký responder / nonce / thời hiệu, trả good / revoked / unknown; `FetchCrlAsync` tải CRL theo địa chỉ trong chứng thư (cùng danh sách host, tối đa 1 MB), kiểm chữ ký CA và thời hiệu |
| `Implements/SigningEvidenceExternal` | `ISigningEvidenceExternal`: gom chứng thư, OCSP, CRL cho DSS trước khi ký (`CollectBeforeSigningAsync`) hoặc sau khi có token TSA (`CollectAsync`); `CoversTimestamp` đối chiếu máy TSA; đệm OCSP và CRL theo chứng thư, dùng chung mọi file và mọi lô |

## Pipeline của một lô

```text
ClaimAsync ──> PrepareAsync ──> SignAsync ──────────> FinishAsync
DB: PENDING→SIGNING  tải PDF, gom DSS, dựng signedAttributes   chờ plugin ký   TSA → ghép CMS → lưu MinIO → DB DONE
   1 worker          PREPARE_WORKERS = 4              REQUEST_BATCH_SIZE = 8   TSA_CONNECTIONS = 4
```

Ba kênh có giới hạn: `claimed` (8), `prepared` (16), `signed` (8). Giới hạn toàn cục: `MAX_RUNNING_BATCHES = 3`
lô song song, số worker prepare = số core CPU, `FINISH_SLOTS = 4` cho bước lưu.

1. **CreateContext** — nạp `Template`, vị trí, ảnh con dấu / chữ ký tay. Chứng thư lấy bản **copy** từ phiên
   (`CopySessionCertificate`).
2. **Prepare** — tải PDF nguồn (lô dự án: đọc từ văn bản, xem [10](../nghiep-vu/10-lo-ky.md#ký-theo-dự-án)); `PdfPreparer` đọc revision, từ chối PDF không hỗ trợ / mã hoá / khoá (`625`–`627`). PDF đã có chữ ký
   chỉ được ký khi template cho phép (`628`). Dữ liệu kiểm tra dài hạn lấy ngay trước bước này và ghi vào phần được ký. Kết quả: `signedAttributes` = băm phần byte theo `ByteRange`.
3. **Sign** — `RequestSignatureAsync` đưa `signedAttributes` vào hàng đợi phiên. Plugin trên máy người dùng long-poll
   `TakeRequestsAsync` (25 giây) rồi trả về `SubmitSignatures`. Quá 120 giây → `634`.
4. **Finish** — `RequestTimestampAsync` xin token TSA trên băm chữ ký, retry với thời gian chờ nhân đôi.
   `PdfSignerExternal.Complete` ghép CMS vào vùng placeholder hex (quá chỗ → `629`). `ISignatureValidatorExternal` kiểm file cuối; thiếu dữ liệu kiểm tra thì
   nối bổ sung (xem [Dữ liệu kiểm tra dài hạn](#dữ-liệu-kiểm-tra-dài-hạn-dss-pades-b-lt)) rồi kiểm lại (không hợp lệ → `631`). Upload private với key `SigningBatchDomainService.BuildSignedObjectKey(lô, thứ tự)`, ghi DB qua
   `MarkFileSignedAsync`, rồi xoá file nguồn.

Hết file: lô `DONE`, `CloseSession`. Lô dừng giữa chừng thì `Pause` hoặc `Fail`.

## Lỗi và cách lô phản ứng

| Tình huống | Kết quả |
|---|---|
| Phiên plugin đóng (rút token, đóng tab, plugin tắt) — `619` | Lô `PAUSED`, lý do `PAUSED_BY_SESSION_REASON` |
| Chờ chữ ký quá 120 s (trình duyệt / plugin ngừng trả lời) — `634` | Lô `PAUSED`, lý do `PAUSED_BY_SIGNATURE_TIMEOUT_REASON`, file về `PENDING` (luật ở `SigningBatchDomainService.ResolveSignPauseReason`) |
| Lô tự dừng (`PAUSED` / `FAILED`) hoặc người dùng tạm dừng | Đóng phiên máy chủ; runner đóng **trước** khi ghi trạng thái để không đóng nhầm phiên của lần ký tiếp |
| TSA lỗi liên tiếp ≥ `TSA_FAILURES_TO_PAUSE` (5) | Lô `PAUSED`, file lỗi `FAILED`, đếm lại khi TSA phục hồi |
| Lỗi riêng một file (PDF hỏng, chữ ký sai `632`, ghi DB lỗi) | Chỉ file đó `FAILED`, lô chạy tiếp |
| Lỗi không lường trước ở `RunAsync` | File `SIGNING` trả về `PENDING`, lô `FAILED` (`FAILED_BY_SYSTEM_REASON`) |
| Máy chủ khởi động lại | `RecoverAsync` pause mọi lô đang `SIGNING` (`PAUSED_BY_RESTART_REASON`) |

## Được / không được

- **Được:** chỉ `SigningRunner` gọi `ISigningQueueExternal` và `ITimestampExternal`. Controller chỉ mở / đóng phiên và đọc tiến độ.
- **Không được:** thêm I/O DB hoặc gọi chậm vào `SignAsync` — nó giữ phiên plugin, làm chậm mọi file của lô.
- **Không được:** tin cờ "đã tin cậy" từ client. Chứng thư chỉ qua `ICertificateValidatorExternal` (`LoadTrusted`, `CheckForSigningAsync`).

## Dữ liệu kiểm tra dài hạn (DSS, PAdES B-LT)

`/DSS << /Certs /OCSPs /CRLs >>` (không `/VRI`) được ghi **trong cùng revision với chữ ký**, trước khi tính `ByteRange`: file ký xong không có byte nào nối thêm sau chữ ký.

| Bằng chứng | Nguồn | Bắt buộc |
|---|---|---|
| Chứng thư người ký, CA trung gian, Root | Chuỗi dựng từ CA ghim | Có |
| OCSP của người ký (do CA trung gian phát) và của CA trung gian (do Root phát) | `IRevocationExternal.CheckAsync` | Có: lỗi thì không nhúng được DSS |
| CRL do Root phát (địa chỉ trong chứng thư CA trung gian, ví dụ `rootcag2.crl`) | `FetchCrlAsync` | Không: tải lỗi thì bỏ, ghi log |
| Chuỗi chứng thư TSA và OCSP của chứng thư TSA | Token TSA + `CheckAsync` | Không: lỗi thì bỏ, ghi log |

- Trước khi ký, OCSP chỉ dùng lại trong `PdfSigningConst.PRE_SIGNING_EVIDENCE_MAX_AGE_SECONDS` (60 giây): bộ kiểm đòi `thisUpdate` không cũ hơn giờ TSA quá `ClockSkewMinutes`. Các file chuẩn bị gần nhau chờ chung một lần hỏi.
- Chứng thư TSA phải biết trước khi ký: `SigningEvidenceExternal` nhớ chứng thư TSA đã gặp, lần đầu xin một token thử trên dữ liệu ngẫu nhiên.
- Nối bổ sung `/DSS` **sau** chữ ký chỉ khi: không lấy được dữ liệu trước lúc ký; file kiểm ra `B-T` (OCSP đã cũ vì chờ ký lâu); hoặc dữ liệu không chứa chứng thư của máy TSA đã đóng dấu. Mỗi lần nối ghi một cảnh báo log. Khi nối, OCSP chỉ dùng lại nếu được yêu cầu **sau lúc file nhận token TSA** (so đồng hồ máy chủ với đồng hồ máy chủ).
- Không lấy được bằng chứng bắt buộc thì file vẫn `DONE` ở mức **B-T** (`SigningBatchFile.PadesLevel`), chữ ký đã có dấu thời gian không bị bỏ; ký tiếp không tự bổ sung DSS.
- File đã có `/DSS` (ký chồng) thì gộp thêm vào các mảng cũ, kể cả mảng là object riêng.
- Lưu ý: Microsoft Edge 158 báo chữ ký **invalid** ("Document has modifications that are not allowed") khi có **bất kỳ** bản nối nào sau chữ ký, kể cả bản chỉ chứa `/DSS`. Vì vậy `/DSS` phải nằm trong phần được ký; file phải nối bổ sung sẽ bị Edge báo như trên dù bộ kiểm của hệ thống vẫn đạt. Ngoại lệ đã đo 28/12/2026 (Edge 159): bản nối gồm `/DSS` kèm dấu thời gian tài liệu (`/DocTimeStamp`, gia hạn ở kho) thì Edge báo mọi chữ ký hợp lệ.
- Revocation của chính Root: chưa có nguồn công bố, chỉ nhúng CRL Root khi tải được.

## Chứng thư tin cậy

`CertificateValidatorExternal` (singleton) nạp **một lần** danh sách CA ghim từ `DigitalSignatureSettings.Trust.Cas` (mỗi dòng `File`, `Sha256`, `Role`
= `Root` hoặc `Intermediate`); cấu hình rỗng thì dùng `CertificateConst.DEFAULT_CAS` (5 file `sh.be.api/Cert/*.crt` của Ban Cơ yếu). Mỗi file đối chiếu
SHA-256 — thiếu file / sai pin thì dòng đó bị bỏ (fail-closed, log cảnh báo). `LoadTrusted(base64)` hỏng → `614`. `IsTrusted` đạt khi dựng được chuỗi
tới **một** Root ghim, `ExtraStore` là mọi Intermediate ghim; `CustomRootTrust` nên **không** tin kho chứng thư Windows, chuỗi dựng với `NoCheck`;
trạng thái thu hồi kiểm riêng bằng OCSP ở `CheckForSigningAsync` (người ký và từng CA trung gian, fail-closed `636` / `637`). Thêm CA mới = thêm dòng cấu hình + file `.crt`, không sửa mã. Plugin liệt kê chứng thư ở máy người dùng, server không đọc kho chứng thư.

Lưu ý: `Trust:Cas` trong `appsettings.json` **thay** danh sách mặc định (mặc định nằm trong mã vì binder .NET nối thêm vào danh sách có sẵn, khai cả hai sẽ trùng dòng).

Lưu ý: Container Linux không có font: `sh.be.api/Dockerfile` chép `Fonts/*.ttf` (Times New Roman lấy từ Windows, **không** đưa lên git) vào `/usr/share/fonts/truetype/times/`
cho `AppearanceFontResolver`. Build với ngữ cảnh là `sh.be/`: `docker build -f sh.be.api/Dockerfile -t sh.be.api .`. Thiếu font thì image vẫn build, khởi động có log cảnh báo và file ký lỗi với câu nêu tên font.
`PdfSigningConst.TIMES_NEW_ROMAN_FILES` chỉ nhận file Times New Roman thật: đừng thêm Liberation Serif, DejaVu Serif… vào danh sách này, vì chữ ký sẽ dựng bằng font khác mà không báo lỗi (trái TT05 Điều 8.1.c).
PDFsharp đổi lỗi của font resolver thành `InvalidOperationException`, nên `PdfAppearanceBuilder.CreateFont` đổi lại thành `635` nêu tên font; image cũng không cài gói font hệ điều hành.
Hệ quả: mẫu chọn Arial / Verdana / Georgia / Courier New chỉ ký được trong container khi chép thêm file font đó vào `Fonts/`.

### Chạy API trong container

```bash
# Trước khi build phải có sẵn hai thứ không nằm trong git: sh.be.api/Fonts/times*.ttf và sh.be.api/Plugins/Ký số plugin.exe
docker build -f sh.be.api/Dockerfile -t sh.be.api .        # đứng ở sh.be/
docker run -d -p 5280:8080 --env-file <file ngoài repo> sh.be.api
```

File biến môi trường: `ConnectionStrings__SO_HOA_DB`, `AuthServer__SecretKey`, `Email__Smtp__Password`, `S3__S3_ACCESS_KEY`,
`S3__S3_SECRET_KEY`, `ASPNETCORE_ENVIRONMENT=Production`. SQL Server ở máy chủ Docker thì Data Source dùng `host.docker.internal,<cổng>`.

Đã kiểm 04/12 với DB dev và MinIO thật: `/health` đạt sau vài giây, đăng nhập và các màn đọc DB chạy, chẩn đoán dịch vụ ký đạt cả 5 mục,
tải file lên rồi đọc lại khớp byte, mẫu Excel / xuất Excel / biên bản nghiệm thu tạo được (Times New Roman), tải bộ cài plugin khớp byte,
ký 1 file mẫu TT05 bằng token thật đạt PAdES B-LT, kiểm lại đủ 5 điều kiện, giờ trên chữ ký đúng `+07:00`.

Lưu ý: image chép cả `appsettings.json` (còn giá trị bí mật tới khi xong [10](10-bi-mat-cau-hinh.md)), đừng đẩy image lên kho công khai.
Lưu ý: khoá DataProtection nằm trong container; triển khai thật phải đặt `DataProtection__KeysPath` vào volume.
Lưu ý: Linux không đọc được phiên bản trong file `.exe`, nên bộ cài tải từ container mang tên không kèm số phiên bản.
Lưu ý: chạy thêm một API trên cùng DB thì Hangfire hai bên cùng nhận job, và lúc khởi động `ISigningRunner.RecoverAsync` xử lý lô đang ký; đừng bật container khi đang có người ký trên DB đó.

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

Lưu ý: Vị trí khối theo `Template` là tỉ lệ trên trang **như mắt người thấy** (pdf.js đã xoay và cắt theo `CropBox`). Đừng đổi `PdfPreparer` về `MediaBox`: trang xoay 90 / 270 sẽ đặt khối sai góc. Mẫu đặt ở trang lớn hơn số trang của file thì file `FAILED` (`643`), không kẹp về trang cuối.

Lưu ý: `signedAttributes` chỉ có `contentType`, `messageDigest`, `signingCertificateV2`, **không** có `signing-time` (ETSI EN 319 142-1 cấm); giờ ký là `/M` (`signedAt`, giờ Việt Nam,
hiện trong mặt chữ ký) và `genTime` của token TSA. Đừng thêm lại signing-time.
