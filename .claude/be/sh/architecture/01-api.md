# Tầng API — sh.be.api

> **Phần 1/9** · mục lục: [README.md](README.md) · cập nhật 2026-10-20 (version API)

Presentation + **composition root**. Tham chiếu `applications`, `infrastructure.data`, `infrastructure.external`.

## Thư mục

| Thư mục / file | Chứa gì |
|---|---|
| `Base/BaseController.cs` | `OkException(ex)`: đổi exception thành `ApiResponse` lỗi |
| `Controllers/Module/Auth/` | `AuthorizationController` (token), `UserController`, `RoleController`, `PermissionController` |
| `Controllers/Module/Core/` | `AuditLogController`; `BackgroundJobController`, `SignalRController` (API test kết nối Hangfire / SignalR, [05](05-infrastructure-external.md)); `BackgroundTaskController` (`core/background-task`, [../nghiep-vu/36-tac-vu-nen.md](../nghiep-vu/36-tac-vu-nen.md)); `NotificationController` (`core/notification`, chỉ cần đăng nhập, [37](../nghiep-vu/37-thong-bao.md)) |
| `Controllers/Module/Construction/` | `DocumentTypeController`, `DocumentFieldController`, `ProjectController` (+ 4 API hạn dự án `deadline`, `deadline-check/*`, `deadline-notification/paging`; + 5 API nghiệm thu `{id:int}/acceptance`, `.../start`, `.../finish`, `.../reopen`, `.../report` (trả file PDF, lỗi vẫn `Ok(OkException(ex))`), [../nghiep-vu/22-nghiem-thu-du-an.md](../nghiep-vu/22-nghiem-thu-du-an.md)), `ProjectConfigController` (callback Google `[AllowAnonymous]`), `QaAssignmentController` (`qa-assignment/config`, `qa-assignment/reviewer-mode`, GET + PUT; 18C: `GET ticket/paging`, `GET ticket/{id:int}`, `POST ticket/{id:int}/cancel`), `SubmissionController` (một `ISubmissionService` cho cả import, xem, kiểm tra + `ISubmissionFileService`; `proxy-file` trả stream PDF, lỗi vẫn `Ok(OkException(ex))`; 6 API import + 7 API xem / kiểm tra + 4 API QA + 4 API tra cứu + 1 `proxy-file` + xoá + 3 API xuất Excel (`export-excel`, `export-excel/job`, `export-excel/job/{jobId}`) + 3 API xuất Google Sheet (`export-sheet/*`, Task 56A) + 3 API thống kê QA (`qa-stats/*`) + `progress-stats/daily` (Task 46A) + `{id}/timeline`… = 43 route (đếm `[Http*]` ngày 2026-11-24); route có id luôn ràng buộc `{id:int}` để không nuốt `paging`, `count`, `tree`, `summary`, `proxy-file`…) |
| `Controllers/Module/DigitalSignature/` | `TemplateController` (mẫu chữ ký; `PUT {id}/config` nhận `[FromForm]` multipart), `PluginController` (phiên bản + bộ cài plugin ký số, chỉ cần đăng nhập), `SigningBatchController` (lô ký; `POST {id}/files` multipart, `[RequestSizeLimit]` 512 MB) |
| `Controllers/Module/Packaging/` | `PackageConfigController` (`packaging/config`: `dropdown`, `paging`, `excel-template` trả file nhiều sheet; chỉ đọc, [16](../nghiep-vu/16-dong-goi-cau-hinh.md)); `PackageSessionController` (`packaging/session`: 7 API phiên kiểm, tải file `[RequestSizeLimit]` 2 GB, [32](../nghiep-vu/32-dong-goi-phien-kiem.md)) |
| `Controllers/Module/Operation/`, `Ai/` | `StaffGroupController` (`operation/staff-group`: 8 API nhóm nhân viên, [../nghiep-vu/19-nhom-nhan-vien.md](../nghiep-vu/19-nhom-nhan-vien.md)); `ProjectMemberController` (`operation/project/{projectId:int}`: 6 API thành viên dự án, [../nghiep-vu/21-thanh-vien-du-an.md](../nghiep-vu/21-thanh-vien-du-an.md)); `AssignmentController` (`operation`: 6 API cây giao phiếu + `my-assignment`, [../nghiep-vu/23-chia-phieu.md](../nghiep-vu/23-chia-phieu.md); + 5 API thu hồi / chuyển / danh sách phiếu, `assignment/ticket/paging` khai trước `assignment/{ticketId:int}`, [../nghiep-vu/26-thu-hoi-chuyen-phieu.md](../nghiep-vu/26-thu-hoi-chuyen-phieu.md)); `AiProviderController` (`ai/provider`: 8 API nhà cung cấp AI, `{id:int}/api-key/download` trả file JSON kèm `Cache-Control: no-store`, lỗi vẫn `Ok(OkException(ex))`, [../nghiep-vu/20-ai-nha-cung-cap.md](../nghiep-vu/20-ai-nha-cung-cap.md)); `AiModelController` (`ai/model`: 5 API model AI, dùng lại key `Function.Ai.Provider.*`, [20](../nghiep-vu/20-ai-nha-cung-cap.md#model-ai)) |
| `Attributes/` | `PermissionAttribute` (kiểm quyền theo key, gọi `IPermissionService.HasAnyPermission`); `DevelopmentOnlyAttribute` + `DevelopmentOnlyConvention` (ngoài Development gỡ hẳn action) |
| `Services/` | `HttpRequestContext` (`IRequestContext`: `UserId`, `Source`, `ContentType` từ `HttpContext`), `AuthorizationStateProtector` (ký / đọc `state` OAuth bằng `ITimeLimitedDataProtector`) |
| `Worker/AuthWorker.cs` | Tạo client OpenIddict lúc khởi động (`service-worker`, `client-web`, `client-web2`, `client-guest-traobang`) |
| `Worker/RecurringJobRegistrar.cs` | Đăng ký job định kỳ Hangfire lúc khởi động (bỏ qua khi `BackgroundJob:Enabled = false`) |
| `Swagger/` | Tài liệu Swagger / Scalar theo version × module: `ConfigureSwaggerOptions`, `SwaggerDocumentName`, filter nhóm tag |
| `Program.cs` | Đăng ký DI, cấu hình auth, CORS, chạy seeder |

## Controller mỏng

```csharp
[HttpGet("{id}")]
[Permission(PermissionConstants.FUNCTION_ROLE_VIEW)]
public ApiResponse FindById([FromRoute] int id)
{
    try
    {
        var data = _roleService.FindById(id);
        return new(data);              // Status = 1, Code = 200, Message = "Ok"
    }
    catch (Exception ex)
    {
        return OkException(ex);        // Status = 0, Code = mã lỗi, Message tiếng Việt
    }
}
```

- Controller chỉ inject **interface trong `Interfaces/Services/`** của applications.
- Không inject repository, query, `ShDbContext`, `UserManager` vào controller nghiệp vụ.
- `OkException` lấy message theo thứ tự: `MessageLocalize` của exception → `ErrorMessages.GetMessage(code)`. Exception lạ trả `500` + `"Internal server error"`.
- Lưu ý: Thuộc tính `string` không `?` trong DTO `[FromQuery]` bị ASP.NET tự coi là bắt buộc: gửi rỗng / thiếu ra HTTP 400 `ProblemDetails`, không vào được envelope → khai `string?` rồi tự kiểm trong service (gặp ở `latest-working`). Thân request cũng vậy: `[Required]` trên DTO `[FromBody]` thiếu trường ra 400 `ProblemDetails` → bỏ `[Required]`, kiểm thiếu trong service / domain bằng mã nghiệp vụ (như `versionDate` của `PUT check` / `PUT qa` → `374`).

## Phân quyền

- `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` ở class: bắt buộc có token.
- `[Permission(key1, key2…)]` ở action: có **ít nhất một** key là qua. Luật tính nằm ở
  `PermissionDomainService` (domain): SuperAdmin luôn qua; quyền cha được chọn ⇒ quyền con cũng được.
- Thiếu token ⇒ `401`; có token nhưng thiếu quyền ⇒ `403` (`ForbidResult`).

Lưu ý: Attribute truy vấn DB mỗi request (vai trò + quyền + danh sách permission), chưa cache. Đừng gắn `[Permission]` vào endpoint gọi dày đặc mà không tính tới chi phí này.

## Version API

Version theo URL: controller khai `[Route("api/v{version:apiVersion}/<module>/<ten>")]` + `[ApiVersion(ApiVersionConstants.V1)]`,
gọi `api/v1/...` (`v1.0` cũng nhận). Thư viện `Asp.Versioning.Mvc.ApiExplorer`, cấu hình ở `#region api version` của `Program.cs`.

| Mục | Cách làm |
|---|---|
| Không version | `AuthorizationController` là `[ApiVersionNeutral]`: `/connect/token`, `/connect/authorize` là URL chuẩn OAuth mà client đã đăng ký |
| Báo version | Mọi response có `api-supported-versions` (và `api-deprecated-versions` khi có) |
| Ngày ngừng | `appsettings` → `ApiVersion:Sunsets[]` (`Version`, `Date`, `Link`) ⇒ header `Sunset` + `Link rel="sunset"` (RFC 8594), ghi chú trên Swagger |
| Swagger / Scalar | Tự sinh mỗi version × (`all` + `SwaggerConstants.MODULES`): `/swagger/v1-all/swagger.json`, `/swagger/v1-auth/swagger.json`… |

Vòng đời: **(1)** thêm `V2` vào `ApiVersionConstants` + controller / action v2 (`[MapToApiVersion]`), v1 vẫn chạy → **(2)** v2 ổn định:
`[ApiVersion(V1, Deprecated = true)]`, `DEFAULT_VERSION = V2` → **(3)** khai `ApiVersion:Sunsets`, báo FE → **(4)** qua ngày đó mới xoá code v1.

Lưu ý: `IApiVersionDescriptionProvider` trả một mô tả cho **mỗi cặp (module, version)**: lặp thẳng nó thì Swagger đẻ 25 tài liệu. Luôn gom theo
`ApiVersion` rồi đặt tên qua `SwaggerDocumentName.BuildApiVersionGroupName`. Lưu ý: Version không có (`api/v2/...`) trả **404**, không phải 400 — với URL segment, đường dẫn không khớp route nào.

## Xác thực — OpenIddict

| Mục | Giá trị |
|---|---|
| Token endpoint | `POST /connect/token` (`AuthorizationController`) |
| Grant type | password, refresh_token, client_credentials, authorization_code (+PKCE) |
| Ký token | Khoá đối xứng `AuthServer:SecretKey` (dotnet user-secrets, xem [10](10-bi-mat-cau-hinh.md)) |
| Claim vai trò | Lấy qua `IUserService.GetRoleNames` — đã loại vai trò xoá mềm |
| Phiên web | `client-web2`: token trả qua cookie `HttpOnly`, không nằm trong body (`Services/WebSessionCookies.cs`); `POST /connect/logout` thu hồi token của phiên rồi xoá cookie; mọi request còn bị `OnTokenValidated` chặn nếu token đã thu hồi ([Thu hồi token](../nghiep-vu/40-thu-hoi-token.md)) |

Lưu ý: `AuthorizationController` còn nhận trực tiếp `UserManager<AppUser>` (`[FromServices]`) để kiểm mật khẩu
khi cấp token. Đây là chỗ còn dính Identity ở tầng api, đã biết; đừng nhân bản kiểu này sang controller khác.

## Composition root — Program.cs

- `#region services` chia nhóm bằng comment ngắn (`// common`, `// repositories`, `// queries`, `// domain services`, `// application services`,
  `// jobs`, `// third-party services`), mặc định `AddScoped`; `#region hangfire`, `#region signalr` sau `#region db` ([05](05-infrastructure-external.md)).
- Domain service (`RoleDomainService`, `UserDomainService`) đăng ký **class cụ thể**, không qua interface.
- Seeder chạy sau `builder.Build()` theo thứ tự: Role → Permission → User → RolePermission; rồi `ISigningRunner.RecoverAsync` đưa lô kẹt `SIGNING` về `PAUSED`.
- Connection string tên `SO_HOA_DB`, `MultipleActiveResultSets=False` (bật MARS làm bulk import treo transaction — xem
  [../nghiep-vu/11-ho-so-import.md](../nghiep-vu/11-ho-so-import.md)); CORS lấy từ `AllowedHosts` (phân cách `;`), riêng hub dùng `SignalRPolicy`.

Lưu ý: `UseRequestLocalization` ép culture **invariant**: form-data bind số theo culture của máy, máy `vi-VN` đọc `0.6` thành `6` nên toạ độ mẫu chữ ký bị báo `603`. Đừng gỡ dòng này khi dọn `Program.cs`.

> **Tiếp:** [02-applications.md](02-applications.md) — service điều phối use case.
