# Plan: bê ký số (lô tải lên) + đóng gói TT05 sang kho

Trạng thái: **đã duyệt 15/12**, sửa trực tiếp vào repo theo thứ tự ở [03](03-fe-va-thu-tu.md).

## Phạm vi

| Có | Không |
|---|---|
| Mẫu chữ ký, lô ký PDF tải lên (cả thư mục), chạy ký qua plugin, ZIP bản ký, dọn lô bỏ dở | Lô ký theo dự án (`ProjectId`, `ISigningSourceService`, gộp theo link) — chờ thiết kế dự án của kho |
| Công cụ Kiểm tra chữ ký (`verify`, `diagnostics`), tải plugin | Ghi trạng thái ký về văn bản (`337`, `648`–`650`) |
| Đóng gói đủ 5 loại SIP / AIP / DIP như sh: cấu hình, phiên kiểm, dựng ZIP | Đổi bất kỳ luật TT05 nào |

## Đã chốt (15/12)

| Điểm | Chốt |
|---|---|
| Loại gói | Đủ 5 loại như sh, giữ seed 20 schema / 333 trường / 82 mã |
| Plugin | Thêm origin kho vào `OriginMacDinh` của `ks.plugin`, nâng phiên bản, cập nhật `SupportedVersions` |
| Ký thư mục | Phẳng như sh: chỉ giữ tên file, trùng tên bỏ qua, ZIP phẳng |
| Logic thuần (`BuildVerifyPlan`, dựng key / tên file) | Gộp thẳng vào service, không lớp riêng |
| Tên phần mềm PREMIS | `Kho lưu trữ số`, phiên bản `1.0.0` |
| Origin plugin | Chỉ thêm `localhost:4300`; domain thật thêm khi deploy |
| Tải object dạng byte | Thêm `DownloadAsync` vào `IFileStorageExternal` của kho khi cần |

## Đã duyệt cùng plan

| Điểm | Đề xuất | Lý do |
|---|---|---|
| Schema DB | `kyso` (4 bảng), `donggoi` (6 bảng) thêm vào `DbSchemas` | Tách khỏi schema nghiệp vụ thu nộp / bảo quản |
| Mã lỗi | Ký số `5001–5999`, đóng gói `6001–6999`, giữ số đuôi như sh (`601` → `5601`…) | Dải nghiệp vụ trống sau huỷ / danh mục (`4999`) |
| Key quyền | Giữ y chuỗi sh `*.DigitalSignature.*`, `*.Packaging.*` | Như Auth / Core: FE chép màn không đổi key |
| Role | `KhoAdmin` có đủ quyền hai module; SuperAdmin như mọi module | Kho chỉ có 2 role |
| Route | Giữ y route sh `api/v1/digital-signature/...`, `api/v1/packaging/...` | FE chép service không đổi |
| MinIO | Bucket `kho`, prefix `digital-signature/...` và `packaging/...` giữ y sh | Tách khỏi `sip/ aip/ dip/` là kho lưu trữ chính thức |

## Sửa lỗi review đi kèm khi bê (không sửa bên sh)

| # | Sửa |
|---|---|
| K-1 | `AddFiles` kiểm lô còn NEW **trước** khi đẩy MinIO |
| K-2 | Key object nguồn lô ký dùng Guid, không theo `Order` |
| K-3 | Ảnh dấu / chữ ký tay lưu riêng tư, xem qua link ký sẵn |
| K-4 | `progress` dùng quyền xem như `Find` (Admin xem lô người khác) |
| K-6 | ZIP lô ký chạy bằng khung `BackgroundTask` (`RefType = SIGNING_BATCH`) thay job Hangfire riêng |
| D-1 | Câu lỗi viết thẳng trong code đưa vào hằng |
| D-2 | Chốt `Finish` / `FinishBuild` bằng cập nhật có điều kiện trạng thái còn running |

## File

1. [01-ky-so.md](01-ky-so.md) — BE ký số: bảng, service, runner, job, external
2. [02-dong-goi.md](02-dong-goi.md) — BE đóng gói: bảng, seed, service, job, external
3. [03-fe-va-thu-tu.md](03-fe-va-thu-tu.md) — FE app `kho`, thứ tự làm, cách kiểm

## Nguồn

Luật nghiệp vụ không đổi so với sh, nguồn giữ nguyên: `.claude/be/sh/nghiep-vu/09`, `10`, `16`, `32`, `33`;
`.claude/be/sh/ky-so/`; `.claude/be/sh/dong-goi/01`–`11` (đã dẫn TT05 và gói mẫu). Khuôn code theo
`.claude/be/kho/architecture/` và `.claude/fe/kho/architecture/`.
