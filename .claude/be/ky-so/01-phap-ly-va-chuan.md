# Pháp lý và chuẩn kỹ thuật của chữ ký số

> **Phần 1/7** · mục lục: [README.md](README.md)
>
> Cập nhật 2026-12-02: đối chiếu lại với nguyên văn trên mạng (không còn chỉ dựa bản tóm tắt). Mỗi mục ghi **mức đã đối chiếu**; chương báo cáo đồ án
> vẫn phải chép lại từ Công báo hoặc `vanban.chinhphu.vn`, vì các trang dưới đây là bản của bên thứ ba.

## Văn bản và mức đã đối chiếu

| Văn bản | Dùng cho | Mức đối chiếu 02/12 |
|---|---|---|
| Luật Giao dịch điện tử 20/2023/QH15 (hiệu lực 01/7/2024) | Giá trị pháp lý, điều kiện chữ ký số | Nguyên văn Điều 3, 8–13, 21–24, 31 tại `vcci.com.vn` (trang cắt ở Điều 40) |
| NĐ 68/2024/NĐ-CP (ký 25/6/2024, hiệu lực 15/8/2024) | Chữ ký số **chuyên dùng công vụ** do Ban Cơ yếu cấp | Nguyên văn Điều 1–34 tại `vcci.com.vn` (gồm Điều 2, 3, 8, 9, 10, 29–32) |
| NĐ 23/2025/NĐ-CP (hiệu lực 10/4/2025) | Chữ ký số **công cộng** (CA thương mại), dấu thời gian | Nguyên văn Điều 1–22 tại `hoatieu.vn`, `saovietlaw.com`; **Điều 24, 25, 26, 32, 33 chỉ có tóm tắt** |
| TT 76/2025/TT-BQP, QCVN 16:2025/BQP (hiệu lực 02/9/2025) | Xác thực tài liệu lưu trữ số ký bằng chứng thư công vụ | Toàn văn quy chuẩn tại `dulieuphapluat.vn` (trang ghi "đang cập nhật"); **chưa đối chiếu file gốc** `76-bqp.signed.pdf` ở `vanban.chinhphu.vn` (docid 214684) |
| Luật Lưu trữ 33/2024/QH15 | Tài liệu lưu trữ số | Chỉ qua tài liệu giới thiệu; **chưa đọc nguyên văn Điều 36** (PDF Công báo là ảnh nén) |
| TT05/2025/TT-BNV | Hình thức chữ ký trên tài liệu lưu trữ số hoá | Nguyên văn trong repo: `../dong-goi/tai-lieu/TT05-2025-TT-BNV.txt` |

Lưu ý: `thuvienphapluat.vn` trả 403 cho công cụ đọc tự động, `ca.gov.vn` ngắt kết nối với bản https. `ca.gov.vn/pki/pub/policies/CP` (http) trả 404, nên **chưa đọc được chính sách chứng thư (CP / CPS)** của Ban Cơ yếu.

## Luật Giao dịch điện tử 2023

