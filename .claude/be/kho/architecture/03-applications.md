# Tầng applications

> **Phần 3/10** · trước: [02-domain-data.md](02-domain-data.md) · tiếp: [04-api-auth.md](04-api-auth.md) · mục lục: [README.md](README.md)

## BaseService

Giữ `_khoDbContext`, `_mapper`, `_logger`, `_requestContext`, `_timeProvider`. Hàm có sẵn:

- `getCurrentUserId()` trả user id từ claim;
- `GetVietnamTime()` trả giờ Việt Nam theo `TimeProvider`;
- `_requestContext.IpAddress` trả IP người gọi (IPv4 đi qua socket IPv6 quy về IPv4); sau proxy thì đúng nhờ ForwardedHeaders ([04-api-auth.md](04-api-auth.md));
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

## Cách viết service (khuôn SmsMarketing)

Mục tiêu: mở một hàm public là biết ngay nó làm gì, không phải nhảy qua hết hàm private này đến hàm private khác. Code có thể dài,
chưa thật gọn, nhưng đọc một mạch từ trên xuống.

- Mỗi hàm public viết liền một use case: kiểm đầu vào → truy vấn → đổi dữ liệu → `SaveChanges` → việc sau lưu (MinIO, thông báo).
  Không chẻ bước thành hàm private chỉ để "gọn".
- Hàm private chỉ khi đoạn đó được gọi **từ 2 chỗ trở lên** (tránh chép trùng), hoặc là một bước gọi ra ngoài dùng lại (đọc Excel, tải file).
  Đoạn chỉ một chỗ gọi thì viết liền vào hàm đang dùng, kể cả đoạn dài.
  Như `DanhBaService` của SMS: hơn 30 hàm public, private chỉ cho Google Sheet / đọc Excel.
- Không `private class` / `private record` / tuple nhiều trường thay kiểu trong service; kiểu cần đặt tên thì đặt ở `Dtos/` của module.
- `Implements/` chỉ chứa `<Ten>Service`. Không lớp helper, không `static class` tiện ích (hàm thuần không đụng DB như cắt chuỗi đặt ở `kho.be.shared/Utils`). Hàm nhiều service cùng dùng đặt ở service
  sở hữu đối tượng đó, khai trên interface, nơi khác inject interface (xem bảng dưới); chọn chỗ đặt sao cho không tạo vòng DI.
- Viết sao cho tự gõ lại được khi bảo vệ: mỗi hàm public theo cùng một khuôn (tìm bản ghi, không có thì ném lỗi → kiểm → gán →
  nhật ký → `SaveChanges` → thông báo), tránh cú pháp khéo (lambda lồng sâu, biểu thức gộp dài).
- Ngoại lệ: các chặng chạy song song của `SigningRunService` (chuẩn bị, ký, hoàn tất, mỗi chặng là một worker đọc channel) giữ hàm
  riêng; hàm đọc Excel / chấm tiêu đề cột của `PackageSessionService`, `SubmissionRegistrationService` giữ hàm riêng.
- Comment ít: không bắt buộc comment từng hàm. Chỉ viết một dòng khi luật nghiệp vụ hoặc lý do kỹ thuật không đọc ra được từ code
  (vì sao khoá dòng, vì sao làm sau commit). Không thuật lại code, không dẫn số điều thông tư khi code đã rõ.

| Hàm dùng chung | Đặt ở |
|---|---|
| Quyền xem hồ sơ chưa Đang lưu (`CanViewInternalArchive`, `EnsureDossierVisible`, `EnsureDocumentVisible`) | `PermissionService` |
| Nhóm con cháu, đường dẫn nhóm (`FindGroupWithDescendantIds`, `FindGroupPath`) | `FondsService` |
| Tên mã danh mục gói, giá trị 18 thẻ hồ sơ, kiểm giá trị trường theo lược đồ | `PackageConfigService` |
| Đọc gói SIP / ghi hồ sơ từ gói | `ArchiveImportService` (thu nộp gọi qua `IArchiveImportService`) |
| Chạy lô ký | `SigningRunService` (singleton) |
| Ghi thông báo scope riêng, dựng câu theo `Type` | `NotificationService` |
| Người có quyền X (kể cả cấp qua key cha, bỏ tài khoản đã xoá) | `PermissionService.FindUserIdsWithPermission` |
| Tài khoản còn hoạt động của cơ quan nộp | `AgencyService.FindActiveUserIds` |
| Cắt khoảng trắng / rỗng thành null, cắt độ dài, kiểm chữ ký đầu tệp | `StringUtils.TrimToNull`, `StringUtils.Truncate`, `FileUtils.HasSignatureAsync` (`kho.be.shared`) |

