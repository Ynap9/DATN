# DB demo SO_HOA_DEMO

> Dữ liệu demo bảo vệ đồ án: tài khoản 4 vai trò, 6 dự án phủ 4 trạng thái, văn bản ở mọi trạng thái kiểm / QA. Task 108, cập nhật 2026-12-05.

DB `SO_HOA_DEMO` nằm trên SQL Server chung `127.0.0.1,14330` (qua tunnel), tách khỏi DB dev `SO_HOA_DB` và **giữ lại** sau khi dựng.
Dữ liệu dựng bằng API thật của BE (`sh.be/tools/demo/dung-demo.py`) nên đi đúng luật nghiệp vụ, có audit, log kiểm / QA, thông báo như
người dùng thao tác. Không có dữ liệu chèn SQL, không có tên `ZZTEST`.

## Có gì trong DB

| Tài khoản | Họ tên | Vai trò |
|---|---|---|
| `admin` | (seeder) | SuperAdmin, chỉ dùng tạo tài khoản |
| `admin.lan` | Trần Thị Lan | Admin |
| `leader.minh`, `leader.ha` | Lê Quang Minh, Phạm Thu Hà | Leader |
| `data.an`, `data.binh`, `data.cuong` | Nguyễn Văn An, Hoàng Thị Bình, Đỗ Mạnh Cường | Data |
| `qa.dung`, `qa.giang` | Vũ Thị Dung, Bùi Hương Giang | QA |

Mật khẩu không ghi trong repo: hỏi chủ đồ án. Email dạng `<tài khoản>@example.com` để mail hệ thống không tới người thật.

| Dự án | Metadata | QA | Trạng thái | Văn bản |
|---|---|---|---|---|
| Số hoá hồ sơ lưu trữ UBND huyện Gia Lâm năm 2026 | Công văn | Có | Đang triển khai | 20: chưa kiểm, đã kiểm chờ QA, QA đạt, bị trả |
| Số hoá quyết định Sở Nội vụ Hà Nội năm 2026 | Quyết định | Không | Đã xong | 12 đã kiểm, có biên bản nghiệm thu |
| Số hoá hồ sơ cán bộ Sở Tài chính Hà Nội | Hồ sơ cán bộ | Có | Đang nghiệm thu | 16 QA đạt (tự vào nghiệm thu) |
| Số hoá công văn đi UBND quận Long Biên năm 2025 | Công văn | Không | Hết hạn | 14: 11 đã kiểm, 3 chưa kiểm (job hạn dự án chuyển) |
| Số hoá quyết định khen thưởng Sở Nội vụ năm 2026 | Quyết định | Có | Đang triển khai | 20: chưa kiểm, chờ QA, QA đạt, bị trả |
| Số hoá công văn đến UBND huyện Đông Anh năm 2026 | Công văn | Không | Đang triển khai | 15: 3 đã kiểm, còn lại chưa kiểm |

- Metadata "Công văn" có trường kiểu danh mục "Thời hạn bảo quản"; mọi trường bật Tính tiền nên màn Tiền công có số.
- Văn bản trỏ PDF công khai `https://minio-api.yna.io.vn/datn/pdf/...` (danh sách ở `sh.be/tools/demo/van-ban-mau.json`), không tải
  PDF lên MinIO. Leader / Data / QA của từng dự án theo `PROJECTS` trong `demo_du_lieu.py`; giá công ty / thực nhận 300 / 250 đ một trường
  (Data), 1.000 / 800 đ một lượt chấm (QA).
- Hai dự án đầu trên DB hiện tại do Task 108 phần A dựng bằng trình duyệt ([kết quả](../nghiep-vu/38-kiem-tron-luong-demo.md)), nên khác bản script một chút: dự án Gia Lâm có một văn bản
  đã qua 3 lần trả, về pool rồi được giao lại, và 4 file tên dạng `...__bacGiangTrangUpCheckSua.pdf` (bản script đã lọc các file này).
  DB còn một dự án đã xoá mềm (id 3, bản dựng dở) và 3 phiên đóng gói SIP hộp Đ07: phiên 1 lỗi (Excel thử sai mã lưu trữ), phiên 2 và 3
  dựng xong; phiên đã kết thúc không huỷ được (`705`) nên giữ.

## Dựng lại từ đầu

Chạy ở thư mục gốc repo, BE đã build Debug. Mất khoảng 12 phút (import + nhập liệu + chấm qua API, phần lớn thời gian là import nền).

