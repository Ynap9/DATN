# Rà soát trước thi công: lỗi, số đo và quyết định ngày 02/12

> **Phần 7/7** · trước: [06-de-xuat-mo-hinh.md](06-de-xuat-mo-hinh.md) · mục lục: [README.md](README.md)
>
> Viết 2026-12-02 sau khi đọc lại code `sh.be/.../DigitalSignature`, plugin 3.0.0, kssm / ksts, soHoaSaoMai và đo thật TSA / OCSP của
> Ban Cơ yếu. Căn cứ pháp lý đã đối chiếu nguyên văn ở [01](01-phap-ly-va-chuan.md). Mỗi mục `R` được plan thi công dẫn lại ([../plans/ky-so-thi-cong.plan.md](../plans/ky-so-thi-cong.plan.md)).
> Chưa build, chưa chạy container, chưa ký bằng token thật.

## Số đo thật (02/12/2026, từ máy phát triển)

| Mục | Kết quả | Hệ quả |
|---|---|---|
| TSA `tsa.ca.gov.vn` | 17–20 ms mỗi lượt (5 lần), token ~3,8 KB gồm 2 chứng thư, policy `2.16.704.1.1.1.2`, chứng thư TSA do **Root G2 cấp trực tiếp** | "2–131 giây" đo ở kssm không còn đúng; nút thắt là token |
| OCSP `ocsp.ca.gov.vn` | Mỗi lần gọi trả bản **mới** (`Produced At` = lúc gọi), có echo nonce, hiệu lực 3 giờ | Lấy OCSP sau TSA là khả thi |
| Đồng hồ responder OCSP | **Chạy nhanh hơn giờ thật 87–153 giây**, nhiều node lệch khác nhau (6 lần đo liên tiếp) | Kiểm `thisUpdate ≤ now` chặt sẽ chặn ngẫu nhiên; cần dung sai |
| OCSP cho CA G2 và cho chứng thư TSA | Trả `successful` (responder ký bằng chứng thư "kiểm tra trạng thái trực tuyến 01v", EKU OCSP Signing) | DSS có thể đủ revocation cho cả chuỗi người ký và TSA |
| CRL của chứng thư lá | `http://ca.gov.vn/pki/pub/crl/cpcag2.crl` vẫn **404**, https không tới được | Chỉ dùng OCSP |
| Chứng thư lá mẫu | KeyUsage: Digital Signature + Non Repudiation (+ Key/Data Encipherment); EKU: TLS client, E-mail, Smartcard Logon; **không** có Document Signing | Không được đòi EKU ký tài liệu |
| Chứng thư lá mẫu, subject | `O=BỘ GIÁO DỤC VÀ ĐÀO TẠO, OU=TRƯỜNG ĐẠI HỌC XÂY DỰNG HÀ NỘI, OU=PHÒNG QUẢN LÝ ĐÀO TẠO, CN=<tên người>` | Cần luật chọn "tên cơ quan" cho dòng hiển thị TT05 |

## Lỗi và thiếu sót tìm được

