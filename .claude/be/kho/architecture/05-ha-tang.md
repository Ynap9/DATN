# Hạ tầng và cấu hình

> **Phần 5/10** · trước: [04-api-auth.md](04-api-auth.md) · tiếp: [06-conventions.md](06-conventions.md) · mục lục: [README.md](README.md)

## Cấu hình

| Khoá | Ở đâu |
|---|---|
| `ConnectionStrings:KHO_DB` (`127.0.0.1,14330`, catalog `KHO_DB`) | user-secrets |
| `AuthServer:SecretKey` (32 byte) | user-secrets |
| `AuthServer:ClientSecret` (trùng `authClientSecret` ở environment app `kho`) | appsettings.json (commit, chấp nhận lộ trên repo public) |
| `Seed:Admin:UserName / Email / Password` | user-secrets |
| `Email:Smtp:UserName / Password`, `Email:DefaultFromAddress`, `S3:S3_ACCESS_KEY / S3_SECRET_KEY` | user-secrets |
| `OpenSearch:Url / UserName / Password / CertificateSha256 / IndexPrefix` (máy chủ tìm kiếm; `Url` trống là chưa cấu hình) | appsettings.json |
| `AllowedOrigins` (`http://localhost:4300`, tách `;`), `AuthServer:Authority / AppUrl`, `S3:S3_URL / S3_BUCKET`, `BackgroundJob:*` | appsettings.json |
| `Plugin:SupportedVersions`, `DigitalSignature:*` (TSA, chứng thư tin cậy, OCSP / CRL), `Packaging:*`, `Archive:Code / Name` (mã, tên cơ quan lưu trữ ghi vào AIP và đóng lên bản đọc cho độc giả; Development là `KHO_DEV`; `Name` trống thì bản đọc báo `3044`) | appsettings.json |

`appsettings.json` để trống mọi bí mật trừ `AuthServer:ClientSecret` (nằm sẵn trong bundle JS của FE nên không giấu được).
Lưu ý: user-secrets đè `appsettings.json` khi chạy Development; máy nào còn khoá `AuthServer:ClientSecret` trong user-secrets mà khác giá trị commit thì FE đăng nhập lỗi `invalid_client`, xoá khoá đó. UserSecretsId của `kho.be.api` khác sh.be.

```bash
dotnet user-secrets list --project kho.be/kho.be.api
dotnet user-secrets set "Seed:Admin:Password" "<mat-khau>" --project kho.be/kho.be.api
```

Bẫy: đừng đặt nguồn CORS vào `AllowedHosts`. Khoá đó cũng là bộ lọc Host của ASP.NET Core, và giá trị dạng `http://localhost:4300`
khiến mọi request bị trả 400. Nguồn CORS đặt ở `AllowedOrigins`, còn `AllowedHosts` giữ `*`.

## Hangfire

- Lưu trong `KHO_DB`, schema `hangfire` (tự tạo khi khởi động). Server nghe queue `default` / `export` / `import` (import 1 worker).
- Dashboard `/hangfire` chỉ mở ở Development.
- Job định kỳ đăng ký trong `RecurringJobRegistrar`, lịch đọc từ `BackgroundJob:Jobs`. Job nhắc hạn nộp lưu trữ lịch sử `SubmissionDue` (`0 7 1 * *`): [10-4](10-4-thu-nop-ho-so-qua-trinh.md). Job sao lưu `BackupIncremental` / `BackupFull` / `BackupPurge`: [08-2](08-2-luu-tru-sao-luu.md). Job kiểm chữ ký `SignatureCheck` (`0 2 2 * *`): [08-3](08-3-luu-tru-kiem-chu-ky.md).

Bẫy: không trỏ Hangfire của kho vào DB của sh.be. Hai server cùng nghe queue `default` sẽ nhận job của nhau và gọi handler không tồn tại.

## SignalR

Hub `/hubs/notification`, xác thực JwtBearer, policy CORS riêng. Sự kiện: `BackgroundTaskUpdated`, `NotificationCreated`,
`NotificationRead`, `Ping`. `ISignalRExternal.SendToUserAsync(userId, ...)` gửi theo `sub` của token.

## MinIO / S3

Bucket `kho`, thư mục `sip/`, `aip/`, `dip/`, `backup/` (`StorageConst`); ký số ghi `digital-signature/template`,
`digital-signature/signing-batch/<lô>/{source,signed,zip}`; đóng gói ghi `packaging/<phiên>/{source,packages}`. Upload dùng `UseChunkEncoding = false` vì MinIO nằm sau
Cloudflare. Code không tự tạo bucket (sh.be cũng không tạo); chưa có bucket thì health báo `minio` Degraded.

Bộ sao lưu thứ hai là bucket riêng (`Backup:Secondary`, khoá đặt trong user-secrets như `S3`), client riêng `S3BackupStorageExternal`;
cấu hình và bẫy MinIO / Cloudflare ở [08-2](08-2-luu-tru-sao-luu.md).

## OpenSearch

`ISearchExternal` / `OpenSearchExternal` (thư viện `OpenSearch.Client`, một bản cho cả tiến trình), chờ tối đa 3 giây (ghi lô: 30 giây), không tự gọi lại.
Văn bản được đưa lên bằng tác vụ nền; phần tìm ở [19](19-tim-toan-van.md). Chưa cấu hình hoặc máy chủ hỏng thì kho vẫn chạy.

