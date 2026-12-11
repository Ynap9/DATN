# Plan thi công ký số, phần 0: nền vận hành trước khi sửa mật mã

> **Phần 0/4** · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md) · tiếp: [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md)
>
> Trạng thái: **đã thi công 02/12, đã commit; container chạy API với DB thật đã thử 04/12** (duyệt 02/12, thêm sau rà soát [../ky-so/07-ra-soat-truoc-thi-cong.md](../ky-so/07-ra-soat-truoc-thi-cong.md), mục R1, R2, R3, R11).
> Mục đích: lỗi không liên quan chuẩn PAdES nhưng làm hỏng ký thật (font, RAM, PDF lạ, thiếu test) phải lộ ra **trước** khi sửa mật mã.

## Input

- Code ký số đã chạy ở mức chương trình thử gọi thẳng `PdfSignerExternal` với chứng thư tự ký ([../nghiep-vu/10-lo-ky.md](../nghiep-vu/10-lo-ky.md)).
- Kho PDF thật trên MinIO `datn/pdf` (6.254 file, 17,28 GB, bản đồ A0 chiếm khoảng một nửa dung lượng): lấy mẫu từ đó.
- Chưa có project test; `Dockerfile` của `sh.be.api` dùng `aspnet:9.0` trơn; TSA và CA ghim đang là hằng.

## Steps

1. **Font Times New Roman trong container** (2 giờ, R1, Q8). Thêm thư mục `sh.be.api/Fonts/` chứa `times.ttf`, `timesbd.ttf`, `timesi.ttf`,
   `timesbi.ttf` chép từ `C:\Windows\Fonts`; thêm vào `sh.be/.gitignore` (bản quyền font, không đẩy lên repo). `Dockerfile`: tầng `final` thêm
   `COPY Fonts/ /usr/share/fonts/truetype/times/` (chạy với `USER root` rồi trả `$APP_UID`, thêm `fc-cache` nếu image có) để
   `AppearanceFontResolver` tìm thấy mà không đổi mã. Thiếu thư mục `Fonts/` khi build → build vẫn qua nhưng khởi động ghi cảnh báo
   `Font Times New Roman không có` và màn chẩn đoán KS-15 báo đỏ; lỗi file `635` nêu tên font thiếu.
   Tự kiểm: build image, chạy container, ký thử 1 file mẫu TT05, `pdffonts` / pyHanko thấy font `TimesNewRoman` được nhúng.
2. **Cấu hình thay hằng** (3 giờ, R11, Q6). Mục `DigitalSignature` trong `appsettings.json`: `Tsa:Url`, `Trust:Cas[] { file, sha256, role }`,
   `Files:MaxMegabytes`, `Files:InflightMegabytes` (xem bước 3). `Revocation:*` và `Trust:AllowedPolicies` / `EnforcePolicies` **thêm ở KS-01 cùng mã dùng chúng**
   (khai trước thì thành cấu hình chết). `TimestampConst.DEFAULT_URL` và `CertificateConst.DEFAULT_CAS` là giá trị mặc định khi thiếu cấu hình; thêm CA mới là thêm
   cấu hình + file `.crt`, không sửa mã. Không đổi schema DB.
3. **Trần cỡ file và ngân sách bộ nhớ** (4 giờ + tối đa 8 giờ, R2). Đo trước: `Prepare` trên PDF 10 / 50 / 100 / 200 MB, ghi RAM đỉnh vào tài liệu 10.
   Sau đó: (a) `Files:MaxMegabytes` mặc định theo số đo; file quá cỡ khi tải lên **không còn bị bỏ lặng**, trả số file bị bỏ kèm lý do trong
   kết quả `AddFiles`; (b) thay "chạy trước 16 file" bằng **ngân sách byte** (`SemaphoreSlim` theo cỡ file × hệ số đo được) để lô nhiều file nhỏ vẫn
   chạy song song còn file lớn thì tự xếp hàng. Chỉ viết lại `PdfRevisionReader` khỏi chuỗi Latin1 (băm trực tiếp trên `byte[]`) **nếu số đo xấu**.
4. **Bộ test mật mã** (8 giờ, R3). `sh.be.tests` (xUnit, tham chiếu `sh.be.infrastructure.external`): `CmsBuilder` (attribute, thứ tự DER), `PdfPreparer`
   (ByteRange, `/Prev`, xref bảng và xref stream), `CertificateValidatorExternal` (chuỗi về CA ghim, chứng thư tự ký bị loại). Mỗi bước KY / KT về sau thêm
   ca vào đây trước khi sửa. Không chạm mạng; TSA và OCSP dùng bản ghi sẵn.
