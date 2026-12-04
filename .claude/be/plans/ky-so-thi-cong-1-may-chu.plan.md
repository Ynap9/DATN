# Plan thi công ký số, phần 1: máy chủ ký đúng chuẩn

> **Phần 1/4** · trước: [ky-so-thi-cong-0-nen.plan.md](ky-so-thi-cong-0-nen.plan.md) · mục lục: [ky-so-thi-cong.plan.md](ky-so-thi-cong.plan.md)
>
> Trạng thái: **sửa lại 02/12 sau rà soát, đã duyệt 02/12; bước 1–4 và 8 (KY-01, KY-03, KY-08, KY-02, SV-01) đã thi công 02/12 (KS-01), bước 5–7 (KY-04, KY-05, KY-07) đã thi công 02/12 (đợt B)** (bản 28/11 đã duyệt, chưa code). Lỗi gốc: [../ky-so/03-review-loi.md](../ky-so/03-review-loi.md)
> (P1–P4, K2, K4, K6) và [../ky-so/07-ra-soat-truoc-thi-cong.md](../ky-so/07-ra-soat-truoc-thi-cong.md) (R4, R5, R8, R12, R14, R16, R17). Căn cứ pháp lý đã đối chiếu: [../ky-so/01-phap-ly-va-chuan.md](../ky-so/01-phap-ly-va-chuan.md).

## Input

- `CmsBuilder`, `PdfSignerExternal`, `PdfPreparer`, `CertificateValidatorExternal`, `TimestampExternal`, `SigningRunner` 3 chặng: đã chạy, OpenSSL xác nhận chữ ký.
- Phần 0 xong: cấu hình `DigitalSignature:*`, font, trần file, `sh.be.tests`. Bộ kiểm Phần 3 bước 1 làm song song để đo từng bước.
- Số đo 02/12: OCSP mới mỗi lần gọi nhưng đồng hồ responder nhanh 87–153 giây; TSA 17–20 ms (tài liệu 07).

## Steps

1. **KY-01 bỏ signing-time** (0,5 giờ). `CmsBuilder.BuildSignedAttributes` bỏ `OID_SIGNING_TIME` và tham số `signedAtUtc`; giờ ký chỉ ở `/M` và token TSA.
2. **KY-03 chuỗi CA ghim** (2 giờ). `ICertificateValidatorExternal.BuildTrustedChain(cert, timeUtc)` trả người ký → CA trung gian (không kèm Root), dựng từ danh sách
   ghim trong **cấu hình** (Phần 0 bước 2), không dùng kho chứng thư máy chủ. `CreateContext` nhận chuỗi này.
3. **KY-08 kiểm chữ ký thô khi nhận** (1 giờ, R5). `SubmitSignatures` kiểm ngay `RSA.VerifyData(signedAttributes, chữ ký, SHA256, Pkcs1)` bằng khoá công khai của chứng
   thư phiên; sai → `632` cho đúng file, **không gọi TSA**. Khoá không phải RSA bị chặn từ `OpenSession` (mã `641`, khớp PL-05).
4. **KY-02 kiểm chứng thư trước khi ký, fail-closed** (6 giờ). `IRevocationExternal` (BouncyCastle, thêm vào `infrastructure.external` — Q2): `CheckAsync(cert, issuer)`
   gửi OCSP có nonce tới URL trong AIA, **chỉ khi host nằm trong `Revocation:AllowedHosts`**, kiểm chữ ký responder (chuỗi về CA ghim, EKU OCSP Signing), nonce, trạng thái,
   `thisUpdate` / `nextUpdate` **với dung sai `ClockSkewMinutes` (5 phút; riêng `thisUpdate` đi trước giờ thật dùng `FutureToleranceMinutes` 15 phút)**: responder chạy nhanh tới ~2,5 phút nên so chặt với giờ máy chủ sẽ chặn ngẫu nhiên.
   `OpenSession` gọi sau `LoadTrusted`; KeyUsage phải có `digitalSignature` hoặc `nonRepudiation`, **không đòi EKU** (chứng thư Ban Cơ yếu không có Document Signing).
   Theo NĐ 68 Điều 31, 32: kiểm trạng thái **cả chứng thư người ký lẫn CA trung gian** (không chỉ chứng thư lá), và **phạm vi sử dụng**: `certificatePolicies` của chứng thư phải nằm trong
   `Trust:AllowedPolicies` (mặc định `2.16.704.1.1.1.1.1`), sai → `642`; vì chưa có CP / CPS nên bước này **chạy ở chế độ cảnh báo** (ghi nhật ký, không chặn) cho tới khi KS-07 thử đủ chứng thư cá nhân và cơ quan, rồi mới bật chặn bằng cấu hình `Trust:EnforcePolicies`. Khoá RSA dưới 3072 bit chỉ **cảnh báo** (QCVN 16 mục 2.3), không chặn.
   `revoked` → `636`; không gọi được / `unknown` → `637`. Không có chế độ bỏ qua. OCSP ở bước này chỉ là cổng chặn; bản nhúng DSS lấy lại ở bước 5.
