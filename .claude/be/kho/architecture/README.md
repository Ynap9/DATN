# Kiến trúc Backend kho.be

> Web Kho lưu trữ, tách khỏi web thi công (sh.be): DB `KHO_DB`, khoá token, Hangfire, cookie đều riêng. Cập nhật 2026-12-11 (dựng base), 2026-12-15 (thêm ký số, đóng gói).

.NET 9, ASP.NET Core Web API, EF Core + SQL Server, ASP.NET Identity, OpenIddict, Hangfire, SignalR, AutoMapper, NLog. Khuôn gọn: entity thuần dữ liệu, service truy vấn thẳng `KhoDbContext`, không Repository / Query / UnitOfWork / DomainService.

Lưu ý: chạy lần đầu phải có user-secrets của `kho.be.api` (xem [05-ha-tang.md](05-ha-tang.md)); thiếu chuỗi kết nối, `SecretKey`
hoặc `Seed:Admin:*` thì API dừng ngay khi khởi động kèm câu báo khoá thiếu.

## Sáu project

```text
kho.be.api                      Program.cs, controller, PermissionAttribute, middleware thu hồi token, AuthWorker, Swagger
kho.be.applications             BaseService, service (Implements), interface service, DTO, job Hangfire, interface External
kho.be.domain                   Entity (Module/Auth, Module/Core, Module/DigitalSignature, Module/Packaging, Module/Category, Module/Archive, Module/Usage, Module/Submission)
kho.be.infrastructure.data      KhoDbContext, Migrations, Seeder, SqlServerHealthCheck
kho.be.infrastructure.external  Hangfire, SignalR, S3/MinIO, Mail, health, ký PDF / TSA / OCSP, đọc Excel, dựng gói TT05
kho.be.shared                   Constants, ApiResponse / ErrorCodes / exception, PagingResult, Settings, Utils, ISoftDelted
```

## Chiều phụ thuộc

```text
api            → applications, infrastructure.data, infrastructure.external
applications   → infrastructure.data, domain, shared      (service dùng thẳng KhoDbContext)
external       → applications, shared                     (implement interface External khai ở applications)
data           → domain, shared
domain         → shared
```

Khác sh.be: `applications → data` (sh.be ngược lại, data implement Repository / Query của tầng trong).

## Mục lục