5. **Kiểm trên PDF thật** (6 giờ, R3). Lấy ~200 PDF từ `datn/pdf`: đủ loại (xref bảng và xref stream, trang xoay, A0, có `/AcroForm` gián tiếp, đã có
   chữ ký, mã hoá, hỏng nhẹ). Công cụ console `tools/ky-so-corpus` chạy `Prepare` + ký bằng chứng thư thử rồi kiểm bằng pyHanko (`pip install pyhanko`)
   và `qpdf --check`. Ghi bảng pass / fail theo loại vào tài liệu 10; sửa mọi loại phổ biến (`/Rotate`, `CropBox`, MediaBox kế thừa nhiều cấp, AcroForm
   gián tiếp, `/Kids` gián tiếp). Loại hiếm (mã hoá, hỏng) chỉ cần báo mã `625` / `626` rõ ràng.
6. **Số đo đồng hồ OCSP** (1 giờ, R4). Chép bảng số đo ở tài liệu 07 vào [../nghiep-vu/10-lo-ky.md](../nghiep-vu/10-lo-ky.md) mục Giới hạn đã biết;
   hằng `OCSP_CLOCK_SKEW_MINUTES` đọc từ cấu hình bước 2.
7. `dotnet build sh.be/sh.be.api/sh.be.api.sln` sạch, `dotnet test` xanh; `has-pending-model-changes` = "No changes".

## Kết quả thi công (02/12)

- Font, `DigitalSignatureSettings`, `SkippedFiles`, `ByteBudget`, `sh.be.tests` (34 test xanh), `tools/ky-so-corpus` + `kiem-pyhanko.py` đã có; số đo và bảng pass ở [../nghiep-vu/10-lo-ky.md](../nghiep-vu/10-lo-ky.md).
- 195 PDF thật chạy qua `Prepare` + ký + TSA thật: 193 đạt, 2 lỗi `625` (`/AcroForm` gián tiếp, không phải tài liệu lưu trữ; chưa sửa vì chỉ 1%). pyHanko: 188 / 188 file ≤ 10 MB đạt.
- Cấp phát bộ nhớ mỗi file giảm từ 11 xuống 6 lần cỡ file nhờ so khớp byte; không phải viết lại `PdfRevisionReader`. Trang xoay (1 file) ký qua được nhưng `/Rotate` chưa được xử lý nên vị trí chữ ký chưa đúng, sửa ở KY-05.
- Container đã đo 04/12: image build được (ngữ cảnh `sh.be/`), `ky-so-corpus` chạy trong image ký 1 PDF mẫu và nhúng `Times New Roman`; thiếu Times New Roman (kể cả khi có font Liberation Serif) thì lỗi `635` nêu tên font. API trong container với DB thật đã kiểm 04/12 (kết quả ở [../architecture/09-chu-ky-so.md](../architecture/09-chu-ky-so.md)). Chưa làm: lấy mẫu từ MinIO `datn/pdf` (dùng PDF có sẵn trên máy để khỏi tải thêm dung lượng).

## Expected output

- Container ký được 1 file mẫu TT05, font Times New Roman nhúng; không có font thì lỗi nói rõ tên font.
- Bảng tỉ lệ pass trên ~200 PDF thật; số liệu RAM theo cỡ file và trần cỡ file có căn cứ.
- Thêm CA / đổi TSA chỉ cần cấu hình.

## Điểm cần chú ý

- Font Windows có bản quyền: không đưa vào git, không đưa vào image công khai; ai build image phải có thư mục `Fonts/` hợp lệ.
- Corpus chứa dữ liệu thật của dự án: giữ ở thư mục tạm ngoài repo, xoá sau khi chạy; chỉ ghi số liệu tổng hợp vào tài liệu.
- Bước 5 có thể làm lộ nhiều loại PDF cần sửa `PdfPreparer`; nếu quá 8 giờ thì tách thành task riêng, đừng nén vào Phần 1.

> **Tiếp:** [ky-so-thi-cong-1-may-chu.plan.md](ky-so-thi-cong-1-may-chu.plan.md) — sửa phần mật mã ở máy chủ.