5. **KY-04 nối bản DSS ⇒ PAdES-B-LT** (10 giờ). Sau `Complete`, `PdfPreparer.AppendDss` nối 1 bản `/DSS << /Certs /OCSPs /CRLs >>` (không `/VRI`).
   **OCSP nhúng lấy sau token TSA của file**: `SigningEvidenceExternal` đệm OCSP theo chứng thư (nonce, lấy thật), dùng chung mọi lô; file `Finish` xong TSA thì dùng bản đệm nếu
   nó được **yêu cầu** sau lúc file nhận token (đồng hồ máy chủ so với đồng hồ máy chủ, không so `genTime` TSA để khỏi phụ thuộc lệch đồng hồ), không thì hỏi lại; các file hoàn tất cùng lúc chờ chung một lần hỏi, nên số lần gọi OCSP của
   lô nhỏ so với số file. Nội dung DSS theo QCVN 16 mục 2.1.2 (ba tầng): chuỗi người ký + OCSP người ký; CA trung gian + OCSP của nó (đã kiểm: trả lời được) **và CRL của Root** `rootcag2.crl` (đã kiểm: tải được, 879 byte, host `ca.gov.vn` trong danh sách cho phép);
   chuỗi + OCSP của chứng thư TSA. CRL của CA phục vụ (`cpcag2.crl`) không dùng vì trả 404. Revocation cho chính Root: chưa có nguồn công bố; không hỏi được Ban Cơ yếu nên chỉ nhúng CRL Root đã tải được và ghi giới hạn này vào tài liệu 10 và báo cáo. Lấy OCSP lỗi sau khi đã ký → file vẫn `DONE` mức B-T kèm cờ `PadesLevel = B-T` và cảnh báo, ký tiếp không tự sửa (xem Điểm cần chú ý).
6. **KY-05 hai kiểu mẫu** (7 giờ, Q5, R12). `Template.Kind` int (1 = Tài liệu lưu trữ TT05, 2 = Văn bản thường, mặc định 2). Kiểu 1 khoá ở domain khối chữ ký số: chữ
   đen `#000000`, Times New Roman 10, chữ thường, trang 1 góc trên phải. **Đã chốt 02/12 khi thi công: vẫn cho thêm ảnh dấu và chữ ký tay như soHoaSaoMai, không chặn** (bỏ mã `638` cũ; `638` nay là kiểu mẫu ngoài 1, 2). Dòng hiển thị: **tên cơ quan nếu có, không thì tên
   người** (cơ quan = `OU` đầu tiên, rồi `O`, rồi `CN`) + thời gian ISO 8601 `yyyy-MM-ddTHH:mm:ss+07:00` (bỏ phần lẻ giây của `APPEARANCE_TIME_FORMAT`).
   `PdfPreparer`: tính vị trí theo `/Rotate` và `CropBox` để "góc trên bên phải" đúng theo mắt người; bỏ `Math.Clamp` số trang: mẫu đặt ở trang X mà file có Y trang →
   file `FAILED` "Mẫu đặt ở trang X, file có Y trang" (K6, mã `643`).
7. **KY-07 giữ PDF/A-2b** (2 giờ). Font nhúng (Times New Roman từ Phần 0), annotation `/F 4`, không làm mất `OutputIntent` / XMP; đo veraPDF ở KS-07.
8. **SV-01 một phiên một lúc** (2 giờ, R8). `OpenSession` từ chối nếu người dùng đã có lô khác `SIGNING` / `PAUSED` còn phiên sống: mã `640`
   "Đang ký lô khác, ký xong hoặc đóng phiên rồi mở lô này". Lý do: plugin chỉ giữ một phiên cho cả máy.
9. `dotnet build` sạch, `dotnet test` xanh; `has-pending-model-changes` chỉ còn thay đổi đã duyệt (`Template.Kind` + cột Phần 3, một migration `Add_Signing_Evidence`).

## Expected output

- pyHanko `--validation-context` với CA ghim ở chế độ LTV: **valid, trusted, intact, có revocation info nhúng**, không cần mạng; Adobe báo "LTV enabled".
- Chứng thư bị thu hồi / OCSP không trả lời / khoá không phải RSA: mở phiên bị chặn, không file nào được ký. Chữ ký thô sai: file lỗi trước khi gọi TSA.
- Mẫu TT05: dòng chữ đen Times New Roman 10 ở góc trên phải trang đầu cả với trang xoay; mẫu sai trang báo lỗi rõ.
- Chứng thư sai phạm vi sử dụng (`642`) hoặc CA trung gian bị thu hồi: mở phiên bị chặn như chứng thư người ký bị thu hồi.

## Điểm cần chú ý

- Bỏ signing-time đổi chuỗi byte đem ký: plugin không cần biết, nhưng lọc PL-04 phải chấp nhận SET OF 3 thuộc tính.
- Thứ tự OCSP so với TSA là chỗ dễ sai nhất: chọn theo thời điểm **tải về** chứ không theo `thisUpdate`, vì đồng hồ responder lệch. KS-07 phải kiểm hai công cụ độc lập
  (Adobe, pyHanko có / không `retroactive_revinfo`) và ghi cấu hình pyHanko đã dùng vào tài liệu 10.
- Placeholder 32 KB đủ cho CMS (chuỗi ~4,5 KB + token ~3,8 KB); DSS ở bản nối sau, không tính. `/SigFlags 3` vẫn cho nối DSS; không thêm `/Perms`.
- Ký lô dài: OCSP hiệu lực 3 giờ; lô 6.000 file token chậm có thể quá hạn giữa chừng. Cổng OCSP (bước 4) lấy lại khi `nextUpdate` còn dưới 10 phút; lấy lại lỗi → lô `PAUSED`.
- Bản `B-T` rơi lại (bước 5) là chủ ý: mất OCSP lúc cuối không được làm hỏng chữ ký đã có token TSA; màn chi tiết lô hiện cột mức PAdES để người dùng thấy.

> **Tiếp:** [ky-so-thi-cong-2-plugin.plan.md](ky-so-thi-cong-2-plugin.plan.md) — plugin Windows.
