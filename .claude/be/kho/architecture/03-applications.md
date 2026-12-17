# Tầng applications

> **Phần 3/6** · trước: [02-domain-data.md](02-domain-data.md) · tiếp: [04-api-auth.md](04-api-auth.md) · mục lục: [README.md](README.md)

## BaseService

Giữ `_khoDbContext`, `_mapper`, `_logger`, `_requestContext`, `_timeProvider`. Hàm có sẵn:

- `getCurrentUserId()` trả user id từ claim;
- `GetVietnamTime()` trả giờ Việt Nam theo `TimeProvider`;
- `AddAuditLog(action, actionType, content, oldData, newData, userId)` chỉ `Add`, ghi xuống cùng `SaveChanges` của thao tác chính.

## Service

```csharp
public PagingResult<ViewXDto> FindPaging(FindPagingXDto dto)
{
    _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
    var query = from x in _khoDbContext.Xs
                where string.IsNullOrEmpty(dto.Keyword) || x.Ten.Contains(dto.Keyword)
                orderby x.Id descending
                select new ViewXDto { Id = x.Id, Ten = x.Ten };
    var items = query.Paging(dto).ToList();
    var total = query.Count();
    return new PagingResult<ViewXDto> { Items = items, TotalItems = total };
}
```

- Truy vấn LINQ `from … select new Dto`, ghép bảng bằng `join` (không navigation).
- Không ghi log mật khẩu: log từng trường thay vì serialize cả DTO có mật khẩu (`CreateUserDto`, `ChangePasswordDto`).
- Lỗi nghiệp vụ: `throw new UserFriendlyException(ErrorCodes.X[, "câu"])`.

## Transaction

Mặc định một `SaveChanges()`. Chỉ mở `_khoDbContext.Database.BeginTransaction()` khi nhiều lần ghi phải cùng thành công.
Ví dụ: `UserManager` tự lưu rồi mới thêm vai trò; `ExecuteDelete` rồi `AddRange`.

Bẫy: không gọi mạng (mail, MinIO, HTTP, SignalR) trong transaction. `UserService.Create` gửi mail sau commit. Mail lỗi thì tài khoản
vẫn đã tạo, API trả mã 110 để quản trị kiểm cấu hình mail.

## Async

Đồng bộ mặc định: LINQ, `SaveChanges`, `ExecuteUpdate/Delete`. Chỉ async khi thư viện chỉ có async: `UserManager`, OpenIddict manager,
S3, mail, SignalR, Hangfire handler. Interface bắt buộc trả `Task` (`IHealthCheck`, `IHostedService`) thì dùng `Task.FromResult` /
`Task.CompletedTask`, ngoài ra không bọc cho có. Job định kỳ có thân đồng bộ khai `void Execute()`, đăng ký qua overload
`AddOrUpdateRecurring<TJob>(id, Expression<Action<TJob>>, ...)`.

## Auth

| Service | Ghi chú |
|---|---|
| `UserService` | `Create` trả Id tài khoản (`AgencyService.CreateAccount` dùng để gắn cơ quan); xoá mềm user + vai trò, đổi security stamp; đổi mật khẩu / đổi vai trò / xoá thì thu hồi mọi phiên sau commit |
| `RoleService` | Vai trò hệ thống (`IsSystem = 1`) không xoá, không đổi tên; tên vai trò không trùng |
| `PermissionService` | `HasAnyPermission` (SuperAdmin luôn qua), `GetRoleNames`, `IsAdmin` (SuperAdmin hoặc KhoAdmin) |
| `TokenRevocationService` | Thu hồi theo user hoặc theo authorization; `IsRevoked` cho middleware |

## Tác vụ nền

- `BackgroundTaskService.Enqueue(kind, refType, refId, requestId, parameters, exclusiveKey)`: bấm lại cùng `requestId` trả tác vụ cũ;
  trùng `exclusiveKey` đang chạy thì lỗi 212.
- `BackgroundTaskJob` là job Hangfire chung, gọi handler keyed theo `Kind` (`IBackgroundTaskHandler`). Lỗi tạm thời thì hẹn chạy lại
  theo mốc 30 / 120 / 300 giây; lỗi khác thì chốt Lỗi.
- Hàm trạng thái `Start`, `ReportProgress`, `ScheduleRetry`, `Succeed`, `Fail` nằm trong `BackgroundTaskService`.
- Job định kỳ: `BackgroundTaskWatchdogJob` (5 phút) chốt Lỗi tác vụ mất nhịp sống; `BackgroundTaskCleanupJob` (2 giờ sáng) xoá tác vụ
  và thông báo quá 30 ngày.
- Quyền xem: quản trị xem hết, người khác chỉ xem tác vụ mình tạo. `ErrorDetail` chỉ trả cho quản trị.

Thêm Kind: hằng `KIND_X` ở `BackgroundTaskConst`, viết handler trong `Module/<X>/Jobs`, đăng ký
`AddKeyedScoped<IBackgroundTaskHandler, XHandler>(KIND_X)`, thêm tiêu đề vào `BackgroundTaskService.BuildTitle`.

- Kind đang có: `DEV_DELAY`, `SIGNING_BATCH_ZIP` (`RefType = SIGNING_BATCH`), `PACKAGE_VERIFY`, `PACKAGE_BUILD`
  (`RefType = PACKAGE_SESSION`).
- `IBackgroundTaskHandler.OnFinishedAsync(task)` (mặc định không làm gì): gọi khi tác vụ chốt Xong / Lỗi, trước khi gửi thông báo;
  lỗi trong hook chỉ ghi log. Handler đóng gói dùng nó để chốt Lỗi phiên còn treo khi tác vụ chết giữa chừng (thay
  `OnRunningChangedAsync(false)` của sh).

