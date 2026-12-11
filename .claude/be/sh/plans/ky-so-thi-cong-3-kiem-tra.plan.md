# Plan thi công ký số, phần 3: bộ kiểm 5 điều kiện và hồ sơ bằng chứng

> **Phần 3/4** · trước: [ky-so-thi-cong-2-plugin.plan.md](ky-so-thi-cong-2-plugin.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **sửa lại 02/12, đã duyệt 02/12** (bản 28/11 đã duyệt); KT-01 (KS-02) và KT-02 (đổi schema, migration `Add_Signing_Evidence`) đã thi công 02/12, NV-02 (BE + FE) đã dựng 02/12, 04/12 gọi thử API với file ký thật và bấm tab Kiểm tra file trên Edge; tab Chẩn đoán chưa bấm. Căn cứ 5 điều kiện: NĐ 68/2024 Điều 30–32 (đã đọc nguyên văn 02/12, xem
> [../ky-so/01-phap-ly-va-chuan.md](../ky-so/01-phap-ly-va-chuan.md)); cách kiểm tay: [../ky-so/02-kiem-chung.md](../ky-so/02-kiem-chung.md); rà soát: [../ky-so/07-ra-soat-truoc-thi-cong.md](../ky-so/07-ra-soat-truoc-thi-cong.md) (R4, R10).

## Input

- `PdfSignatureReader` hiện chỉ đọc **chữ ký cuối** và `CoversWholeFile` so với hết file: file đã nối DSS thì cờ này **sai** (DSS nằm sau ByteRange). Cần đọc theo từng bản nối.
- `SignedCms.CheckSignature`, CA ghim lấy từ cấu hình (Phần 0), `IRevocationExternal` (Phần 1 bước 4). Hiện `EnsureValid` chỉ kiểm chữ ký và giải mã được token TSA (K3).
- Phần 0 có `sh.be.tests` và bộ PDF thật để dùng làm ca kiểm thử.

## Steps

1. **KT-01 bộ kiểm dùng chung** (10 giờ). Viết lại `PdfSignatureReader` thành `ReadAll(byte[])`: liệt kê **mọi** chữ ký theo vị trí (`ByteRange`, `/Contents`), kèm cuối bản nối của
   từng chữ ký; không chép `SignedContent` ra mảng mới (băm trực tiếp theo ByteRange, tránh nhân đôi RAM). `ISignatureValidatorExternal.Validate(Stream pdf, bool online)` trả
   `SignatureReportDto` cho từng chữ ký:

   | Điều kiện | Kiểm | Kết quả |
   |---|---|---|
   | 1 Toàn vẹn | ByteRange hợp lệ, `messageDigest` = SHA-256 hai đoạn; phần sau chữ ký chỉ được là DSS / DocTimeStamp | intact / bị sửa sau ký |
   | 2 Người ký | `CheckSignature(verifySignatureOnly: true)`, `signingCertificateV2` khớp chứng thư; KeyUsage (không đòi EKU); policy nằm trong `Trust:AllowedPolicies`; `keyBits` (cảnh báo nếu RSA < 3072) | tên, cơ quan, serial, nhà cấp |
   | 3 Thời điểm | Token TSA: chữ ký TSA, imprint = SHA-256 giá trị chữ ký, chuỗi TSA về Root ghim | giờ TSA (`+07:00`) |
   | 4 Hiệu lực lúc ký (NĐ 68 Điều 31) | **Mỗi** chứng thư trong chuỗi (người ký, CA trung gian) còn hạn tại giờ TSA; OCSP / CRL trong DSS phủ giờ TSA (cho phép lệch `ClockSkewMinutes`); `online` thì hỏi OCSP khi DSS thiếu | good / revoked / không xác định |
   | 5 Chuỗi tin cậy (Điều 32) | Dựng chuỗi tới Root ghim (cấu hình) tại giờ TSA; Root khớp bản công bố | trusted / không |

   Thêm `padesLevel` (B-B / B-T / B-LT / B-LTA theo những gì có) và `signingTimeAttributePresent`. Kết luận chung **Hợp lệ** chỉ khi đủ 5; thiếu dữ liệu điều kiện 4 →
   **Chưa xác định**, không gộp vào Hợp lệ. **Chỉ khi chuỗi đã về Root ghim mới được gọi mạng**, và chỉ tới host trong `Revocation:AllowedHosts` (R10); chứng thư lạ thì điều kiện 4 là
   "không xác định", không hỏi OCSP. Thay `EnsureValid` trong `PdfSignerExternal.Complete` bằng `Validate(online: false)` trên bản đã có DSS; không Hợp lệ → file `FAILED`.
   Kiểm thử (vào `sh.be.tests`): 2 file thật ký 13/10 (ra B-T, Hợp lệ khi `online`), 1 file mới có DSS (B-LT), sửa 1 byte, cắt bản nối, có signing-time, tự ký bằng chứng thư test (điều kiện 5 trượt),
   chứng thư giả URL OCSP trỏ host lạ (không bị gọi).
2. **KT-02 đổi schema** (4 giờ), migration chung với `Template.Kind` (Phần 1). Runner ghi khi file `DONE`; mở phiên ghi phần lô.
3. **NV-02 màn Kiểm tra chữ ký số, BE** (3 giờ). `POST api/digital-signature/verify` multipart 1 file PDF ≤ `Files:MaxMegabytes`, **đọc từ luồng, không lưu file, không ghi DB**; chỉ Admin / SuperAdmin
   (key mới `Function.DigitalSignature.Verify`, Q4); trả `SignatureReportDto[]` + SHA-256 file, gọi `online: true`. Phần FE (3 giờ) ở [Phần 4](ky-so-thi-cong-4-fe-va-thu.plan.md).
4. `dotnet build` sạch, `dotnet test` xanh, `has-pending-model-changes` = "No changes" sau migration đã duyệt.

## Đổi schema (KT-02)

| Bảng | Cột | Kiểu | Ghi khi |
|---|---|---|---|
| `SigningBatch` | `CertificateSerialNumber` | nvarchar(64) null | mở phiên |
| `SigningBatch` | `CertificateSubject` | nvarchar(500) null | mở phiên |
| `SigningBatch` | `CertificateIssuer` | nvarchar(500) null | mở phiên |
| `SigningBatchFile` | `SourceSha256` | char(64) null | tải lên / chép từ dự án |
| `SigningBatchFile` | `SignedSha256` | char(64) null | file `DONE`, tính trên **bản cuối đã có DSS** |
| `SigningBatchFile` | `OcspProducedAt` | datetime2 null | file `DONE` (OCSP nhúng trong DSS) |
| `SigningBatchFile` | `PadesLevel` | nvarchar(10) null | file `DONE` (`B-LT` mong đợi, `B-T` khi OCSP cuối lỗi) |
| `Template` | `Kind` | int not null default 2 | Phần 1 bước 6 |

Giữ cột cũ `SignedAt`, `TimestampedAt`, `IsSignatureValid`, `SignatureValidationMessage` (kết luận bộ kiểm). Người thao tác = `SigningBatch.CreatedBy`. Chứng thư lưu theo lô vì một lô một chứng thư.

## Expected output

- Một hàm kiểm duy nhất, dùng ở 3 chỗ: tự kiểm sau ký, màn Kiểm tra chữ ký số, kho KHO-14 (sau này).
- Hồ sơ bằng chứng một file đọc từ DB: "file X, băm trước / sau, ký bởi <subject> serial <s>, giờ TSA t, OCSP lúc o, mức B-LT" mà không mở PDF.
- Mọi ca kiểm thử ra đúng kết luận; báo cáo đồ án dùng bảng này làm bằng chứng "đã ký số chứng minh được".

## Điểm cần chú ý

- Bộ kiểm không thay Adobe / pyHanko ở phần chứng minh trong báo cáo: vẫn kiểm chéo bằng 2 công cụ độc lập ở KS-07.
- `char(64)` viết HOA như Task 65. File cũ ký trước khi có cột: để null, không chạy bù.
- Mức PAdES `B-LT` mà OCSP lệch đồng hồ responder: so thời điểm theo `ClockSkewMinutes`, đừng so chặt `thisUpdate` với giờ TSA.
- Màn Kiểm tra nhận file do người dùng tải lên: coi như dữ liệu không tin cậy (PDF có thể cố tình sai cấu trúc); mọi lỗi đọc trả báo cáo "không đọc được", không ném 500.

> **Tiếp:** [ky-so-thi-cong-4-fe-va-thu.plan.md](ky-so-thi-cong-4-fe-va-thu.plan.md) — FE, chạy thử token thật, đợt 2.