| # | Phát hiện | Bằng chứng | Xử lý ở |
|---|---|---|---|
| R1 | **Container không có font.** `Dockerfile` dùng `aspnet:9.0` trơn; `AppearanceFontResolver.Locate` chỉ tìm trong thư mục font hệ thống, không thấy thì `ResolveTypeface` trả `null` và PdfSharp lỗi → file `635`. Chưa chạy container để xác nhận | `sh.be.api/Dockerfile`, `AppearanceFontResolver.cs` | Phần 0 bước 1 |
| R2 | **Bộ nhớ theo cỡ file.** `PdfRevisionReader.Load` đổi cả file sang chuỗi Latin1 (2 byte / ký tự), `PatchByteRange` làm lại lần nữa, `PrepareAsync` giữ tới 16 file chuẩn bị (mỗi file `Bytes` + `SignedContent`). Không có trần cỡ từng file (chỉ 512 MB cho cả lượt tải lên) | `PdfRevisionReader.cs:35`, `PdfPreparer.PatchByteRange`, `SigningBatchConst.PREFETCH_FILES` | Phần 0 bước 3 |
| R3 | **PDF thật chưa thử.** Không xử lý `/Rotate`, `CropBox`; MediaBox chỉ lấy ở trang hoặc nút `/Pages` gốc; `/AcroForm` dạng tham chiếu gián tiếp → `625`; cây trang đọc bằng Regex. Không có project test nào | grep `Rotate` / `CropBox` trong `DigitalSignature/` = 0 kết quả | Phần 0 bước 4–5, Phần 1 KY-05 |
| R4 | **OCSP lấy lúc mở phiên (trước TSA)** trái hướng chuẩn: bằng chứng thu hồi phải mới hơn thời điểm ký. pyHanko đã báo "OCSP response is too recent" khi kiểm file B-T bằng OCSP hiện tại | [02](02-kiem-chung.md); số đo trên | Phần 1 KY-02, KY-04 |
| R5 | **Chữ ký thô không kiểm khi nhận.** `SubmitSignatures` chỉ giải base64; sai khoá, sai thuật toán (ECDSA) hay rác chỉ lộ ở `EnsureValid` sau khi đã gọi TSA | `SigningQueueExternal.SubmitSignatures` | Phần 1 KY-08 |
| R6 | **Plugin `mo-phien` không chặn khoá phần mềm.** Chỉ `kiem-tra-token` và quét chứng thư có kiểm `OnUsbToken`; `SigningSession.Open` không kiểm. Tài liệu [03](03-review-loi.md) và [05](05-plugin.md) ghi "plugin từ chối khoá phần mềm" là chưa đúng | `SigningSession.Open`, `TokenVerifier` | Phần 2 PL-05 |
| R7 | **Lỗi plugin không có mã.** `KetQuaKyDto` chỉ có chuỗi `Loi`: rút token giữa lô thì cả đợt bị tính file lỗi thay vì dừng lô | `KyLoDto.cs`, `SigningQueueExternal.SubmitSignatures` (`IsSessionLost` do FE tự đặt) | Phần 2 PL-08, Phần 4 KS-06 |
| R8 | **Plugin chỉ có một phiên cho cả máy; server không cấm mở phiên thứ hai.** Mở phiên lô B làm lô A đang chạy mất phiên | `SigningSession` singleton; `SigningBatchService.OpenSession` không kiểm lô khác | Phần 1 SV-01 |
| R9 | **Origin FE của sh chưa nằm trong `OriginMacDinh`** (chỉ `ksts.yna.io.vn`, `v2.nhaplieu.com`, localhost); bản phát hành là một exe **không kèm file cấu hình** nên khoá ghim trong `appsettings.json` (plan cũ cho ticket) không dùng được | `PluginConstants.cs`, `Program.cs` | Phần 2 PL-08 |
| R10 | **Gọi OCSP / CRL theo URL trong chứng thư** của PDF tải lên (màn kiểm tra) là đường để máy chủ gọi tới địa chỉ tuỳ ý | thiết kế KT-01 / NV-02 | Phần 3 KT-01 |
| R11 | TSA, danh sách CA ghim viết cứng trong `TimestampConst` / `CertificateConst` (TSA chạy http) | hai file hằng | Phần 0 bước 2 |
| R12 | **Hiển thị TT05:** mặt chữ ký in tên người (CN), chưa tên cơ quan; thời gian in 7 chữ số lẻ giây (`APPEARANCE_TIME_FORMAT`); font Times New Roman chưa có trong container | `PdfPreparer.PlanAnnotations`, `PdfSigningConst` | Phần 1 KY-05 |
| R13 | **Nghiệp vụ ký theo dự án:** danh sách file là ảnh chụp lúc tạo lô; văn bản sửa file sau khi ký (import sửa văn bản, mở lại dự án) thì dấu "đã ký" không còn đúng; dự án do Admin cho qua (`isForced`) có thể còn văn bản chưa QA Đạt | [22](../nghiep-vu/22-nghiem-thu-du-an.md) | Phần 4 KS-12, KS-13 |
| R14 | **Quy mô:** dự án vài nghìn file. Token ~0,2–1,5 giây mỗi chữ ký thì 6.000 file mất khoảng 20 phút đến 2,5 giờ; OCSP hiệu lực 3 giờ; bản đồ A0 rất nặng | số đo ksts, [10](../nghiep-vu/10-lo-ky.md) | Phần 1 KY-02, Phần 4 KS-07 |
| R16 | **Phạm vi sử dụng và CA trung gian chưa được kiểm.** NĐ 68 Điều 31 đòi chứng thư "phù hợp phạm vi sử dụng", Điều 32 đòi mọi chứng thư trong chuỗi còn hiệu lực theo Điều 31; plan 28/11 chỉ kiểm trạng thái chứng thư lá | [01](01-phap-ly-va-chuan.md) | Phần 1 KY-02, Phần 3 KT-01 |
| R17 | **DSS thiếu tầng gốc.** QCVN 16 mục 2.1.2 đòi chứng thư người ký, trung gian và gốc đều kèm CRL / OCSP; plan 28/11 không có CRL. Đo 02/12: CRL của Root tải được, CRL của CA phục vụ trả 404 | [01](01-phap-ly-va-chuan.md) | Phần 1 KY-04 |
| R18 | **Người vận hành khác chủ chứng thư.** Chứng thư công vụ chỉ cấp cho cơ quan, cán bộ (NĐ 68 Điều 2, 10), công ty thi công không tự có; hệ thống chưa ghi nhận ai xác nhận mình được ký | NĐ 68, TT05 Điều 8.1.c | Phần 4 NV-05 |
| R15 | `ky-so/README` ghi mô hình "chờ duyệt"; [06](06-de-xuat-mo-hinh.md) ghi "chưa lên plan" và Ed25519 (plan đã chốt ECDSA P-256 ở Q1) | các file đó | đã sửa 02/12 |

Lưu ý ngoài phạm vi: `appsettings.json` của `sh.be.api` đang chứa S3 access key; nên chuyển sang biến môi trường trước khi repo công khai.

## Quyết định 02/12/2026

| # | Điểm | Chốt |
|---|---|---|
| Q5 | Dòng hiển thị TT05 | **Cơ quan nếu có, không thì tên người.** Cơ quan = `OU` đầu tiên của subject, không có thì `O`, không có thì `CN`. Luật chọn OU / O kiểm lại trên 2–3 chứng thư thật ở KS-07 |
| Q6 | Phạm vi CA | **Ban Cơ yếu**; danh sách CA ghim, URL TSA, host OCSP cho phép đưa vào cấu hình để sau này thêm Viettel, VNPT, FPT, MISA (cần nghiên cứu riêng Root CA quốc gia, TSA, OCSP từng nhà) |
| Q7 | Job ticket PL-07 | **Dời sang đợt sau.** Làm PL-01…06 và PL-08 trước |
| Q8 | Font | **Times New Roman thật** (đúng TT05) chép vào image Linux; file font lấy từ Windows, không đẩy lên repo, bản quyền do người triển khai chịu |

> **Tiếp:** [../plans/ky-so-thi-cong.plan.md](../plans/ky-so-thi-cong.plan.md) — bộ plan thi công đã sửa theo các mục trên.