Bẫy: job định kỳ và handler chạy không có request nên `SaveChanges` không điền được `DeletedBy`; job xoá mềm tự gán
`DeletedBy = AuditLogConstants.SYSTEM_USER`.

## Thông báo

`NotificationService.NotifyAsync` ghi trong scope riêng (`NotificationWriter`), lỗi thì chỉ ghi log. Người nhận là `UserIds`, cộng mọi
quản trị khi `IncludeAdmins`. Câu do `NotificationTextBuilder` dựng theo `Type`; Type chưa có mẫu thì dùng `Title` / `Body` truyền vào.

## Ký số (`Module/DigitalSignature`)

| Service | Việc |
|---|---|
| `TemplateService` | Mẫu chữ ký, ảnh dấu / chữ ký tay lên MinIO, vị trí theo tỉ lệ trang; mẫu TT05 khoá vị trí |
| `SigningBatchService` | Lô ký PDF tải lên (phẳng: chỉ giữ tên file, trùng tên bỏ qua), mở / đóng phiên chứng thư, xem file đã ký, ZIP |
| `SigningRunner` (singleton) | Vòng ký nền: lấy file, gửi hash cho plugin qua long-poll, nhận chữ ký, nhúng TSA / OCSP; `RecoverAsync` khi khởi động trả lô dở về tạm dừng |
| `PluginService`, `SignatureToolService` | Phát bộ cài plugin, đối chiếu phiên bản; Kiểm tra chữ ký PDF bất kỳ |

- Quyền xem lô: người tạo và quản trị. ZIP chạy tác vụ nền `SIGNING_BATCH_ZIP` nhưng giữ route / DTO của sh: `jobId` là id tác vụ,
  trạng thái đổi về 0–3 (`SigningBatchConst.ZIP_STATUS_*`).
- `SigningRunner` ghi bằng scope `KhoDbContext` riêng và `ExecuteUpdate` có điều kiện trạng thái, đếm file đã ký / lỗi trong cùng
  transaction với lần đổi trạng thái file.
- `SigningBatchCleanupJob` (2:30 sáng): lô còn Mới quá hạn bỏ dở thì xoá mềm và xoá thư mục MinIO của lô.

## Danh mục (`Module/Category`)

`DocumentTypeService`: danh sách / chi tiết loại văn bản, lưu cả bảng trường một lần (tên hiển thị, thứ tự, 3 cờ Cho sửa / Hiện trên
bảng / Tìm kiếm), thêm / sửa / xoá mềm trường nội bộ, chép cấu hình từ loại khác (ghi đè phần hiển thị trường TT05, thêm trường nội bộ
còn thiếu, không xoá). Mỗi thao tác ghi một `SaveChanges` kèm nhật ký `ACTION_DOCUMENT_TYPE_UPDATE`.

- `FindFields(documentTypeId)` và `FindCommonFields()` (21 trường TT05, tên của loại 01, lọc được khi ít nhất một loại bật Tìm kiếm) để
  module nạp gói / sửa văn bản dùng, không có route riêng.
- `docId`, `typeName` không bật được "Cho sửa" (`DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS`, mã `4105`).
- Chỗ chờ module văn bản lưu trữ: `DocumentCount` ở danh sách trả 0, `FieldHasData` trả `false` (mã / kiểu trường nội bộ đổi được, xoá được).
  Khi có bảng giá trị văn bản thì điền hai chỗ này.

Lưu ý: so trùng mã trường không phân biệt hoa thường (khớp collation của DB), nên `docid` cũng trùng `docId` và trả `4103`.

## Bảo quản (`Module/Archive`)

`PreservationEventService.Add` chỉ `Add` vào `KhoDbContext`, không `SaveChanges`: người gọi lưu sự kiện cùng lần lưu / transaction của
việc gây ra nó, việc lỗi thì sự kiện cũng không có. Loại sự kiện (mã PREMIS + nhãn) ở `PreservationEventConst`; thêm loại mới, không sửa
loại cũ. `FindByDossier` gom sự kiện của hồ sơ và văn bản của nó, mới → cũ; nhãn đối tượng văn bản chờ bảng văn bản lưu trữ để ghi số thứ tự.

## Đóng gói (`Module/Packaging`)

Luật TT05 giữ y sh, nguồn ở [../../sh/dong-goi/README.md](../../sh/dong-goi/README.md). Không đổi luật nào khi chưa có nguồn.

| Service | Việc |
|---|---|
| `PackageConfigService` | Loại gói, trường theo lược đồ, xuất Excel mẫu, cấu hình kiểm |
| `PackageSessionService` | Tạo phiên, tải thư mục, chạy kiểm (`PACKAGE_VERIFY`), kết quả và danh sách văn bản, huỷ |
| `PackageBuildService` | Dựng gói (`PACKAGE_BUILD`), tiến độ, danh sách ZIP kèm link tải |

- Logic thuần của `PackageSessionDomainService` (sh) nằm trong service dạng `public static` (`MatchSheetColumns`, `FindDocumentRow`,
  `GetCell`...), dùng chung giữa kiểm và dựng.
- Trạng thái cuối của phiên ghi bằng `ExecuteUpdate` có điều kiện `Status == RUNNING` / `BuildStatus == RUNNING`: người dùng huỷ giữa
  chừng thì job không đè lại.
- `PackageSessionCleanupJob` (2 giờ sáng) dọn phiên hết hạn và file trên MinIO.
