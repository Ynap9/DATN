# API, phân quyền và đăng nhập

> **Phần 4/10** · trước: [03-applications.md](03-applications.md) · tiếp: [05-ha-tang.md](05-ha-tang.md) · mục lục: [README.md](README.md)

## Controller

```csharp
[Route("api/v{version:apiVersion}/<module>/<tai-nguyen>")]
[ApiVersion(ApiVersionConstants.V1)]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class XController : BaseController
{
    [HttpGet("paging")]
    [Permission(PermissionConstants.FUNCTION_X_VIEW)]
    public ApiResponse FindPaging([FromQuery] FindPagingXDto dto)
    {
        try { return new(_xService.FindPaging(dto)); }
        catch (Exception ex) { return OkException(ex); }
    }
}
```

- Namespace `kho.be.api.Controllers.Module.<Module>`: `ModuleGroupConvention` lấy tên module làm nhóm Swagger. Module mới thì thêm
  tên vào `SwaggerConstants.MODULES`.
- Mọi lỗi trả HTTP 200 kèm `ApiResponse` `Status = 0`, `Code` lấy từ `ErrorCodes`. Chỉ 401 / 403 của xác thực mới là HTTP thật.
- `[DevelopmentOnly]`: action bị gỡ khỏi route khi không chạy Development (`dev-delay`, `dev-notify`, `backup/dev-job`).
- Filter toàn cục `BackupLockFilter` (`kho.be.api/Filters`): đang sao lưu thì chặn POST / PUT / DELETE bằng mã 2451, xem [08-2](08-2-luu-tru-sao-luu.md).
- `UseForwardedHeaders` (đứng đầu pipeline) nhận `X-Forwarded-For` / `-Proto` chỉ từ proxy khai trong `ForwardedHeaders:KnownProxies`
  / `KnownNetworks` (cách nhau `;`); mặc định chỉ tin loopback. Triển khai sau nginx / Docker mà không khai thì IP ghi ra là IP proxy.

## Quyền

- `[Permission(k1, k2)]` cho qua khi có ít nhất một key, suy theo cây (chọn cha là có mọi con). SuperAdmin luôn qua.
- Key Auth / Core giữ y chuỗi sh.be. Menu kho (`Menu.ThuNop`, `Menu.BaoQuan`, `Menu.SuDung`, `Menu.Huy`, `Menu.DanhMuc`) là gốc cây nghiệp vụ.
- Danh mục: `Menu.DanhMuc.Agency` → `Function.DanhMuc.Agency.View` / `.Update` cho `api/v1/category/agency`;
  `Menu.DanhMuc.DocumentType` → `Function.DanhMuc.DocumentType.View` (GET), `.Update` (mọi thao tác ghi) cho `api/v1/category/document-type`;
  `Menu.DanhMuc.Rule` → `Function.DanhMuc.Rule.View` (GET), `.Update` (ghi, chỉ quản trị) cho `category/business-rule` và `category/holiday`;
  `Menu.DanhMuc.FormTemplate` → `Function.DanhMuc.FormTemplate.View` (GET, xem trước PDF), `.Update` (sửa ô chữ) cho `category/form-template`.
- Bảo quản: `Menu.BaoQuan.Fonds` → `Function.BaoQuan.Fonds.View` (GET), `.Update` (thêm / sửa / đóng phông, sửa cây nhóm) cho
  `api/v1/archive/fonds` (kể cả `languages`); `open-for-import` mở thêm cho `Archive.Import`, `{id}/groups` mở thêm cho `Archive.View`.
  `Menu.BaoQuan.Topic` → `Function.BaoQuan.Topic.View` (GET), `.Update` (ghi) cho `api/v1/archive/topic`.
  `Menu.BaoQuan.Dossier` / `.Document` → `Function.BaoQuan.Archive.View` (xem hồ sơ, văn bản, tìm kiếm), `.Import` (nạp gói
  `api/v1/archive/import`, mặc định chỉ Quản trị kho), `.Duplicate` (so trùng), `.Update` (sửa đặc tả hồ sơ / văn bản, khôi phục `archive/edit-log/{id}/restore`, `dossier/{id}/rebuild-aip`, `dossier/move-group`, đặt hồ sơ gốc `POST archive/file-link/document/{id}`); hai `GET archive/file-link/...` theo `.View`.
  `Function.BaoQuan.ArchiveInternal.View`: xem hồ sơ Chờ xử lý trùng / Xem xét hủy / Không tiếp nhận (danh sách, chi tiết, văn bản, PDF,
  lịch sử sửa, sự kiện bảo quản) và tải AIP (`GET dossier/{id}/aip-url`). Thiếu key này thì chỉ thấy hồ sơ Đang lưu, mở hồ sơ khác trả
  `2101` như không có (`PermissionService.EnsureDossierVisible`).