| Phần | Nội dung |
|---|---|
| [01-tong-quan.md](01-tong-quan.md) | Khác sh.be ở đâu, nguồn gốc file chép, chạy thử |
| [02-domain-data.md](02-domain-data.md) | Entity, `ISoftDelted`, `KhoDbContext`, migration, seeder |
| [03-applications.md](03-applications.md) | `BaseService`, service, DTO, transaction, async, tác vụ nền, thông báo |
| [04-api-auth.md](04-api-auth.md) | Controller, quyền, OpenIddict, cookie, thu hồi token |
| [05-ha-tang.md](05-ha-tang.md) | Cấu hình, user-secrets, Hangfire, SignalR, MinIO, mail, health, Docker |
| [06-conventions.md](06-conventions.md) | Quy ước code và cách thêm một chức năng mới |
| [07-module-nghiep-vu.md](07-module-nghiep-vu.md) | Service từng module: ký số, danh mục, đóng gói |
| [08-module-luu-tru.md](08-module-luu-tru.md) | Module lưu trữ: phông, nạp gói, hồ sơ, chuyên đề, kiểm tra tài liệu, sổ phương tiện lưu trữ |
| [08-3-luu-tru-kiem-chu-ky.md](08-3-luu-tru-kiem-chu-ky.md) | Lưu trữ (tiếp): kiểm chữ ký số định kỳ (8 trạng thái, thông báo), gia hạn dấu thời gian lưu trữ (PAdES-B-LTA), lịch sử phiên bản văn bản |
| [08-2-luu-tru-sao-luu.md](08-2-luu-tru-sao-luu.md) | Lưu trữ (tiếp): sao lưu 2 bộ, khoá ghi khi sao lưu, giữ theo chu kỳ, nhật ký / biên bản, sự cố + phục hồi tệp, xuất lịch sử hồ sơ |
| [09-module-su-dung.md](09-module-su-dung.md) | Module sử dụng: mức công bố, đề xuất / duyệt công bố, trưng bày chuyên đề, nhật ký truy cập, tra cứu cho độc giả |
| [10-module-thu-nop.md](10-module-thu-nop.md) | Module Thu nộp: đăng ký nộp, mục lục, cấp mã, xét của kho (trả lại / đồng ý / từ chối), nộp gói SIP |
| [10-2-thu-nop-tiep-nhan.md](10-2-thu-nop-tiep-nhan.md) | Thu nộp (tiếp): thu nộp trực tiếp, tiếp nhận và xử lý nghiệp vụ |
| [10-3-thu-nop-phe-duyet.md](10-3-thu-nop-phe-duyet.md) | Thu nộp (tiếp): phê duyệt, văn bản phê duyệt, ký số, ZIP trả lại hồ sơ không đạt |
| [10-4-thu-nop-ho-so-qua-trinh.md](10-4-thu-nop-ho-so-qua-trinh.md) | Thu nộp (tiếp): hồ sơ quá trình + ZIP, báo cáo QLNN, nguồn nộp đến hạn, job nhắc đầu tháng |
| [11-module-huy.md](11-module-huy.md) | Module Hủy tài liệu: danh mục hết giá trị, quét hằng năm, gia hạn, giữ lại, cảnh báo, kết xuất DM_HETGT |
| [11-2-huy-de-nghi.md](11-2-huy-de-nghi.md) | Hủy (tiếp): đề nghị, thẩm định, quyết định, thực hiện huỷ (xoá tệp ở kho chính và bộ sao lưu) |
| [12-module-doc-gia.md](12-module-doc-gia.md) | Đăng ký độc giả: tự đăng ký, duyệt cấp tài khoản DocGia, từ chối, hai trục đối tượng |
| [13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md) | Phiếu yêu cầu đọc / sao: xét từng dòng, trình QLNN tài liệu có điều kiện, Lãnh đạo duyệt theo đợt |
| [14-module-ban-cap.md](14-module-ban-cap.md) | Bản cấp: bản đọc theo phiếu, bản sao, bản sao có xác thực (ký K02), gói DIP, bản giấy, job xoá sau hạn |
| [15-module-cung-cap-thong-tin.md](15-module-cung-cap-thong-tin.md) | Phiếu cung cấp thông tin: danh mục / trích xuất / tổng hợp, xét, tải kết quả, Lãnh đạo duyệt, ký, trả |
| [16-module-theo-doi-han.md](16-module-theo-doi-han.md) | Theo dõi hạn chung: đăng ký nộp, độc giả, phiếu gộp một bảng; job nhắc đúng ngày hạn và khi quá hạn |
| [17-module-so-phuc-vu-doc-gia.md](17-module-so-phuc-vu-doc-gia.md) | Bốn sổ TT06 (độc giả, phiếu đọc, phiếu sao, xác thực): xem theo khoảng ngày, xuất Excel có tờ bìa |
| [19-tim-toan-van.md](19-tim-toan-van.md) | Tìm trong nội dung văn bản bằng OpenSearch: quyền xem, thứ hạng, giới hạn lượt, từ khoá không vào log |
| [19-2-chi-muc-tim-kiem.md](19-2-chi-muc-tim-kiem.md) | Quản lý chỉ mục tìm kiếm: hàng đợi, đối soát hằng đêm, dựng lại, hồ sơ lỗi |
| [19-3-van-hanh-tim-kiem.md](19-3-van-hanh-tim-kiem.md) | Vận hành máy chủ OpenSearch: cài, đổi mật khẩu / chứng thư, khi nào dựng lại, xử lý lỗi |
| [18-trang-chu-so-lieu.md](18-trang-chu-so-lieu.md) | Trang chủ số liệu: thẻ số liệu, việc cần chú ý, hoạt động và tỷ lệ đúng hạn trong kỳ, xuất Excel thống kê |
| [09-module-su-dung.md](09-module-su-dung.md) | Tra cứu cho độc giả: lọc hồ sơ công bố, mục lục, bản đọc toàn văn đóng tên lưu trữ |
| [08-module-luu-tru.md](08-module-luu-tru.md) | Sổ phương tiện lưu trữ: hạn chuyển đổi = hết độ bền − 1 năm, cờ vàng / đỏ, đổi trạng thái, chặn xoá |

Plan dựng base: [../plans/dung-base-kho/README.md](../plans/dung-base-kho/README.md). Plan bê ký số + đóng gói từ sh:
[../plans/ky-so-dong-goi/README.md](../plans/ky-so-dong-goi/README.md). Quy ước chung hai bên:
[../../../chung/quy-uoc-code-chung.md](../../../chung/quy-uoc-code-chung.md).