```bash
# 1. DB trắng + migration + RCSI (BE giả định bật READ_COMMITTED_SNAPSHOT, xem 22-nghiem-thu-du-an.md)
sqlcmd -C -S 127.0.0.1,14330 -U sa -P <mật khẩu sa> -Q "CREATE DATABASE SO_HOA_DEMO"
dotnet ef database update --project sh.be/sh.be.infrastructure.data --startup-project sh.be/sh.be.api \
  --connection "Data Source=127.0.0.1,14330;Initial Catalog=SO_HOA_DEMO;User Id=sa;Password=<mật khẩu sa>;TrustServerCertificate=True"
sqlcmd -C -S 127.0.0.1,14330 -U sa -P <mật khẩu sa> -Q "ALTER DATABASE SO_HOA_DEMO SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE"

# 2. SMTP giả (tạo tài khoản và job hạn dự án gửi mail) rồi BE trỏ DB demo; lần chạy đầu seeder tạo role + admin
pip install aiosmtpd openpyxl
python -m aiosmtpd -n -l 127.0.0.1:2525 &
cd sh.be/sh.be.api
ConnectionStrings__SO_HOA_DB="Data Source=127.0.0.1,14330;Initial Catalog=SO_HOA_DEMO;User Id=sa;Password=<mật khẩu sa>;TrustServerCertificate=True" \
ASPNETCORE_ENVIRONMENT=Development Email__Smtp__Host=127.0.0.1 Email__Smtp__Port=2525 Email__Smtp__EnableSsl=false \
Email__Smtp__UseDefaultCredentials=true dotnet run --no-build --no-launch-profile --urls http://localhost:5265 &

# 3. Tài khoản rồi dữ liệu (mật khẩu chỉ ở biến môi trường)
cd ../tools/demo
export DEMO_API=http://localhost:5265 DEMO_ADMIN_PASSWORD=<mật khẩu admin> DEMO_PASSWORD=<mật khẩu demo>
python dung-demo.py tai-khoan
python dung-demo.py du-lieu
```

FE demo: `ng serve admin` như thường, `environment` trỏ BE cổng 5265. Hangfire dùng chung connection string nên DB demo có job riêng.

## Script

| File | Việc |
|---|---|
| `dung-demo.py` | Điểm vào: `tai-khoan` (8 tài khoản), `du-lieu` (metadata + 6 dự án) |
| `demo_api.py` | Đăng nhập `connect/token` (token ở cookie `sh_access_token`), gọi API kiểm `code`, tải file multipart, chờ tác vụ nền |
| `demo_du_lieu.py` | `METADATA`, `PROJECTS` và các bước: thêm thành viên + giá, import Excel, chia phiếu, nhập liệu, chấm QA, nghiệm thu / hết hạn |
| `van-ban-mau.json` | 97 PDF công khai (tên file, hồ sơ, hộp, link, số trang) dùng làm văn bản |

- Mỗi bước gọi đúng API màn hình dùng, đúng vai trò: Admin tạo metadata / dự án / giá và hoàn tất nghiệm thu, Leader thêm thành viên,
  import, chia phiếu; Data gọi `submission/check`, QA gọi `submission/qa`. Dự án tự vào nghiệm thu theo luật BE (văn bản cuối QA đạt / được kiểm).
- Dự án trùng tên đã có thì bỏ qua cả dự án, nên chạy lại an toàn; tài khoản đã có thì bỏ qua.
- Dự án Hết hạn: tạo với ngày kết thúc đã qua (`DOING` vẫn nhận import / kiểm), xong gọi `project/deadline-check/run` để job chuyển `EXPIRED`.

Lưu ý: Lần chạy bị ngắt giữa một dự án để lại dự án dở (có thể chưa có văn bản) mà lần sau bỏ qua vì trùng tên. Xoá dự án đó (Admin, màn
Dự án → Xoá) rồi chạy lại. Đừng chạy `du-lieu` qua `timeout` ngắn: một lần chạy trọn quá 9 phút.
Lưu ý: Danh sách ứng viên `member/candidates` bỏ người đã là thành viên của cặp, nên id người nhận phiếu phải lấy từ `member/paging`.
Lưu ý: Cloudflare trước MinIO chặn User-Agent `Python-urllib` (403) với link `datn/pdf/`; BE tải bằng `HttpClient` không gửi UA nên vẫn
qua. Script không tải PDF nên không vướng; tự tải để kiểm thì đặt UA khác (ví dụ `curl/8.0`).
Lưu ý: Leader mặc định không có `Function.Construction.Project.Accept` ([03](../nghiep-vu/03-vai-tro-mac-dinh.md)), nên script để Admin hoàn tất
nghiệm thu. Muốn demo Leader nghiệm thu thì gán thêm key này cho role Leader.

## Đã kiểm

Ngày 2026-12-05: dựng từ DB trắng `SO_HOA_DEMO_THU` (BE thứ hai cổng 5266) theo đúng các lệnh trên, ra đủ 6 dự án đúng trạng thái và
phân bố văn bản như bảng; DB thử, BE và 6 file import trên MinIO đã xoá.