- Đồ án dùng tài khoản `admin` của OpenSearch; chạy thật nên tạo tài khoản riêng chỉ có quyền trên chỉ mục `kho-*`.
- Máy chủ dùng chứng thư mẫu của image nên kho chỉ nhận đúng chứng thư có mã SHA-256 ở `OpenSearch:CertificateSha256`. Đổi chứng thư thì
  sửa khoá này; để trống thì kiểm chứng thư theo cách thông thường.

Chỉ mục trang văn bản (`CreatePageIndex`, cấu trúc theo `SearchPageDto`, hằng ở `OpenSearchConst`):

- Mỗi trang một dòng, khoá `{documentId}-{pageNumber}`. Trang không có chữ vẫn có dòng để tìm được theo đặc tả.
- Code chỉ gọi tên thay thế `kho-pages`; chỉ mục thật là `kho-pages-v1`. Đổi cấu trúc thì tạo bản v2, nạp đủ rồi chuyển tên thay thế.
- Trường chữ giữ bản có dấu (`subject`) và bản bỏ dấu (`subject.fold`). `hoà` / `hòa`, `uỷ` / `ủy`, `kỹ` / `kĩ`, `quý` / `quí` là một.
  Số, ký hiệu, mã phải khớp cả chuỗi, không phân biệt hoa thường và dấu (`qd-ubnd` ra `QĐ-UBND`).
- Bảng viết tắt (`ABBREVIATIONS`) chỉ áp lúc tìm. Sửa bảng thì đóng chỉ mục, cập nhật cấu hình, mở lại; không phải nạp lại dữ liệu. Không thêm
  từ nhiều nghĩa (TT, CP, KH, BC, CV, CT, HĐ, TB, CTr); từ bỏ dấu thành từ khác (NĐ) thì để ở `ACCENTED_ABBREVIATIONS`.
- Quy tắc dấu và i / y (`TONE_MAPPINGS`, `I_Y_RULES`) áp cả lúc lưu, nên sửa thì phải tạo bản chỉ mục mới và nạp lại dữ liệu.

Hàng đợi (`SearchOutbox`): service nào đổi trạng thái, đặc tả, nhóm hoặc mức công bố của hồ sơ thì gọi `ISearchIndexService.Enqueue(dossierId)`
**trước** `SaveChanges`, để hai việc cùng lưu. Thêm đường đổi hồ sơ mới mà quên gọi thì kết quả tìm bị cũ.
`SearchIndexJob` chạy mỗi phút (`ProcessQueueAsync`): đang sao lưu hoặc lượt trước chưa xong thì bỏ qua; lỗi thì chờ gấp đôi, tối đa 1 giờ. Chữ PDF tách
một lần bằng PdfPig (`PdfTextExternal`), lưu ở `DocumentPageText`. Chỉ hồ sơ Đang lưu, không Mật mới có trong chỉ mục; xoá chỉ mục thì lượt sau tự
nạp lại. Trang chữ hỏng (`VietnameseTextUtils.IsBroken`) chỉ tìm được theo đặc tả.

Lưu ý: cấu trúc để `strict`, nên thêm thuộc tính vào `SearchPageDto` mà không khai trong `CreatePageIndex` thì ghi bị từ chối (400); `kho.be.tests` có
test so hai bên.
Lưu ý: khoá riêng của chứng thư mẫu là công khai, chỉ chấp nhận trong mạng nội bộ; chạy thật phải thay chứng thư riêng.

## Mail

`MailExternal` gửi qua SMTP; mẫu `Mail/Templates/AccountCreated.html` là embedded resource. Thêm mẫu mới: file `.html` cạnh mẫu cũ,
lớp `XMailTemplate` đọc qua `MailTemplateLoader`, tên file khai ở `MailTemplateConstants`.

## Health

`/health` và `GET api/v1/core/system/health` (đệm 10 giây). DB lỗi thì Unhealthy (503); MinIO, Hangfire, OpenSearch lỗi hoặc OpenSearch chưa cấu hình thì Degraded.
Không kiểm Redis, không kiểm AI.

## Log, Docker

- NLog ghi ra console và `${basedir}/Logs` (thư mục chạy, đã ignore). Không ghi vào thư mục mã nguồn.
- `docker build -f kho.be.api/Dockerfile -t kho.be.api .` chạy trong thư mục `kho.be`. Image không chứa bí mật; khi chạy thì truyền
  chúng bằng biến môi trường (`ConnectionStrings__KHO_DB`, `AuthServer__SecretKey`...).

## File đi kèm API

`Cert/` (chứng thư CA Ban Cơ yếu), `Plugins/Ký số plugin.exe` (bộ cài plugin, sinh bằng `dong-goi.ps1` của repo plugin), font Times New Roman
(chữ ký TT05, biểu mẫu) tìm ở thư mục font hệ thống và `PdfSigningConst.FONT_SEARCH_DIRECTORIES`; repo chưa có thư mục `Fonts/`. Plugin chỉ nhận origin trong danh sách của nó: kho cần plugin từ 3.2.0 (thêm `localhost:4300`);
domain thật của kho thêm vào plugin khi deploy.
