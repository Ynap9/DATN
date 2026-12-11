# Plan dựng base web Kho lưu trữ (kho.be + projects/kho)

> Trạng thái: **làm dở: BE bước 1–10 và FE bước 11 xong, đã vào main** (2026-12-11; thu nộp bước 12 chưa làm). Plan duyệt 2026-12-11. Agent Opus khảo sát, PM kiểm lại các khẳng định chính trên code thật.

## Đã chốt

| Điểm | Chốt |
|---|---|
| Tách hệ thống | `kho.be` là solution riêng cạnh `sh.be`, **chép** base code, không tham chiếu project nào của sh.be; DB và host riêng; tài khoản kho tách khỏi thi công |
| Khuôn BE | Theo SMS Marketing / e.huce: entity thuần dữ liệu (public, `[Table]`, `[Index]`, `ISoftDelted`, không FK); **service chứa nghiệp vụ và truy vấn thẳng `KhoDbContext`**; không Repository / Query / UnitOfWork / DomainService |
| Hạ tầng | Chép đủ như sh.be **trừ Redis**: OpenIddict, cây quyền, AuditLog, Hangfire, SignalR, MinIO, mail, khung tác vụ nền, thông báo, health check |
| Thu hồi token | Theo e.huce: middleware kiểm token của authorization (`oi_au_id`) đã `Revoked`; khoá / xoá / đổi mật khẩu thu hồi mọi authorization của user |
| Vai trò seed | Chỉ `SuperAdmin` + `KhoAdmin`; vai trò nghiệp vụ seed khi làm module tương ứng |
| Hạ tầng dev | DB `KHO_DB` trên SQL Server dev sẵn có; MinIO một bucket `kho`, prefix `sip/`, `aip/`, `dip/`, `backup/` |
| FE | App `projects/kho` trong workspace `sh.fe`, dùng chung `lib-components`; `core/` + `shared/` chép riêng, không sửa code app thi công (nay là `sohoa`) ([plan FE](../../../../fe/kho/plans/dung-base-kho-fe/README.md)) |
| Phạm vi đợt này | Base trước (bước 1–11, 13–15, khoảng 47 giờ); module thu nộp gói SIP (bước 12) làm sau khi base được duyệt |

PM tự chốt (kỹ thuật): giữ chiều `external → applications` để chép external gần nguyên; giữ `HasQueryFilter(!Deleted)` toàn cục
(an toàn hơn tự viết `!x.Deleted`); logic trạng thái `BackgroundTask` (Start / Succeed / Fail / Retry) chuyển vào `BackgroundTaskService`.

## Code khác plan

| Chỗ | Plan | Code | Lý do |
|---|---|---|---|
| `ISoftDelted` | `kho.be.domain/Interfaces` | `kho.be.shared/Interfaces` | `KhoDbContext` và utils cùng dùng, shared là tầng thấp nhất |
| Nguồn CORS | `AllowedHosts` | `AllowedOrigins` | `AllowedHosts` còn là bộ lọc Host; đặt URL vào đó thì mọi request trả 400 |
| Khoá bucket | `S3:BUCKET` | `S3:S3_BUCKET` | Giữ tên khoá của `S3Settings` chép từ sh.be |
| Thu hồi token | Đếm token `Revoked` của authorization | Xét trạng thái authorization còn `valid` | Đăng xuất / thu hồi đổi trạng thái authorization; một câu tra theo khoá chính |
| Luồng password | Không nói | Tạo authorization ad-hoc tường minh | Không xin `offline_access` thì OpenIddict không tạo authorization, token thiếu `oi_au_id` |
| `SecretKey` | Sinh ngẫu nhiên đủ dài | Đúng 32 byte | Khoá vừa ký vừa mã hoá AES-256; 64 byte thì OpenIddict từ chối |
| Hangfire dashboard | Như sh.be | Chỉ Development | Không có đăng nhập riêng |

Chi tiết: [kiến trúc kho.be](../../architecture/README.md).

## Mục lục

| Phần | Nội dung |
|---|---|
| [01-khao-sat-cau-truc.md](01-khao-sat-cau-truc.md) | So sánh khuôn sh.be / SMS / e.huce, cây thư mục, chiều tham chiếu, namespace, schema, dải mã lỗi |
| [02-chep-tu-sh.md](02-chep-tu-sh.md) | Chép gì từ sh.be theo từng project, sửa gì khi chép, thứ không chép |
| [03-auth-ha-tang.md](03-auth-ha-tang.md) | OpenIddict, cookie, CORS, thu hồi token, vai trò, cây quyền, DB, cấu hình, Hangfire, cổng |
| [04-cac-buoc.md](04-cac-buoc.md) | 15 bước thi công kèm tiêu chí xong và giờ, module thu nộp, rủi ro / bẫy, điểm mở |
| [Plan FE](../../../../fe/kho/plans/dung-base-kho-fe/README.md) | `projects/kho`: angular.json, alias, environment, chép core / shared, Docker / nginx |

## Input

- `sh.be` và `sh.fe` trên `feature/cường` (HEAD `4623fb4`), build sạch, test 384/384.
- Dự án mẫu: `C:\Users\Admin\workspace\SmsMarketing` (`thongbao.be.*`), `C:\Users\Admin\workspace\e.huce\src\BE` (tài liệu `.claude\docs`).
- Danh sách task kho cũ `Downloads\Cường\M3_KySo_KhoLuuTru_DanhSachTask.txt` (chỉ lấy nghiệp vụ, bỏ kiến trúc cũ).

## Expected output

- `kho.be.api.sln` build 0 lỗi; API chạy cổng 5275, đăng nhập `connect/token` được, `/health` Healthy, EF "No changes".
- `npm run build:kho` và `npm run build:sohoa` đều sạch; web kho cổng 4300 đăng nhập, quản lý người dùng / vai trò / quyền, xem nhật ký, tác vụ nền.
- `sh.be.api.sln` vẫn build sạch (không bị đụng). Bộ tài liệu `.claude/be/kho/architecture/` và `.claude/fe/kho/` viết xong.

## Điểm cần chú ý

- Chép code nghĩa là sau này sửa lỗi ở sh.be **không** tự sang kho; tài liệu kho ghi nguồn gốc từng phần để đối chiếu.
- Mọi bí mật (chuỗi kết nối, `SecretKey`, mật khẩu admin seed) chỉ ở user-secrets; riêng client secret commit trong `appsettings.json` (trùng environment FE); sh.be đang để cứng trong `SeedUser.cs`, không chép kiểu đó.
- Không commit khi người dùng chưa duyệt bản build cuối.

> **Tiếp:** [01-khao-sat-cau-truc.md](01-khao-sat-cau-truc.md) — so sánh khuôn và cấu trúc kho.be.