- Thu nộp: `Menu.ThuNop.Registration` → `Function.ThuNop.Registration.Submit` (cơ quan lập / gửi), `.View` (kho xem), `.Review` (kho xét) cho `api/v1/submission/registration`; bảng endpoint ở [10-module-thu-nop.md](10-module-thu-nop.md).
- Vai trò nghiệp vụ (`RoleConstants`): Viên chức lưu trữ, Viên chức phục vụ độc giả, Lãnh đạo lưu trữ lịch sử, Cơ quan nộp, Độc giả,
  Cơ quan quản lý nhà nước về lưu trữ. Quyền mặc định ở `SeedRolePermission.BusinessRoleRules`, chỉ gồm key `Function.*`: Viên chức
  lưu trữ có mọi `Function` của Bảo quản trừ `Archive.Import`, các `View` của Danh mục và `Core.BackgroundTask.View`; Phục vụ độc giả
  có `Archive.View`, `Topic.View` (không có `ArchiveInternal.View`); Lãnh đạo có các `View` của Bảo quản và Danh mục; Viên chức lưu trữ thêm `Registration.View` + `.Review`, Lãnh đạo thêm
  `Registration.View`, Cơ quan nộp có `Registration.Submit`.
- Key lô 2 đợt 2 (khai sẵn, màn làm theo từng task): `ThuNop.Approve`, `ThuNop.Due.View`, `ThuNop.Report.View` (QLNN xem hồ sơ quá trình đã báo cáo), `BaoQuan.Backup.*`, `BaoQuan.Signature.*`,
  `Huy.Disposal.View / Propose / Appraise / Decide / Execute`, `SuDung.Reader.*`, `SuDung.Request.Create / Review / Approve / StateApprove`,
  `SuDung.Copy.Issue`, `SuDung.Info.Approve`, `SuDung.Tracking.View`, `SuDung.Ledger.View`, `Core.Dashboard.View`, `Core.SearchIndex.Manage`,
  `DigitalSignature.SystemSign`. Mặc định thêm: Viên chức lưu trữ `Due.View`, `Disposal.View / Propose / Execute`, `Dashboard.View`,
  `SystemSign` (Backup / Signature tự có theo luật Bảo quản); Lãnh đạo `ThuNop.Approve`, `Disposal.View / Decide`, `Request.Approve`, `Info.Approve`,
  `Tracking.View`, `Ledger.View`, `Dashboard.View`, `SystemSign`; Phục vụ độc giả `Reader.*`, `Request.Review`, `Copy.Issue`,
  `Tracking.View`, `Ledger.View`, `SystemSign`; Độc giả `Request.Create`; Cơ quan quản lý nhà nước `Request.StateApprove`,
  `Disposal.View / Appraise`.

Bẫy: màn nào chạy tác vụ nền rồi thăm dò `GET core/background-task/{id}` thì API đó phải nhận cả key của màn, không chỉ
`Core.BackgroundTask.View`. Thiếu thì thanh tiến độ đứng 0% mà không báo lỗi (FE gọi `isResponseSucceed(res, false)`). Ví dụ: Lãnh đạo và
Phục vụ độc giả ký văn bản hệ thống, nên API nhận thêm `DigitalSignature.SystemSign`. An toàn vì người không phải Admin chỉ xem được
tác vụ của chính mình.