- Điều 3: khoản 11 chữ ký điện tử; khoản 12 chữ ký số (khóa không đối xứng, bảo đảm xác thực, toàn vẹn, chống chối bỏ); khoản 15 dấu thời gian ("cho phép xác định thời gian thông điệp
  đó tồn tại ở một thời điểm cụ thể"). Ba loại chữ ký ở Điều 22 khoản 1: **chuyên dùng** (cơ quan, tổ chức tạo lập, dùng riêng), **số công cộng**, **số chuyên dùng công vụ**.
- Điều 22 khoản 2 (chữ ký điện tử chuyên dùng) gồm các điểm a–d; **khoản 3 (chữ ký số)** thêm: mọi thay đổi sau thời điểm ký đều có thể bị phát hiện (d), được bảo đảm bởi chứng
  thư chữ ký số (đ), yêu cầu về phương tiện tạo chữ ký (e; nội dung điểm e chưa đọc chi tiết). Một số trang tóm tắt ghi nhầm điểm đ vào khoản 2.
- Điều 23: chữ ký số có giá trị pháp lý tương đương chữ ký trên văn bản giấy (khoản 2); khi luật yêu cầu văn bản do **cơ quan, tổ chức xác nhận** thì ký bằng chữ ký số của cơ quan, tổ chức đó là đủ (khoản 3).
- Điều 24: dịch vụ chứng thực chữ ký số chuyên dùng công vụ do cơ yếu quản lý, gồm cấp dấu thời gian trong hoạt động công vụ.
- Điều 10 (toàn vẹn như bản gốc), Điều 13 khoản 1 (lưu trữ phải xác định được nguồn gốc, thời gian), Điều 31 khoản 3 (dấu thời gian là thời gian tổ chức cấp nhận được thông điệp): cơ sở cho hồ sơ bằng chứng (KT-02).
- Điều 21 khoản 2 đòi hệ thống lưu trữ, xử lý **chứng từ điện tử** đạt an toàn thông tin cấp độ 3; chưa xác định có áp dụng cho tài liệu số hoá hay không.

## NĐ 68/2024/NĐ-CP (chữ ký số chuyên dùng công vụ)

| Điều | Nội dung đã đọc | Hệ quả cho hệ thống |
|---|---|---|
| 2, 10 | Đối tượng: cơ quan, tổ chức nhà nước, tổ chức chính trị, đơn vị sự nghiệp công lập, cán bộ, công chức, viên chức, lực lượng vũ trang, cơ yếu. Cấp mới cần văn bản đề nghị của cơ quan quản lý trực tiếp. **Không có doanh nghiệp tư nhân hay nhà thầu** | Chứng thư Ban Cơ yếu là của **cơ quan có thẩm quyền**; công ty thi công không tự có. Người ký ở hệ thống là người của cơ quan đó |
| 3 | CRL, OCSP (kiểm tra "trạng thái hiện thời của chứng thư"); thiết bị lưu khóa gồm token, SIM PKI, HSM, ký số tập trung | Plugin chỉ hỗ trợ token (khoản 15) |
| 7 khoản 7 | Chứng thư có "các hạn chế về mục đích, phạm vi sử dụng" | Phải kiểm phạm vi sử dụng (KY-02, KT-01) |
| 8 | Khóa bí mật lưu trên thiết bị lưu khóa, chuyển cho thuê bao an toàn | Chặn khoá phần mềm (PL-05) |
| 9 | Chứng thư thuê bao cấp mới tối đa 5 năm, gia hạn thêm tối đa 3 năm; CA gốc 20 năm | Mẫu có hạn 2024-01-08 đến 2029-01-06 |
| 29 | Tạo chữ ký: (1) kiểm hiệu lực chứng thư (Điều 31); (2) kiểm đường dẫn chứng thực (Điều 32); (3) ký bằng khóa bí mật; (4) **gắn dấu thời gian khi pháp luật yêu cầu**, máy chủ do nhà cung cấp công bố; (5) hiển thị thông tin chữ ký | Kiểm **trước khi ký**, fail-closed (KY-02); dấu thời gian là bắt buộc vì TT05 và QCVN 16 yêu cầu |
| 30 | Chữ ký hợp lệ khi: toàn vẹn dữ liệu (kiểm bằng khóa công khai); thông tin chủ thể ký phù hợp chứng thư; **thời gian ký phù hợp với nội dung và quy trình kiểm tra**; chứng thư hiệu lực (Điều 31); đường dẫn chứng thực hợp lệ (Điều 32) | Năm điều kiện của bộ kiểm KT-01 |
| 31 | Chứng thư hiệu lực khi: còn thời hạn **tại thời điểm ký**; phù hợp phạm vi sử dụng và trách nhiệm pháp lý; còn hoạt động theo CRL hoặc OCSP do nhà cung cấp công bố **tại thời điểm ký** | OCSP phải gần thời điểm ký; không đủ nếu chỉ OCSP hôm nay |
| 32 | **Chứng thư người ký, chứng thư trung gian (nếu có) và chứng thư gốc** đều phải hiệu lực tại thời điểm ký (theo Điều 31); chứng thư gốc phải khớp gốc nhà cung cấp công bố | Kiểm trạng thái **cả CA trung gian**, không chỉ chứng thư lá; ghim Root theo công bố |

Nghị định này không định nghĩa "dấu thời gian" và "đường dẫn chứng thực" ở Điều 3; hai khái niệm lấy từ Luật GDĐT và Điều 32.

## NĐ 23/2025/NĐ-CP (đường mở rộng cho CA thương mại, Q6)

- Điều 1: **không áp dụng** cho chữ ký số chuyên dùng công vụ; nghĩa là chứng thư Ban Cơ yếu chỉ theo NĐ 68, chứng thư Viettel / VNPT / FPT / MISA theo NĐ 23.
- Điều 7: chứng thư chữ ký số công cộng tối đa 3 năm; chứng thư dịch vụ chứng thực công cộng tối đa 10 năm; chứng thư gốc quốc gia 25 năm.
- Điều 15 khoản 1: **người ký phải kiểm tra trạng thái chứng thư trước khi ký**; Điều 16 khoản 2: người nhận kiểm tra trạng thái chứng thư **tại thời điểm ký**.
- Điều 14 khoản 1: dùng chữ ký số đúng thẩm quyền của cơ quan và chức danh. Điều 18 khoản 3: nhà cung cấp cập nhật danh sách chứng thư thu hồi, truy cập 24/7.
- Dấu thời gian: tóm tắt (chưa đối chiếu nguyên văn) nói dấu thời gian phải do tổ chức dịch vụ tin cậy **được cấp phép** cấp (Điều 24, 32). Khi mở rộng CA phải dùng TSA của chính CA đó; chưa biết TSA Ban Cơ yếu có cho CA thương mại dùng không.

## QCVN 16:2025/BQP (đọc qua bản của bên thứ ba)

| Mục | Nội dung | Hệ quả |
|---|---|---|
| 1.1, 1.2 | Áp dụng cho tài liệu lưu trữ số **ký bằng chứng thư chữ ký số chuyên dùng công vụ** | Mô hình Ban Cơ yếu của đồ án đúng phạm vi quy chuẩn |
| 2.1.1 Bảng 1 | Khuôn dạng chữ ký: CAdES (ISO 14533-1:2022), XAdES (ISO 14533-2:2021), **PAdES (ISO 14533-3:2017)**. Không nêu tên các mức B-B / B-T / B-LT / B-LTA | Chọn "B-LT" là suy luận của đồ án từ 2.1.2, không phải chữ của quy chuẩn |
| 2.1.2 | Tại thời điểm đưa vào lưu trữ phải có: chứng thư người ký **và CRL / OCSP**; chứng thư trung gian **và CRL / OCSP**; chứng thư gốc **và CRL / OCSP**; dấu thời gian **hợp lệ trước thời điểm đưa vào lưu trữ**, địa chỉ máy chủ do nhà cung cấp công bố | DSS phải có cả ba tầng, kể cả gốc; TSA chỉ lấy từ địa chỉ do Ban Cơ yếu công bố |
| 2.2 Bảng 2 | Dữ liệu xác thực lâu dài: PoEAttributes (ISO 14533-4:2019) | Việc của kho (KHO), không thuộc plan này |
| 2.3 Bảng 3–6 | Khóa: RSA nlen **≥ 3072**, ECDSA ≥ 256; băm: SHA-256 trở lên; bảng ghi mốc **sử dụng đến 2027** | Chứng thư mẫu RSA 3072 đạt; sau 2027 phải theo dõi bản sửa quy chuẩn |
| 4.2 | Chứng nhận hợp quy, công bố hợp quy do các bên liên quan thực hiện | Chưa rõ áp dụng cho phần mềm này; ghi vào báo cáo như rủi ro pháp lý |

## TT05/2025/TT-BNV

- Điều 8.1.c (nguyên văn): chữ ký số của **cơ quan, tổ chức, cá nhân có thẩm quyền quản lý tài liệu lưu trữ gốc**; hiển thị gồm tên cơ quan, tổ chức, cá nhân và thời gian ký (ngày, tháng, năm;
  giờ, phút, giây; múi giờ Việt Nam theo ISO 8601), phông Times New Roman, chữ in thường, kiểu đứng, cỡ 10, màu đen, **không hiển thị hình ảnh dấu**.
- Điều 8.2.a: PDF/A hai lớp; thông tin chữ ký hiển thị ở **góc trên bên phải, trang đầu**. Điều 41: bản sao có xác thực (việc của kho). Mức PDF/A đã chốt: [../dong-goi/08-pdfa.md](../dong-goi/08-pdfa.md).

## Chuẩn kỹ thuật

| Chuẩn | Điểm dùng tới |
|---|---|
| ETSI EN 319 142-1 V1.1.1 (PAdES baseline) | `/SubFilter ETSI.CAdES.detached`; `/ByteRange` phủ cả file trừ `/Contents`; `/M` có mặt; Bảng 1: **không** có signing-time ở cả 4 mức |
| RFC 5652 (CMS), RFC 5035 (ESS signing-certificate-v2), RFC 3161 (TSA), RFC 6960 (OCSP) | Khối chữ ký trong `/Contents`; token đóng lên SHA-256 giá trị chữ ký |

Bốn mức chữ ký của ETSI: **B-B** cơ bản; **B-T** thêm dấu thời gian; **B-LT** thêm DSS (chứng thư, CRL, OCSP) để kiểm lại không cần mạng; **B-LTA** thêm document time-stamp
(`ETSI.RFC3161`) để kiểm sau khi thuật toán yếu đi. kssm hiện ở **B-T**. Đồ án chọn **B-LT khi ký, B-LTA khi nhập kho** vì đủ điều kiện 2.1.2 của QCVN 16 và đúng Điều 31, 32 NĐ 68.

## Hạ tầng Ban Cơ yếu (đo ngày 02/12/2026)

| Thành phần | Giá trị | Ghi chú |
|---|---|---|
| Root | RootCA chuyên dùng Chính phủ G1 / G2, RSA 4096 | Đã ghim SHA-256 trong `CertificateConst`, file ở `sh.be.api/Cert` |
| CA cấp | "CA phục vụ các cơ quan Nhà nước G2", RSA 4096; chứng thư lá mẫu RSA **3072** | Policy `2.16.704.1.1.1.1.1` |
| OCSP | `http://ocsp.ca.gov.vn` | Trả bản mới mỗi lần gọi, có nonce, hiệu lực 3 giờ; **đồng hồ nhanh hơn giờ thật 87–153 giây**; trả lời cả cho CA G2 và chứng thư TSA |
| CRL của CA phục vụ | `http://ca.gov.vn/pki/pub/crl/cpcag2.crl` | **404**; https không tới được |
| CRL của Root (liệt kê CA bị thu hồi) | `http://ca.gov.vn/pki/pub/crl/rootcag2.crl` | **200**, 879 byte: dùng được làm CRL tầng trung gian cho DSS |
| TSA | `http://tsa.ca.gov.vn/` | POST RFC 3161; 17–20 ms; chứng thư "Máy chủ cấp dấu thời gian 02" do Root G2 cấp, policy `2.16.704.1.1.2` |

TSA chạy http không phải lỗ hổng: token có chữ ký TSA và nonce nên sửa trên đường truyền sẽ bị phát hiện.

## Chưa đối chiếu, cần làm trước khi viết báo cáo

1. File gốc `76-bqp.signed.pdf` của QCVN 16 (so với bản `dulieuphapluat.vn`, nhất là mục 2.1.2 và Bảng 5).
2. Điều 24, 26, 32, 33 NĐ 23/2025 và Điều 36 Luật Lưu trữ (nguyên văn).
3. Chính sách chứng thư (CP / CPS) của Ban Cơ yếu: phạm vi sử dụng của policy `2.16.704.1.1.1.1.1`, điều kiện dùng TSA / OCSP, giới hạn truy vấn. **Không hỏi trực tiếp được** (02/12); thay bằng bằng chứng thực tế: ksts và SIP đã gọi TSA, OCSP của Ban Cơ yếu và ký ổn định, nên không coi là chặn. Kiểm lại ở KS-07 với vài chứng thư thật (cá nhân, cơ quan) và ghi giới hạn đã quan sát vào tài liệu 10.
4. Điểm e khoản 3 Điều 22 Luật GDĐT (yêu cầu về phương tiện tạo chữ ký).

> **Tiếp:** [02-kiem-chung.md](02-kiem-chung.md) giải thích cách chứng minh một file đã được ký số và kết quả đo thật.
