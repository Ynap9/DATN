# Plan thi công ký số, phần 1: máy chủ ký đúng chuẩn

> **Phần 1/4** · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **đã duyệt 28/11**, chưa code. Lỗi gốc ở [../ky-so/03-review-loi.md](../ky-so/03-review-loi.md) (P1, P2, P3, P4, K2, K4, K6).

## Input

- `CmsBuilder`, `PdfSignerExternal`, `PdfPreparer` (bản nối có xref riêng), `CertificateValidatorExternal` (5 CA ghim),
  `TimestampExternal`, `SigningRunner` 3 chặng: đều đã chạy, OpenSSL xác nhận chữ ký.
- Bộ kiểm Phần 3 bước 1 làm song song để đo từng bước (pyHanko `Downloads\Cường\ky-so\kiem-chu-ky.py` dùng tạm).

## Steps

1. **KY-01 bỏ signing-time** (0,5 giờ). `CmsBuilder.BuildSignedAttributes` bỏ thuộc tính `OID_SIGNING_TIME`, bỏ tham số
   `signedAtUtc`. Giờ ký chỉ nằm ở `/M` của từ điển chữ ký và token TSA. Tự kiểm: pyHanko báo intact + valid, không còn
   cảnh báo signing-time.
2. **KY-03 chuỗi CA ghim** (1 giờ). `PdfSignerExternal.BuildChain` không dựng từ kho máy chủ nữa. Thêm
   `ICertificateValidatorExternal.BuildTrustedChain(cert, timeUtc)` trả chuỗi dựng bằng CA ghim (người ký → CA trung
   gian → Root), không có Root trong CMS. `CreateContext` nhận chuỗi này.
3. **KY-02 kiểm chứng thư trước khi ký, fail-closed** (4 giờ). `IRevocationExternal` (mới, `DigitalSignature`, dựng bằng BouncyCastle `OcspReqGenerator` / `BasicOcspResp`):
   `CheckAsync(cert, issuer)` gửi OCSP tới URL trong AIA của chứng thư (Ban Cơ yếu: `http://ocsp.ca.gov.vn`), kiểm
   chữ ký phản hồi, `nonce`, `thisUpdate` / `nextUpdate`, trạng thái. `SigningBatchService.OpenSession` gọi sau
   `LoadTrusted`, thêm kiểm KeyUsage có `digitalSignature` hoặc `nonRepudiation`.
   - `good` → lưu phản hồi DER vào phiên trong RAM (`ISigningQueueExternal`).
   - `revoked` → mã lỗi mới `636`; không gọi được / `unknown` → `637`. Không có chế độ bỏ qua.
   - Runner lấy lại OCSP khi `nextUpdate` sắp tới (còn < 10 phút). Lấy lại lỗi → lô `PAUSED` lý do OCSP (khuôn cầu dao TSA).
4. **KY-04 nối bản DSS ⇒ PAdES-B-LT** (8 giờ). Sau `Complete`, `PdfPreparer.AppendDss(signedPdf, dss)` nối thêm 1 bản:
   Catalog thêm `/DSS << /Certs [...] /OCSPs [...] /CRLs [...] >>`, stream của từng chứng thư / phản hồi.
   Nội dung DSS gom một lần mỗi lô: chuỗi người ký, OCSP người ký, chuỗi + OCSP của chứng thư TSA (lấy từ token TSA).
   Không có `/VRI` (ETSI cho phép bỏ). CRL: chỉ khi OCSP không có; URL http trả 404 nên đi https, theo chuyển hướng.
   `Complete` giữ `EnsureValid` hiện tại, sau đó bộ kiểm Phần 3 chạy trên bản đã có DSS.
5. **KY-05 hai kiểu mẫu** (5 giờ). Đổi schema: `Template.Kind` int (1 = Tài liệu lưu trữ TT05, 2 = Văn bản thường),
   mặc định 2 cho mẫu cũ. Kiểu 1 khoá cứng ở domain: chỉ khối chữ ký số (`Kind` vị trí 0), chữ đen `#000000`,
   Times New Roman 10, chữ thường, ở trang 1 góc trên phải; không ảnh dấu / chữ ký tay (gửi lên → lỗi `638`).
   Dòng hiển thị: tên người ký + thời gian ISO 8601 `+07:00` (định dạng `APPEARANCE_TIME_FORMAT` đã có).
   `PdfPreparer` bỏ `Math.Clamp` trang: trang mẫu > số trang file → file `FAILED` lý do "Mẫu đặt ở trang X, file có Y trang" (K6).
6. **KY-07 giữ PDF/A-2b** (2 giờ). Font hiển thị nhúng (Times New Roman trong `AppearanceFontResolver`), annotation
   chữ ký có `/F 4` (cờ in), không làm mất `OutputIntent` / XMP. Đo bằng veraPDF ở KS-07 trên file PDF/A-2b nguồn.
7. `dotnet build sh.be/sh.be.api/sh.be.api.sln` sạch; `has-pending-model-changes` chỉ còn thay đổi đã duyệt
   (`Template.Kind` + cột Phần 3, gom 1 migration `DigitalSignature/Add_Signing_Evidence`).

## Expected output

- File ký ra: pyHanko `--validation-context` với CA ghim, chế độ LTV báo **valid, trusted, intact, có revocation info
  nhúng**, không cần mạng; Adobe Reader báo "LTV enabled".
- Chứng thư bị thu hồi / OCSP không trả lời: mở phiên bị chặn, không file nào được ký.
- Mẫu TT05 sai trang: file báo lỗi rõ, không lặng lẽ dời sang trang cuối.

## Điểm cần chú ý

- Bỏ signing-time đổi chuỗi byte đem ký: plugin không cần biết (vẫn ký SET OF), nhưng lọc PL-04 phải chấp nhận SET OF
  3 thuộc tính.
- Thời điểm OCSP: phản hồi lấy lúc mở phiên có `producedAt` **trước** giờ TSA. pyHanko từng báo "OCSP response is too
  recent" ở chế độ trực tuyến. Phải thử ở KS-07 cả hai cách: OCSP lúc mở phiên, và OCSP lấy lại **sau** TSA của file
  đầu tiên (rồi dùng cho cả lô tới `nextUpdate`). Cách nào Adobe + pyHanko cùng đạt thì chốt, ghi vào tài liệu 10.
- Placeholder 32 KB đủ cho CMS (chuỗi ~4,5 KB + token TSA ~5 KB). DSS nằm ở bản nối sau, không tính vào placeholder.
- `/SigFlags 3` (append only) vẫn cho phép bản nối DSS; không thêm `/Perms` / DocMDP.
- `Template.Kind` là đổi schema, đã duyệt 28/11 (Q3).

> **Tiếp:** [ky-so-thi-cong-2-ve-ky.plan.md](ky-so-thi-cong-2-ve-ky.plan.md): plugin và vé ký.
