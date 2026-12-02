# Plan thi công ký số, phần 3: bộ kiểm 5 điều kiện và hồ sơ bằng chứng

> **Phần 3/4** · trước: [ky-so-thi-cong-2-ve-ky.plan.md](ky-so-thi-cong-2-ve-ky.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **đã duyệt 28/11**, chưa code. Căn cứ 5 điều kiện: NĐ 68/2024 Điều 30 (mới có bản tóm tắt, xem
> [../ky-so/01-phap-ly-va-chuan.md](../ky-so/01-phap-ly-va-chuan.md)); cách kiểm tay: [../ky-so/02-kiem-chung.md](../ky-so/02-kiem-chung.md).

## Input

- `PdfSignatureReader` (đọc chữ ký cuối, `CoversWholeFile`), `SignedCms.CheckSignature`, 5 CA ghim, `IRevocationExternal`
  (Phần 1 bước 3). Hiện `EnsureValid` chỉ kiểm chữ ký + giải mã được token TSA (K3).

## Steps

1. **KT-01 bộ kiểm dùng chung** (8 giờ). `ISignatureValidatorExternal.Validate(byte[] pdf, bool online)` trả
   `SignatureReportDto` cho **từng** chữ ký trong file:

   | Điều kiện | Kiểm | Kết quả |
   |---|---|---|
   | 1 Toàn vẹn | ByteRange hợp lệ, `messageDigest` = SHA-256 hai đoạn; có bản nối sau chữ ký thì chỉ cho DSS / DocTimeStamp | intact / bị sửa sau ký |
   | 2 Người ký | `SignedCms.CheckSignature(verifySignatureOnly: true)`, `signingCertificateV2` khớp chứng thư; KeyUsage | tên, serial, nhà cấp |
   | 3 Thời điểm | Token TSA: chữ ký TSA, imprint = SHA-256 giá trị chữ ký, chuỗi TSA về Root ghim | giờ TSA (`+07:00`) |
   | 4 Hiệu lực lúc ký | Chứng thư còn hạn tại giờ TSA; OCSP trong DSS phủ giờ TSA (`online` = true thì hỏi OCSP khi DSS thiếu) | good / revoked / không xác định |
   | 5 Chuỗi tin cậy | Dựng chuỗi tới Root G1 / G2 ghim tại giờ TSA | trusted / không |

   Thêm: `padesLevel` (B-B / B-T / B-LT / B-LTA theo những gì có), `signingTimeAttributePresent` (cảnh báo P3 cho file cũ).
   Kết luận chung: **Hợp lệ** chỉ khi đủ 5; thiếu điều kiện 4 vì không có dữ liệu → **Chưa xác định**, không gộp vào Hợp lệ.
   Thay `EnsureValid` trong `PdfSignerExternal.Complete` bằng `Validate(online: false)` trên bản đã có DSS; không Hợp lệ → file `FAILED`.
   Kiểm thử: 2 file thật đã ký 13/10 (ra B-T, Hợp lệ khi `online`), file bị sửa 1 byte, file cắt bản nối, file có
   signing-time, file tự ký bằng chứng thư test (điều kiện 5 trượt).
2. **KT-02 đổi schema** (4 giờ), migration chung với `Template.Kind` (Phần 1). Runner ghi khi file `DONE`; mở phiên ghi phần lô.
3. **NV-02 màn Kiểm tra chữ ký số, BE** (2 giờ). `POST api/digital-signature/verify` multipart 1 file PDF ≤ 100 MB,
   không lưu file, không ghi DB; chỉ Admin / SuperAdmin (key mới `Function.DigitalSignature.Verify`, Q4); trả `SignatureReportDto[]` + SHA-256 file. Gọi `online: true`.
   Phần FE (3 giờ) ở [Phần 4](ky-so-thi-cong-4-fe-va-thu.plan.md).

## Đổi schema (KT-02)

| Bảng | Cột | Kiểu | Ghi khi |
|---|---|---|---|
| `SigningBatch` | `CertificateSerialNumber` | nvarchar(64) null | mở phiên |
| `SigningBatch` | `CertificateSubject` | nvarchar(500) null | mở phiên |
| `SigningBatch` | `CertificateIssuer` | nvarchar(500) null | mở phiên |
| `SigningBatchFile` | `SourceSha256` | char(64) null | tải lên / chép từ dự án |
| `SigningBatchFile` | `SignedSha256` | char(64) null | file `DONE` |
| `SigningBatchFile` | `OcspProducedAt` | datetime2 null | file `DONE` (OCSP nhúng trong DSS của file) |
| `SigningBatchFile` | `PadesLevel` | nvarchar(10) null | file `DONE` (`B-LT` mong đợi) |
| `Template` | `Kind` | int not null default 2 | Phần 1 bước 5 |

Giữ cột cũ `SignedAt`, `TimestampedAt`, `IsSignatureValid`, `SignatureValidationMessage` (lưu kết luận bộ kiểm).
Người thao tác = `SigningBatch.CreatedBy`, không thêm cột. Chứng thư lưu theo lô vì một lô một chứng thư.

## Expected output

- Một hàm kiểm duy nhất, dùng ở 3 chỗ: tự kiểm sau ký, màn Kiểm tra chữ ký số, kho KHO-14 (sau này).
- Hồ sơ bằng chứng của một file: đọc DB đủ để in "file X, băm trước / sau, ký bởi <subject> serial <s>, giờ TSA t,
  OCSP lúc o, mức B-LT" mà không mở PDF.
- 6 file kiểm thử ra đúng kết luận; báo cáo đồ án dùng bảng này làm bằng chứng "đã ký số chứng minh được".

## Điểm cần chú ý

- Bộ kiểm không thay Adobe / pyHanko ở phần chứng minh trong báo cáo: vẫn kiểm chéo bằng 2 công cụ độc lập ở KS-07.
- `char(64)` cho băm: hằng độ dài, so sánh nhanh. Viết HOA như Task 65 để đồng nhất.
- File cũ đã ký trước khi có cột: cột để null, không chạy bù.

> **Tiếp:** [ky-so-thi-cong-4-fe-va-thu.plan.md](ky-so-thi-cong-4-fe-va-thu.plan.md): FE, chạy thử token thật, đợt 2.
