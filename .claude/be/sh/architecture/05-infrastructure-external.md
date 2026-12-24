# Tầng Infrastructure External — sh.be.infrastructure.external

> **Phần 5/9** · trước: [04-infrastructure-data.md](04-infrastructure-data.md) · mục lục: [README.md](README.md)

Dịch vụ bên thứ ba không phải database. Chỉ tham chiếu `sh.be.applications` để implement cổng ra mà application khai báo.
Service và external chỉ nối qua interface: đổi nhà cung cấp không chạm service, sửa service không chạm external.

## Gom theo mục, đặt tên `External`

| Mục | Cổng ra (`applications/Base/Interfaces/External/<Muc>/`) → implement (`external/<Muc>/Implements/`) |
|---|---|
| `Ai` | `ISecretProtectorExternal` → `DataProtectionSecretProtectorExternal` (singleton): `Protect` / `TryUnprotect` theo `purpose` bằng ASP.NET DataProtection; giải mã lỗi (`CryptographicException`, `FormatException` khi chuỗi rác) → `null`. Giữ API key nhà cung cấp AI ([../nghiep-vu/20-ai-nha-cung-cap.md](../nghiep-vu/20-ai-nha-cung-cap.md)) |
| `Ai` (OCR) | `IAiOcrExternal` → `AiOcrExternal` (singleton): `ExtractAsync` gửi một văn bản sang `sh.ai/ocr` (`POST /v1/ocr/extract`, header `X-Internal-Key`), `CheckHealthAsync` gọi `GET /health`. Lỗi nghiệp vụ OCR (`TIMEOUT`, `BAD_JSON`, `EMPTY`...) nằm trong `AiOcrExtractResultDto`, **không ném**; không tới được sh.ai (mất mạng, 401, 5xx) → `918`, giữ lỗi gốc ở `InnerException` để khung tác vụ nền thử lại theo `TransientErrorCodes`. Section `AiOcr` (`BaseUrl`, `InternalKey`, `TimeoutSeconds` mặc định 300 vì một văn bản gọi model nhiều lần). Lưu ý: `InternalKey` đang để trong `appsettings.json` (giá trị local), phải khớp `OCR_INTERNAL_KEY` của sh.ai; sai khoá thì mọi lượt OCR ra `918` |
| `BackgroundJob` | `IBackgroundJobExternal` → `HangfireBackgroundJobExternal`; cấu hình Hangfire ở `Base/HangfireExtensions` |
| `Cache` | Redis dùng chung giữa các instance API ([mục dưới](#cache--redis)); `Base/` (kết nối, health check) + `ITokenRevocationExternal` → `RedisTokenRevocationExternal` (thu hồi token, singleton + `BackgroundService`) |
| `DataReader` | `IDataReaderExternal` → `GoogleSheetReaderExternal`, `IExcelReaderExternal` → `ExcelReaderExternal` (cùng qua `Base/DataReaderExternalBase`); `IPackageFileInspectExternal` → `PackageFileInspectExternal` (SHA-256, số trang, chữ ký, PDF/A từ XMP); `IExcelExternal` → `ExcelExternal`; `IGoogleSheetExternal` → `GoogleSheetExternal`; `IPdfExternal` → `PdfExternal` (PDFsharp: `PdfReportDto` = tiêu đề + dòng thông tin + bảng, A4 dọc, tự xuống dòng, sang trang lặp hàng tiêu đề, không biết nghiệp vụ; chữ đậm do PDFsharp giả lập nên mảnh; font dùng chung với ký số — Lưu ý: ở [09](09-chu-ky-so.md)) |
| `DigitalSignature` | `IPdfSignerExternal`, `ISigningQueueExternal`, `ITimestampExternal`, `IRevocationExternal`, `ICertificateValidatorExternal` → `...External` cùng tên (singleton). Xem [09-chu-ky-so.md](09-chu-ky-so.md) |
| `Mail` | `IMailExternal` → `MailExternal`; HTML ở `Mail/Templates/` (embedded resource: `AccountCreated`, `ProjectDeadline`), đọc qua `Base/MailTemplateLoader` |
| `SignalR` | `ISignalRExternal` → `SignalRExternal` (singleton); hub, tracker, cấu hình ở `Base/` |
| `Storage` | `IFileStorageExternal` → `S3FileStorageExternal` (MinIO); `IFileDownloadExternal` → `HttpFileDownloadExternal`; `ISampleFileExternal` → `SampleFileExternal` (PDF nhúng `Storage/Files/*.pdf`); `IPluginSetupExternal` → `PluginSetupExternal`; `IPackageArchiveExternal` → `PackageArchiveExternal` (dựng ZIP TT05: tự tải file nguồn, ghi XML bằng `Base/PackageXmlBuilder`, 4 xsd nhúng `Storage/Files/*.xsd`, tự tải ZIP lên; `onStepDone` tuỳ chọn gọi sau mỗi file tải xong và sau khi nén để nơi gọi báo nhịp sống — [../nghiep-vu/33-dong-goi-dung-goi.md](../nghiep-vu/33-dong-goi-dung-goi.md)) |

- Mỗi mục: `Implements/` (lớp implement cổng ra), `Base/` (lớp nền, helper, cấu hình). Không có `Models/`: class dữ liệu nội bộ đặt cuối file sinh ra / dùng nó (vd `PdfRect` trong `PdfPreparer.cs`).
  DTO ở `applications/Base/Dtos/<Muc>/`. Tên: `I<Ten>External` → `<NhaCungCap><Ten>External`, field trong service `_<ten>External`.
- `IRequestContext`, `IAuthorizationStateProtector` do **api** implement → `Base/Interfaces/Api/`, không hậu tố. `DataReader/` gom đọc / ghi mọi bên thứ ba.

Lưu ý: Khoá DataProtection mặc định nằm trong hồ sơ user / container: build lại container là sinh khoá mới, mọi API key AI đã lưu thành rác (`907`) và link xác thực Google đang dở hỏng. Production phải đặt `DataProtection:KeysPath` (appsettings, mặc định rỗng = giữ hành vi cũ) **và mount volume Docker** tới đường dẫn đó; có giá trị thì `Program.cs` gọi `PersistKeysToFileSystem` + `SetApplicationName("sh.be")`. Đừng "sửa" bằng cách lưu key chữ thường.

## BackgroundJob — Hangfire

`AddHangfireBackgroundJob(connectionString, BackgroundJobSettings)`: Hangfire 1.8.25 trên `SO_HOA_DB`, schema `hangfire` (11 bảng **tự tạo**, ngoài EF migration).

- Retry `RETRY_ATTEMPTS = 2`, trừ `UserFriendlyException` (`ExceptOn`: lỗi nghiệp vụ Failed ngay). Khi `BackgroundJob:Enabled` dựng **3 server**: queue
  `default` (`WorkerCount`), `export` (`ExportWorkerCount`, tên `{máy}:export`), `import` (`IMPORT_WORKER_COUNT = 1`, tên `{máy}:import`) → `serverCount = 3`. Job cần **không retry với mọi lỗi** (import Excel) tự bọc lỗi khác thành `UserFriendlyException`: `applications` không tham chiếu Hangfire nên không gắn được `[AutomaticRetry]`.
- Cổng ra: `AddOrUpdateRecurring` / `TriggerRecurring` / `FindRecurring` (job định kỳ); `Schedule<TJob>(job, queue, delay)` (hẹn chạy sau `delay`, trả jobId; tác vụ nền dùng để thử lại); `Enqueue<TJob>(job, queue, parameters)` (tham số ghi **cùng lúc**
  tạo job, `IBackgroundJobClientV2.Create`); `FindJob(jobId, names)` (không có / hết hạn / id không phải số → `null`; `0` chờ, `1` chạy, `2` xong, `3` Failed /
  Deleted; `ErrorMessage` chỉ khi lỗi là `UserFriendlyException`; `Result` = giá trị job trả về khi Succeeded); `HasServerForQueue` (server nghe queue có heartbeat trong `SERVER_ALIVE_SECONDS = 90`).
- Job là class thường ở `applications/Module/<M>/Jobs/`, `AddScoped` nhóm `// jobs`, người thao tác `SYSTEM_USER`. Định kỳ: thêm cron vào
  `BackgroundJobScheduleSettings` + `api/Worker/RecurringJobRegistrar` (giờ VN); theo yêu cầu: `Enqueue`. Ví dụ [15](../nghiep-vu/15-han-du-an.md), [14](../nghiep-vu/14-ho-so-xoa-xuat.md#xuất-excel-chạy-nền).
- `UseHangfireBackgroundJobDashboard(isReadOnly)` mở `/hangfire` sau `UseAuthorization()`, chỉ đọc khi **không** phải Development;
  `GET api/v1/core/background-job/connection` (`[AllowAnonymous]`) trả `{ isConnected, serverCount }`, lỗi storage → `isConnected = false`.

Lưu ý: Đổi tên class / method / namespace của job khi DB còn job chờ hoặc lịch đã đăng ký thì Hangfire không tìm thấy kiểu, job lỗi: đợi hàng đợi trống hoặc
xoá job cũ trên dashboard. Tham số job serialize JSON vào DB: chỉ truyền DTO nhỏ và chuỗi, không entity / `byte[]`. `JobParameter` lưu JSON (`"abc"` có ngoặc
kép) nên đọc phải qua `SerializationHelper.Deserialize`. Lưu ý: Múi giờ lịch là `BaseService.VietnamTimeZone` (tên Windows); chạy Linux phải đổi.
Lưu ý: Mọi app trỏ cùng DB đều là server Hangfire: máy đồng đội chạy code cũ vẫn nhận job queue `default` mà không có kiểu job mới → Failed.
Lưu ý: Namespace `...external.BackgroundJob` trùng lớp tĩnh `Hangfire.BackgroundJob` (CS0234): inject client, đừng gọi lớp tĩnh, đừng đổi tên mục. Lưu ý: Dashboard và API kết nối **không cần đăng nhập** theo yêu cầu (`AnonymousDashboardAuthorizationFilter`); muốn khoá thì thay filter, đừng thêm `[Authorize]`.

## SignalR — đẩy tin realtime

`AddSignalRNotification()` (`#region signalr`) đăng ký SignalR + `SignalRConnectionTracker` (singleton, `connectionId → userId`);
`MapSignalRNotificationHub(JwtBearer)` map `NotificationHub` tại `/hubs/notification` (`SignalRConst.HUB_PATH`), bắt buộc token, CORS
`SignalRPolicy`. WebSocket không gửi được header nên JwtBearer `OnMessageReceived` đọc query `access_token` (chỉ đường dẫn hub). Gửi theo
user (`NameIdentifier`, map từ `sub`) bằng `ISignalRExternal.SendToUserAsync(userId, eventName, payload)`, dùng được cả trong job Hangfire.
Hub **không** có method cho client gọi. Test: `GET api/v1/core/signalr/connection` (`[AllowAnonymous]`, `{ isConnected, connectionCount }`);
`POST .../ping` (cần token) đẩy sự kiện `Ping` `{ message, sentDate }` tới mọi kết nối của người gọi.
Lưu ý: Client SignalR gửi credentials nên `SignalRPolicy` phải `AllowCredentials`; `AllowedHosts = *` mà dùng `WithOrigins("*")` thì app **chết lúc
khởi động**. Giữ `SetIsOriginAllowed` (có `*` → mọi origin, không thì đúng danh sách). Lưu ý: Tracker trong RAM: chỉ đúng với **một** instance.

## DataReader

`IDataReaderExternal` dùng **template method**: `DataReaderExternalBase` viết luồng chung (bỏ ô trống, trim header; `GetHeadersAsync` kiểm
`headerRowIndex >= 1` → `400`; `ReadTableAsync` trim mọi ô, **giữ** ô trống để đúng cột, dòng `1` là header, `SheetRowNumber` = số dòng thật),
lớp con chỉ override `ReadHeaderRowsAsync`, `ReadHeaderCellsAsync`, `ReadRowsAsync`. `GoogleSheetReaderExternal` dùng **service account**
(`CredentialsPath`, `sh.be.api/Credentials/` trong `.gitignore`): link sai `202`, `GoogleApiException` `203`, không có sheet `204`; chia sẻ cho `client_email`. `ExcelReaderExternal`: `source` = `fileKey` MinIO, ClosedXML `GetFormattedString` (ngày / số / công thức đúng như người dùng thấy), giữ dòng trống giữa, tải lỗi / không mở được → `343`.
Lưu ý: Hai nguồn tách DI bằng interface đánh dấu `IExcelReaderExternal : IDataReaderExternal`; nguồn mới làm tương tự, đừng `AddScoped` thêm cùng `IDataReaderExternal` (DI trả implement đăng ký sau cùng). Lưu ý: Dùng `CredentialFactory.FromFile<ServiceAccountCredential | UserCredential>(...)`, **không** `GoogleCredential.FromFile` (CS0618).

`IGoogleSheetExternal` ghi bằng **Gmail** (OAuth), nhận `SpreadsheetAccountDto` từ `ProjectConfig` ([08](../nghiep-vu/08-cau-hinh-du-an.md)):

| Method | Việc |
|---|---|
| `BuildAuthorizationUrl` / `ExchangeRefreshTokenAsync` | Link consent (`prompt=consent`) / đổi `code` lấy refresh token; lỗi → `207` |
| `CreateSpreadsheetAsync(account, title, sheetName)` | Drive `files.create` trong `FolderId`, đổi tên sheet `0` (lỗi thì xoá file); lỗi → `205` |
| `RenameSpreadsheetAsync` / `TryRename...` / `TryDeleteSpreadsheetAsync` | Drive `files.update` / `files.delete`; lỗi → `206`, bản `Try` trả `false` |
| `ExtractSpreadsheetId(url)` / `GetSheetNamesAsync(account, url)` | Tách id từ link (sai → `202`) / Sheets `spreadsheets.get` (`sheets.properties.title`), tên tab đúng thứ tự trong file; lỗi Google → `203` |
| `WriteTableAsync(account, url, sheetName, startRow, headers, rows)` | Không có tab → `204`; lưới thiếu dòng / cột thì `appendDimension`; `values.update` RAW từ `A<startRow>` (tiêu đề + dữ liệu, mỗi dòng đệm `""` tới hết số cột của lưới để ghi đè ô cũ bên phải), lô 5.000 dòng, rồi mới `values.clear` các dòng dư phía dưới; dòng trên `startRow` giữ nguyên; lỗi Google → `206`, riêng 429 / 5xx ném nguyên cho Hangfire thử lại |

`Base/GoogleOAuthFlowFactory` dựng flow + `UserCredential` (scope `drive` + `spreadsheets`), `Base/GoogleSheetUrl` đổi URL ↔ id. Token hết hạn / bị thu hồi → `207`.
Lưu ý: `WriteTableAsync` không nguyên tử: lỗi giữa các lô để lại tab ghi dở (dòng đầu là dữ liệu mới, dòng sau còn cũ) nhưng không bao giờ trống; vì ghi trước xoá sau nên chạy lại là đúng. `values.clear` chỉ xoá giá trị, định dạng còn.
Lưu ý: Ghi bằng service account thì Google trả `403 storageQuotaExceeded` (không có dung lượng) — đừng quay lại. Lưu ý: Consent screen **Testing**: token hết hạn sau 7 ngày.

`IExcelExternal` (ClosedXML): `CreateTemplate(templateName, headers)` = `CreateTable` không có dòng dữ liệu, tên file thêm `_template`;
`CreateMultiSheetTemplate(templateName, sheets)` như `CreateTemplate` nhưng mỗi `ExcelSheetTemplateDto` một sheet; `WriteMultiSheetTable(stream, sheets)` (thêm Task 93) ghi thẳng ra stream đích, không giữ bản `byte[]`. `CreateTable` nhận tuỳ chọn `numberColumnIndexes`: ô của cột đó đọc được thành số (`InvariantCulture`) thì ghi kiểu số, `#,##0` hoặc `#,##0.##` khi có phần lẻ, căn phải; chuỗi rỗng để trống, chữ giữ chữ; không truyền thì mọi ô là chữ như cũ (dùng ở Excel tiền công). Cả ba dùng chung `CreateWorkbook` + `AddWorksheet` (header dòng `1` in đậm + freeze, giãn cột theo 200 dòng đầu, kẹp rộng 8–60). Luật tên sheet / file Excel (31 ký tự, ký tự cấm) ở `Base/ExcelNaming`. Controller trả `File(...)`; lỗi vẫn trả `ApiResponse`. Lưu ý: Hai tên sheet trùng nhau sau khi cắt 31 ký tự thì ClosedXML ném lỗi — chưa xử lý vì 6 tên schema đóng gói hiện tại không trùng.

## Storage, Mail

- `IFileStorageExternal`: `UploadAsync` `PublicRead` trả URL công khai (ảnh mẫu chữ ký), `UploadPrivateAsync` cho file nguồn / bản ký; lỗi
  `209`. `DownloadAsync` (nạp RAM) / `DownloadToAsync` (chép thẳng vào stream đích, cho file lớn) lỗi `210`. `GetTemporaryUrl` = link ký sẵn kèm tên gốc, mặc định tải về (`attachment`), `isInline: true` thì mở xem trong trình duyệt (link xem bản ký của văn bản); `ExistsAsync` (thêm Task 93) HEAD object, 404 → `false`, lỗi khác `210`. Lỗi `209` / `210` giữ `AmazonS3Exception` ở `InnerException` để khung tác vụ nền thử lại khi 5xx. `Delete*` chỉ log khi lỗi. Section `S3`; thiếu URL / bucket → `208`; `ForcePathStyle = true`. Lưu ý: Bucket phải tạo sẵn, thiếu thì upload `209`.
- Tải lên / tải xuống lỗi đường truyền (`IOException`, `HttpRequestException`, S3 5xx) thử lại `StorageConst.TRANSFER_ATTEMPTS` lần,
  giãn cách tăng dần; `DownloadToAsync` chỉ thử lại khi stream đích tua được. Luồng tua được dài hơn `MULTIPART_PART_SIZE_BYTES` (50 MB)
  thì tải lên nhiều phần, gửi song song `MULTIPART_PARALLEL_PARTS` phần (mỗi phần một bộ đệm RAM), một phần hỏng thì dừng các phần khác
  và huỷ upload. Lưu ý: MinIO sau Cloudflare chặn thân request > 100 MB và hay trả 520 / 522, nên PutObject một lần với file lớn luôn hỏng.
- Lưu ý: MinIO **bỏ qua ACL `public-read` của từng object**: ảnh dấu / chữ ký tay trả `403` dù đã đẩy bằng `PublicRead`. Mỗi môi trường phải thêm bucket policy cho `s3:GetObject` trên `arn:aws:s3:::<bucket>/digital-signature/template/*` (thêm vào các statement đang có, không ghi đè). Ai có link đều xem được ảnh; bản ký và file nguồn vẫn riêng tư.
- `IFileDownloadExternal.OpenPdfAsync`: trả **stream** (không nạp RAM); không phải http(s), lỗi mạng / HTTP, `Content-Type` lạ → `315`.
  Dùng client tên `FileDownload` (`HttpConst.FILE_DOWNLOAD_HTTP_CLIENT_NAME`) với `HttpFileDownloadExternal.CreateHandler`: lúc mở kết nối
  phân giải tên miền, có IP nội bộ (loopback, 0/8, 10/8, 100.64/10, 169.254/16, 172.16/12, 192.0.0/24, 192.168/16, 198.18/15, từ 224 trở lên, IPv6 link-local / ULA / multicast, và IPv4 nhúng trong NAT64 / 6to4 / IPv4-compatible) → `354`, chặn
  SSRF qua link văn bản, cả khi redirect hay tên miền đổi IP. Host tin cậy: host của `S3:S3_URL` (luôn có) + `FileDownload:AllowedPrivateHosts`. Tắt proxy (`UseProxy = false`).
  Lưu ý: màn xem PDF (`proxy-file`) tải cả link kho của hệ thống qua HTTP → nếu bỏ host `S3_URL` khỏi danh sách tin cậy mà máy chủ phân giải nó ra IP nội bộ thì mọi văn bản không xem được.
- `IPluginSetupExternal`: whitelist `PluginSettings.SupportedVersions` (`IOptionsMonitor`, sửa appsettings không cần build) + bộ cài
  `sh.be.api/Plugins/` đúng tên `PluginConst.SETUP_FILE_NAME`. Lưu ý: Exe ~160 MB trong `.gitignore`: máy chủ phải chép tay, thiếu thì `613`.
- `IMailExternal`: `SendAsync`, `SendAccountCreatedAsync`, `SendProjectDeadlineAsync`; tiêu đề + HTML ở tầng ngoài; section `Email`. Lưu ý: Đổi chỗ embedded resource (`Mail/Templates`, `Storage/Files`) phải sửa cả csproj và `FilesNamespace` của `SampleFileExternal` / `PackageArchiveExternal` — build qua nhưng đọc ra `null`. Bẫy: Git Windows (`autocrlf`) checkout `.xsd` thành CRLF nên file nhúng lệch byte gói mẫu (LF); `PackageArchiveExternal.ReadResource` bỏ `\r` khi đọc, đừng xoá bước đó hay "sửa" bằng cách lưu file CRLF.

## Cache — Redis

`AddRedisCache(chuỗi ConnectionStrings:Redis)` (`#region redis`) đăng ký `RedisConnection` singleton: `StackExchange.Redis` chỉ nằm trong project này, `AbortOnConnectFail = false`, thời gian chờ ở `RedisConst`, khoá có tiền tố `sh:`. Chuỗi rỗng → không kết nối, không health check, app chạy như chưa có Redis. Có chuỗi → health check `redis` báo **Degraded** (không Unhealthy) khi mất kết nối, tự nối lại; cảnh báo log tối đa 1 dòng / phút. `TryGetDatabase()` trả `null` khi chưa cấu hình hoặc mất kết nối: nơi dùng phải tự chạy chế độ dự phòng; `TryGetMultiplexer()` cho nơi cần pub/sub và `SCAN`. Thu hồi token: Redis giữ bền, mỗi instance giữ bản sao RAM (nạp lúc khởi động + mỗi 5 phút, pub/sub báo ngay), Redis sập vẫn chạy ([40-thu-hoi-token.md](../nghiep-vu/40-thu-hoi-token.md)).
Chạy cùng máy BE: `sh.be/docker-compose.yml` (redis:7-alpine, mật khẩu `REDIS_PASSWORD`, AOF, cổng 127.0.0.1). Mặc định `appsettings.json` trỏ Redis Windows 6379 không mật khẩu; dùng Docker thì đặt `REDIS_PORT` (vd. 6380, vì 6379 đã có service) và user-secrets có mật khẩu đè lên. Đã kiểm 05/12: chuỗi rỗng, Redis bật / tắt giữa chừng / tắt lúc khởi động đều không làm API lỗi.

## Thêm một dịch vụ ngoài

1. Chọn mục theo **tác dụng** (đọc / ghi dữ liệu → `DataReader`, file → `Storage`…); chỉ mở mục mới khi không khớp mục nào.
2. `I<Ten>External` ở `applications/Base/Interfaces/External/<Muc>/` (DTO ở `Base/Dtos/<Muc>/`); implement ở `external/<Muc>/Implements/`.
3. DI ở nhóm `// third-party services`. External **không** tham chiếu `domain` / `infrastructure.data`; application không tham chiếu external.

Lưu ý: Gửi mail đang chạy trong transaction của `UserService.Create` ([02-applications.md](02-applications.md)). Dịch vụ ngoài mới đừng gọi trong transaction DB nếu tránh được (`TemplateService.UpdateConfig` đẩy ảnh trước, xoá ảnh cũ sau commit).

> **Tiếp:** [06-shared.md](06-shared.md) — shared kernel dùng chung.
