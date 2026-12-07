# Nhà cung cấp AI (module Ai)

> **Phần 20/22** · trước: [19-nhom-nhan-vien.md](19-nhom-nhan-vien.md) · mục lục: [README.md](README.md)

Mọi lời gọi AI đi qua **một cửa**: model, prompt, cách chọn model là **dữ liệu** trong DB, Admin thêm model / đổi prompt không sửa code;
code chỉ biết vài giao thức gọi; dữ liệu cơ quan không gửi ra API public. Module `Ai` tách riêng (schema `ai`, route `api/v1/ai`, lỗi
`901`–`999`), người phụ trách: thành viên Thi công. Task 19, 2026-10-27: nền móng 5 bảng + 8 API nhà cung cấp; Task 20–22 làm model, prompt, cấu hình dự án.

## Năm bảng (migration `Add_AiModule`, chạy một lần)

| Bảng | Vai trò | Trạng thái Task 19 |
|---|---|---|
| `AiProvider` | Một điểm gọi: endpoint + key + giao thức + phạm vi; một nhà cung cấp chạy nhiều model | Đủ hành vi + 8 API |
| `AiModel` | Model thuộc một nhà cung cấp (`ProviderId`), `Code` duy nhất toàn hệ thống | Task 117: đủ hành vi + 5 API ([Model AI](#model-ai)) |
| `PromptTemplate` | Prompt có phiên bản theo loại văn bản; `Create` luôn `DRAFT` | Task 21 thêm nháp / xuất bản / lưu trữ + 7 API ([27](27-ai-prompt.md)) |
| `PromptFieldConfig` | Cấu hình từng trường trong prompt (`OutputKey`, `NormalizeRule`) | Task 21 thêm `Update`; `OutputKey` nới lên `nvarchar(450)` ([27](27-ai-prompt.md)) |
| `ProjectAiConfig` | AI của dự án + loại văn bản: model chính / dự phòng, prompt | API lưu / đọc / xoá ở [43](43-ai-cau-hinh-du-an.md) |

DB tự chặn: `(DocumentTypeId, Version)` của prompt **không** filter (số phiên bản không dùng lại, kể cả bản đã xoá); mỗi loại văn bản tối đa
một prompt `PUBLISHED` (filter `[Status] = 'PUBLISHED' AND [Deleted] = 0`). FK sang `construction` là `Restrict`, nhưng `Project`, `DocumentType`,
`DocumentField` đều xoá mềm nên FK **không** chặn xoá trên ứng dụng — chặn / bỏ qua trường đã xoá là việc của [27](27-ai-prompt.md) và Task 22.

## Luật nhà cung cấp

| # | Luật | Sai → |
|---|---|---|
| R1 | `Code` trim + chữ thường, khớp `^[a-z0-9][a-z0-9-]{1,49}$`; **không sửa** sau khi tạo; duy nhất trong nhà cung cấp chưa xoá (xoá rồi dùng lại được) | `400` / `902` |
| R2 | `Name` trim, bắt buộc, ≤ 200, được trùng | `400` |
| R3 | `Protocol` ∈ `OPENAI_COMPAT`, `ANTHROPIC`, `GEMINI`, `CUSTOM_HTTP`; đã có model chưa xoá thì không đổi được | `400` / `904` |
| R4 | `Scope` ∈ `LOCAL`, `PUBLIC`, bắt buộc chọn; đổi được, audit ghi "Đổi phạm vi LOCAL -> PUBLIC" | `400` |
| R5 | `BaseUrl` http/https tuyệt đối, không query / fragment / **`user:pass@`**, ≤ 500, lưu bỏ `/` cuối | `400` |
| R6 | `TimeoutSeconds` 5–600 (mặc định 120), `MaxConcurrency` 1–32 (mặc định 2), `RateLimitPerMinute` `null` hoặc 1–10000 | `400` |
| R7 | `ExtraHeaders` ≤ 20 cặp, tên `^[A-Za-z0-9-]{1,100}$`, giá trị trim ≤ 500 không xuống dòng, JSON ≤ 4000; trùng tên (không phân biệt hoa thường), tên cấm (`Authorization`, `Proxy-Authorization`, `X-Api-Key`, `Api-Key`, `X-Goog-Api-Key`, `Cookie`, `Host`, `Content-Type`, `Content-Length`) hoặc trùng `ApiKeyHeaderName` | `400` |
| R8 | API key: đặt / thay / xoá qua `PUT {id}/api-key`; rỗng / `null` / toàn khoảng trắng = xoá; có giá trị thì trim, 1–1000 ký tự, không khoảng trắng | `400` |
| R9 | Tắt (`IsActive` true → false) bị chặn khi có `ProjectAiConfig` chưa xoá dùng model chưa xoá của nhà cung cấp làm model chính / dự phòng | `905` |
| R10 | Xoá mềm; còn model chưa xoá → chặn; xoá thì xoá luôn key (`ApiKeyEncrypted`, `ApiKeyHash` = `null`) | `903` |
| R11 | Quyền chỉ Admin / SuperAdmin có sẵn: 5 key `Function.Ai.Provider.*`; Leader / Data / QA không có | `403` |
| R12 | `OPENAI_COMPAT` → `Authorization: Bearer {key}`, `ANTHROPIC` → `x-api-key`, `GEMINI` → `x-goog-api-key`: 3 giao thức này `ApiKeyHeaderName`, `ApiKeyHeaderPrefix` phải `null`. `CUSTOM_HTTP`: tên header tuỳ chọn (được dùng tên cấm ở R7), prefix ≤ 20 chỉ khi có tên header, **không** trim (giữ `"Bearer "`); tên `null` = API không cần key | `400` |

Luật R1–R6, R12 nằm trong `AiProvider.Create` / `Update`; R7 ở `AiProviderDomainService.NormalizeExtraHeaders`; R8 ở `AiProviderDomainService.ValidateApiKey` / `HashApiKey`; R3, R9, R10, mã trùng
ở `AiProviderDomainService`. Lỗi định dạng trả `ApiResponse` mã `400` kèm thông điệp tiếng Việt cụ thể.

## Bảo mật API key

- DB giữ `ApiKeyEncrypted` (DataProtection, purpose `sh.be.ai.provider-api-key` — gateway cần key gốc để gọi AI) và `ApiKeyHash`
  (SHA-256 hex chữ thường — để nhận diện). Không lưu key chữ thường ở đâu; không chỉ lưu hash vì hash một chiều thì không gọi được AI.
- API đọc (paging, dropdown, chi tiết) chỉ trả `hasApiKey` + `apiKeyFingerprint` (8 ký tự đầu của hash).
- Key gốc chỉ ra khỏi server qua `GET {id}/api-key/download`: file `{code}-api-key-{yyyyMMddHHmmss}.json`, `Cache-Control: no-store`, 11 trường
  `type`, `provider_code`, `provider_name`, `protocol`, `base_url`, `api_key_header_name`, `api_key_header_prefix`, `api_key`, `api_key_fingerprint`,
  `exported_by` (userId), `exported_at` (giờ VN, ISO 8601 `+07:00`). Mỗi lần tải ghi audit `Export` với `{ Id, Code, ApiKeyFingerprint }`.
- Key không vào log, audit, exception. API đặt / tải key log `id=..., hasApiKey=...` thay vì log dto. Header thêm **không** phải nơi chứa
  bí mật: trả ra API và ghi audit dạng chữ thường.

**Khác spec (đã chốt 2026-10-27):** tải key chỉ kiểm quyền `Function.Ai.Provider.DownloadApiKey`, **không** kiểm thêm vai trò Admin trong service
(người dùng: Admin hiếm khi giao quyền này cho role khác) — nên service không gọi `PermissionDomainService.IsAdmin`. BaseUrl chặn thêm `user:pass@`.

Lưu ý: Khoá DataProtection phải lưu ra volume (`DataProtection:KeysPath`, [../architecture/05-infrastructure-external.md](../architecture/05-infrastructure-external.md)):
mất khoá thì mọi key đã lưu thành rác, tải key báo `907`, Admin phải nhập lại. Đừng "sửa" bằng cách lưu key chữ thường.

## API — `api/v1/ai/provider`

| # | Method | Route | Quyền | Vào / ra |
|---|---|---|---|---|
| 1 | GET | `paging` | `View` | `keyword` (Code / Name / BaseUrl), `protocol`, `scope`, `isActive`, `pageSize` 1–200 → `GetListAiProviderDto` (+ `modelCount`), sắp `CreatedDate`, `Id` giảm dần |
| 2 | GET | `dropdown` | `View` | Chỉ nhà cung cấp đang bật, sắp `Name` → `Id`, `Code`, `Name`, `Protocol`, `Scope`, `HasApiKey` |
| 3 | GET | `{id:int}` | `View` | `FindAiProviderByIdDto`: như paging + header key, timeout, đồng thời, rate limit, `extraHeaders` (object), người tạo / sửa |
| 4 | POST | (gốc) | `Create` | `CreateAiProviderDto` (không có key) → `id` mới, để FE gọi tiếp API 6 |
| 5 | PUT | `{id:int}` | `Update` | `UpdateAiProviderDto` (không có `Code`; gửi kèm thì bị bỏ qua) |
| 6 | PUT | `{id:int}/api-key` | `Update` | `{ apiKey }` → `{ hasApiKey, apiKeyFingerprint }` |
| 7 | DELETE | `{id:int}` | `Delete` | Xoá mềm |
| 8 | GET | `{id:int}/api-key/download` | `DownloadApiKey` | File JSON; lỗi vẫn trả `ApiResponse` |

Không tìm thấy (kể cả đã xoá) → `901`. Mọi thao tác ghi có audit `ACTION_AI_PROVIDER_*`, snapshot không có `ApiKeyEncrypted` / `ApiKeyHash`.
Sửa / xoá / đặt key / tải key: một `SaveChanges`, không mở transaction tay. Tạo mới mở transaction, `SaveChanges` hai lần (lấy `Id` thật
rồi mới dựng audit) — Lưu ý: `AddAuditLog` serialize `newData` ngay lúc gọi, gọi trước `SaveChanges` thì audit ghi `Id = 0`.

## Mã lỗi

| Mã | Hằng | Khi |
|---|---|---|
| `901` | `AiErrorProviderNotFound` | Không có / đã xoá |
| `902` | `AiErrorProviderCodeExists` | Trùng mã sau chuẩn hoá |
| `903` | `AiErrorProviderHasModels` | Xoá khi còn model |
| `904` | `AiErrorProviderProtocolLocked` | Đổi giao thức khi đã có model |
| `905` | `AiErrorProviderInUse` | Tắt khi dự án đang dùng |
| `906` | `AiErrorProviderApiKeyMissing` | Tải key khi chưa có key (`AiProvider.GetApiKeyEncrypted`) |
| `907` | `AiErrorProviderApiKeyUnreadable` | Giải mã lỗi (khoá DataProtection đã đổi, dữ liệu rác) |

Prompt (Task 21) dùng `908`–`914` ([27](27-ai-prompt.md)); model dùng `915`–`917` ([Model AI](#model-ai)); `918` là dịch vụ OCR `sh.ai` không khả dụng ([../architecture/05-infrastructure-external.md](../architecture/05-infrastructure-external.md)); `919`, `920` là đọc OCR ([27](27-ai-prompt.md#ghép-prompt-từng-trường-đọc-ocr)); Task 20, 22 thêm tiếp từ `921`.

## Model AI

Task 117 (2026-12-05): CRUD model của một nhà cung cấp, **chưa gọi AI** (không adapter, không thử kết nối — Task 20). Route `api/v1/ai/model`,
**dùng lại** 5 key `Function.Ai.Provider.*` (không thêm key): đọc → `View`; tạo, sửa, bật / tắt, xoá → `Update`. Luật dữ liệu nằm ở `AiModel.Create` / `Update`
(nhận giao thức của nhà cung cấp làm tham số), luật cần tra DB ở `AiModelDomainService`.

| # | Luật | Sai → |
|---|---|---|
| M1 | Nhà cung cấp phải chưa xoá; đang tắt vẫn tạo được model | `901` |
| M2 | `Code` như R1 (trim + chữ thường, `CODE_PATTERN`), **duy nhất toàn hệ thống** trong model chưa xoá, không sửa sau khi tạo (xoá rồi dùng lại được) | `400` / `916` |
| M3 | `DisplayName` 1–200; `RemoteModelName` (tên gửi nhà cung cấp) 1–200, không khoảng trắng | `400` |
| M4 | `Capabilities` thuộc `VISION`, `PDF`, `JSON_MODE`, bỏ trùng, lưu chuỗi phẩy theo thứ tự cố định, được rỗng; API trả mảng | `400` |
| M5 | `MaxOutputTokens` 1–200000, không gửi khi tạo = 4096 | `400` |
| M6 | `DefaultParamsJson` rỗng → `{}`; có thì JSON object ≤ 4000 ký tự | `400` |
| M7 | `RequestTemplateJson` + `ResponseMappingJson` **chỉ** cho `CUSTOM_HTTP` và bắt buộc cả hai: mẫu là JSON object, `{{...}}` chỉ `model`, `prompt`, `system_prompt`, `image_base64`, `mime_type`, `max_tokens`; mapping là JSON object ≤ 2000 ký tự, khoá `text` bắt buộc + `inputTokens` / `outputTokens` tuỳ chọn, giá trị là JSONPath đường dẫn đơn (`$.a.b[0].c`). Giao thức khác gửi một trong hai → lỗi | `400` |
| M8 | Tắt hoặc xoá model đang là model chính / dự phòng của `ProjectAiConfig` chưa xoá → chặn (sửa khi vẫn bật thì được) | `917` |
| M9 | Model không có / đã xoá | `915` |

| Method | Route | Quyền | Vào / ra |
|---|---|---|---|
| GET | `paging` | `View` | `providerId`, `keyword` (Code / DisplayName / RemoteModelName), `isActive`, `capability`, `pageSize` 1–200 → `GetListAiModelDto` (+ `providerName`, `providerProtocol`), sắp `CreatedDate`, `Id` giảm dần |
| GET | `{id:int}` | `View` | `FindAiModelByIdDto`: thêm `defaultParamsJson`, `requestTemplateJson`, `responseMappingJson`, người tạo / sửa |
| POST | (gốc) | `Update` | `CreateAiModelDto` (`providerId`, …) → `id` |
| PUT | `{id:int}` | `Update` | `UpdateAiModelDto` (không có `providerId`, `code`); bật / tắt qua `isActive` |
| DELETE | `{id:int}` | `Update` | Xoá mềm |

Audit `ACTION_AI_MODEL_CREATE / UPDATE / DELETE`. Lưu ý: kiểm trùng mã đọc trước rồi mới lưu như nhà cung cấp; hai request tạo cùng mã cùng lúc thì unique index lọc `[Deleted] = 0` vẫn chặn, request thua có thể nhận `500` thay vì `916` (lần kiểm thật ra `916`).
Đã kiểm 2026-12-05 trên LocalDB riêng `ZZTEST117` (đã xoá), API thật, `ProjectAiConfig` chèn tay bằng SQL: **32/32** — M1–M9, lọc paging, xoá rồi tạo lại cùng mã, luật nhà cung cấp `903` / `904` / `905` chạy với model thật, không token `401`, đủ 3 audit; 24 unit test `AiModelTests`. Chưa kiểm `403` bằng user Leader / Data (cùng key với nhà cung cấp, đã kiểm ở Task 19).

## Code

| Tầng | File |
|---|---|
| Shared | `Constants/Ai/AiProviderConst`, `AiModelConst`, `PromptTemplateConst`, `ProjectAiConfigConst`; `DbSchemas.Ai`, `SwaggerConstants.AI` |
| Domain | `Module/Ai/{Providers,Models,Prompts,ProjectConfigs}/Entities/*`; `Providers/Services/AiProviderDomainService`; `Providers/Repositories/IAiProviderRepository`; `Models/Services/AiModelDomainService`, `Models/Repositories/IAiModelRepository` |
| Applications | `Module/Ai/Dtos/AiProvider/*`, `IAiProviderQuery`, `IAiProviderService` / `AiProviderService`; `Dtos/AiModel/*`, `IAiModelQuery`, `IAiModelService` / `AiModelService`; cổng ra `Base/Interfaces/External/Ai/ISecretProtectorExternal` |
| Data | `Module/Ai/Repositories/AiProviderRepository`, `AiModelRepository`, `Queries/AiProviderQuery`, `AiModelQuery`; `Migrations/Ai/Add_AiModule` |
| External | `Ai/Implements/DataProtectionSecretProtectorExternal` (singleton) |
| Api | `Controllers/Module/Ai/AiProviderController`, `AiModelController`; Swagger nhóm `ai` |

## Đã kiểm thực tế (2026-10-27)

Gọi thật trên DB dev bằng `admin` và một user tạm role `Data`, dữ liệu mang tiền tố `zztest`, xoá sạch sau khi test (kể cả audit, user):
**69/69 đạt** — đủ các ca mục 19.8 của task: xoá mềm rồi tạo lại cùng mã; DB chặn 2 prompt `PUBLISHED` và trùng phiên bản; R1–R8, R12 (code `GPU Local`,
`a`, `-abc` → `400`, `GPU-LOCAL` → `902`; URL `ftp`, query, fragment, `user:pass@` → `400`; 21 header, header cấm, trùng hoa thường → `400`); chèn tay model
→ `904` / `903`, chèn tay `ProjectAiConfig` → `905`, sửa tên vẫn được; đặt key → hash đúng SHA-256, cột mã hoá khác key; paging / dropdown / chi tiết
không lộ key hay hash đầy đủ; tải key đủ 11 trường, `no-store`, 1 dòng audit; chuỗi rác → `907`; chưa có key → `906`; log NLog + `AuditLog` không có key;
restart app cùng `KeysPath` vẫn giải mã đúng; Data → `403`, không token → `401`; Swagger `v1-ai` đủ 8 route.
Chưa kiểm: xác thực lại Google sau khi bật `KeysPath` (cần đăng nhập Google tay).

Lưu ý: `IDataProtector.Unprotect` gặp chuỗi không phải Base64Url ném `FormatException`, **không** phải `CryptographicException` — `TryUnprotect` bắt cả hai.

> **Tiếp:** [21-thanh-vien-du-an.md](21-thanh-vien-du-an.md) — thành viên dự án: Admin / Leader phân người vào (dự án, loại văn bản), gỡ tự thu hồi văn bản.
