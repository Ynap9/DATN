# Health check hệ thống

> Kiểm tình trạng DB, Redis, kho file MinIO, tác vụ nền Hangfire, dịch vụ OCR sh.ai cho dev và công cụ giám sát (Grafana, Uptime Kuma, Dozzle xem log).
> Cập nhật 2026-12-05.

## Hai cửa ra

| Cửa | Quyền | Trả về | Dùng cho |
|---|---|---|---|
| `GET /health` | Công khai | Chữ `Healthy` / `Degraded` / `Unhealthy`; HTTP 503 khi Unhealthy, còn lại 200 | Probe của Docker / reverse proxy, cảnh báo theo mã HTTP |
| `GET api/v1/core/system/health` | Công khai (`[AllowAnonymous]`) | `ApiResponse` bọc `SystemHealthDto`: `status`, `checkedAt` (UTC), `totalDurationMs`, `components[]` gồm `name`, `status`, `durationMs`, `description` | Dev xem từng thành phần, Grafana đọc JSON |

Cả hai chạy cùng một bộ check đăng ký trong `Program.cs` (`AddHealthChecks()`), song song, mỗi check có giới hạn riêng.

## Các thành phần

| `name` | Class | Cách kiểm | Lỗi thì |
|---|---|---|---|
| `database` | `infrastructure.data/Base/SqlServerHealthCheck` | `Database.CanConnectAsync` | **Unhealthy** (503): không có DB thì không chức năng nào chạy |
| `redis` | `infrastructure.external/Cache/Base/RedisHealthCheck` | `PING`; chuỗi kết nối rỗng thì không đăng ký | Degraded: thu hồi token chạy theo RAM |
| `minio` | `infrastructure.external/Storage/Base/S3HealthCheck` | `IFileStorageExternal.CheckBucketAsync` = liệt kê tối đa 1 object | Degraded: chỉ chặn tải lên / tải xuống / đóng gói |
| `ai-ocr` | `infrastructure.external/Ai/Base/AiOcrHealthCheck` | `IAiOcrExternal.CheckHealthAsync` = `GET /health` của sh.ai | Degraded: chỉ OCR tự động dừng |
| `hangfire` | `infrastructure.external/BackgroundJob/Base/HangfireHealthCheck` | `IBackgroundJobExternal.CheckConnection`: đọc được storage và còn ≥ 1 server báo nhịp | Degraded: import / xuất / ký / đóng gói nằm chờ |

Giới hạn mỗi check `SystemHealthConst.CHECK_TIMEOUT_SECONDS` (3 giây); quá giờ thì thành phần đó nhận mức lỗi của nó với câu "Quá
thời gian kiểm". Hằng tên, giới hạn, câu mô tả ở `sh.be.shared/Constants/Core/SystemHealthConst.cs` (Redis giữ ở `RedisConst`).

## Luồng API chi tiết

```text
SystemController.Health → ISystemHealthService.Check → ISystemHealthExternal.CheckAsync (SystemHealthExternal, singleton)
  → HealthCheckService.CheckHealthAsync → map HealthReport sang SystemHealthDto
```

- Đệm kết quả `RESULT_CACHE_SECONDS` (10 giây) và chỉ một lượt kiểm chạy một lúc: API công khai nên gọi dồn dập không dồn tải
  xuống DB / MinIO. `/health` không qua đệm.
- Không ghi log mỗi lượt vì công cụ giám sát gọi định kỳ; check lỗi do `HealthCheckService` tự ghi log kèm exception.
- `description` chỉ là câu chung của hệ thống, không đưa chuỗi kết nối, địa chỉ máy chủ hay câu lỗi gốc ra API công khai.

Lưu ý: MinIO chạy sau Cloudflare từng trả 403 cho lượt HEAD đầu tiên, nên kiểm bucket bằng `ListObjectsV2` (GET, `MaxKeys = 1`); đừng
đổi sang `HeadBucket` / `DoesS3BucketExist`.

Lưu ý: instance chạy với `BackgroundJob:Enabled = false` không tự xử lý job, nhưng `hangfire` vẫn Healthy nếu instance khác đang chạy
server Hangfire trên cùng DB; Degraded chỉ khi không còn server nào báo nhịp.

## Đã kiểm (2026-12-05, DB dev + MinIO thật)

| Ca | Kết quả |
|---|---|
| Mọi thành phần chạy | 4 thành phần Healthy, tổng khoảng 240 ms; `/health` 200 |
| Tắt Redis (`docker stop sh-redis`) | `redis` Degraded ngay, tổng Degraded, `/health` 200 |
| `S3__S3_URL` trỏ địa chỉ không tới được | `minio` Degraded đúng 3 giây, câu "Quá thời gian kiểm" |
| Gọi lại trong 10 giây | Trả kết quả đệm, khoảng 9 ms |

Chưa kiểm ca DB sập khi đang chạy (API không khởi động được khi thiếu DB vì seeder chạy lúc khởi động).