Bẫy: đừng cấp key `Menu.*` làm quyền mặc định. Cây quyền coi chọn cha là có mọi con, nên cấp `Menu.DanhMuc.Agency` là cấp luôn
`Agency.Update`. Mục menu FE vì vậy khai `[MENU_X, FUNCTION_X_VIEW]` để người chỉ có key `View` vẫn thấy mục.
- Sửa hồ sơ của chính mình (`PUT auth/user`) và đổi mật khẩu không cần quyền.

## OpenIddict

| Mục | Giá trị |
|---|---|
| Endpoint | `connect/token`, `/connect/authorize` (passthrough), `/connect/logout` (controller) |
| Grant | password + refresh (`client-web`); code + PKCE để sẵn. Không có client_credentials: kho không nhận gọi từ máy chủ khác |
| Khoá | `AuthServer:SecretKey` đúng 32 byte, vừa ký vừa mã hoá; `DisableAccessTokenEncryption` để JwtBearer đọc được |
| Issuer | `SetIssuer(AuthServer:Authority)`; JwtBearer `ValidateIssuer = true` |
| Thời hạn | Access 30 phút, refresh 14 ngày |
| HTTPS | `DisableTransportSecurityRequirement` chỉ ở Development |

Client tạo trong `AuthWorker` khi khởi động. Chỉ có `client-web`, client confidential: gửi kèm `client_secret` ở grant `password` và `refresh_token` (đọc từ `AuthServer:ClientSecret`, commit trong `appsettings.json`, trùng environment app `kho`).
`AuthWorker` chỉ tạo client khi chưa có: đổi secret thì xoá dòng `client-web` trong DB rồi chạy lại.

Lưu ý: web thi công KHÔNG gọi sang kho (chốt 11/12). Kho là cơ quan nắm giữ, đội thi công nắm `sh`; gói SIP nghiệm thu xong mới giao
cho kho, kho tự import gói vào phần mềm. Vì vậy không có client máy chủ, không cần `AuthServer:Clients`.

Bẫy: khoá đối xứng dùng cả làm khoá mã hoá AES-256 nên phải đúng 32 byte. Sai độ dài thì OpenIddict ném "Provided symmetric key was
incorrect size"; `Program.cs` kiểm trước và báo rõ.

## Cookie

Token của `client-web` chỉ nằm trong cookie, không có trong body của `connect/token` (như sh.be), nên script và mã JavaScript không đọc
được token. `WebSessionCookies` đặt `kho_access_token` (path `/`) và `kho_refresh_token`
(path `/connect`), cả hai HttpOnly, `SameSite=Strict`. Khi refresh thì đọc từ cookie. JwtBearer đọc header `Authorization` trước,
không có thì đọc cookie; riêng hub SignalR đọc query `access_token`.

## Thu hồi token

- Luồng password tạo authorization tường minh (`IOpenIddictAuthorizationManager.CreateAsync`, loại ad-hoc) rồi gắn vào identity.
  Access token vì thế luôn mang `oi_au_id`. Refresh / code giữ authorization id của token cũ.
- `TokenRevocationMiddleware` đặt sau `UseAuthentication`. Nó gọi `AuthenticateAsync(JwtBearer)` (scheme mặc định là Cookie nên
  `context.User` chưa có claim JWT), rồi tra một câu: authorization còn `valid` không. Token không có authorization
  thì tra theo `oi_tkn_id`. Đã thu hồi thì trả 401 kèm `ApiResponse` "Phiên đăng nhập đã bị thu hồi".
- Đăng xuất (`POST /connect/logout`): thu hồi authorization của phiên và mọi token của nó, rồi xoá cookie. Không có access token thì
  giải mã refresh cookie để tìm authorization.
- Xoá user, đổi mật khẩu, đổi vai trò: thu hồi mọi authorization của user (theo subject) sau commit. Riêng xoá và đổi mật khẩu còn
  đổi security stamp, nên refresh token cũ bị từ chối.

Lưu ý: mỗi request có token thêm một truy vấn bảng `OpenIddictAuthorizations` theo khoá chính. Kho ít người dùng nên chấp nhận được;
khi cần mới thêm cache.

Bẫy: luồng password của sh.be không tạo authorization. OpenIddict chỉ tự tạo authorization khi có refresh token (scope
`offline_access`), nên đăng nhập không xin `offline_access` sẽ ra token không có `oi_au_id`, và middleware không chặn được token đó.