Xoá tệp trên MinIO: `IFileStorageExternal.DeleteAsync` không ném lỗi (chỉ ghi log), nên service gọi thẳng, không bọc try / catch.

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

- `BackgroundTaskService.Enqueue(kind, refType, refId, requestId, parameters, exclusiveKey, createdByUserId?)`: bấm lại cùng `requestId` trả tác vụ cũ;
  trùng `exclusiveKey` đang chạy thì lỗi 212. Job định kỳ truyền `createdByUserId = AuditLogConstants.SYSTEM_USER`; tác vụ của `system`
  không gửi thông báo cho người tạo (lỗi vẫn báo quản trị).
- `BackgroundTaskJob` là job Hangfire chung, gọi handler keyed theo `Kind` (`IBackgroundTaskHandler`). Lỗi tạm thời thì hẹn chạy lại
  theo mốc 30 / 120 / 300 giây; lỗi khác thì chốt Lỗi.
- Hàm trạng thái `Start`, `ReportProgress`, `ScheduleRetry`, `Succeed`, `Fail` nằm trong `BackgroundTaskService`.
- Job định kỳ: `BackgroundTaskWatchdogJob` (5 phút) chốt Lỗi tác vụ mất nhịp sống; `BackgroundTaskCleanupJob` (2 giờ sáng) xoá tác vụ
  và thông báo quá 30 ngày.
- Quyền xem: quản trị xem hết, người khác chỉ xem tác vụ mình tạo. `ErrorDetail` chỉ trả cho quản trị.

Thêm Kind: hằng `KIND_X` ở `BackgroundTaskConst`, viết handler trong `Module/<X>/Jobs`, đăng ký
`AddKeyedScoped<IBackgroundTaskHandler, XHandler>(KIND_X)`, thêm tiêu đề vào `BackgroundTaskService.BuildTitle`.

- Kind đang có: `DEV_DELAY`, `SIGNING_BATCH_ZIP` (`RefType = SIGNING_BATCH`), `SYSTEM_SIGNING_PREPARE` (`RefType = Accession`), `PACKAGE_VERIFY`, `PACKAGE_BUILD`
  (`RefType = PACKAGE_SESSION`), `ARCHIVE_IMPORT` (queue `import`, `RefType = Accession`), `ARCHIVE_AIP_BUILD` (`RefType = Dossier`), `SUBMISSION_RETURN_ZIP`, `SUBMISSION_PROCESS_ZIP` (`RefType = Registration`), `BACKUP_RUN` (`RefType = BackupRun`), `BACKUP_RESTORE` (`RefType = BackupIncident`), xem [08-2](08-2-luu-tru-sao-luu.md); `SIGNATURE_CHECK` (`RefType = SignatureCheck`), xem [08-3](08-3-luu-tru-kiem-chu-ky.md); `DISPOSAL_EXECUTE` (`RefType = DisposalProposal`), xem [11-2](11-2-huy-de-nghi.md); `SEARCH_REBUILD` (`RefType = SearchIndex`), xem [19-2](19-2-chi-muc-tim-kiem.md).
- `SucceedsInOwnTransaction = true` (nạp gói): handler tự gọi `SucceedInTransaction` trong transaction ghi dữ liệu, chốt Thành công
  cùng lúc dữ liệu vào DB; việc sau commit (dựng AIP, thông báo) phải tự bắt lỗi, ném ra thì job coi là lỗi và chạy lại.
- `IBackgroundTaskHandler.OnFinishedAsync(task)` (mặc định không làm gì): gọi khi tác vụ chốt Xong / Lỗi, trước khi gửi thông báo;
  lỗi trong hook chỉ ghi log. Handler đóng gói dùng nó để chốt Lỗi phiên còn treo khi tác vụ chết giữa chừng (thay
  `OnRunningChangedAsync(false)` của sh).

Bẫy: job định kỳ và handler chạy không có request nên `SaveChanges` không điền được `DeletedBy`; job xoá mềm tự gán
`DeletedBy = AuditLogConstants.SYSTEM_USER`.

## Thông báo

`NotificationService.NotifyAsync` ghi trong scope riêng (DbContext mới), lỗi thì chỉ ghi log. Người nhận là `UserIds`, cộng mọi
quản trị khi `IncludeAdmins`. Câu dựng theo `Type` ngay trong `NotificationService`; Type chưa có mẫu thì dùng `Title` / `Body` truyền vào.

Service từng module nghiệp vụ: ký số, danh mục, đóng gói ở [07-module-nghiep-vu.md](07-module-nghiep-vu.md); lưu trữ ở [08-module-luu-tru.md](08-module-luu-tru.md).
