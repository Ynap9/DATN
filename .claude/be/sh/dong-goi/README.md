# Đóng gói tài liệu lưu trữ số — quy định TT05/2025

> Bộ này chỉ chép **quy định** của Thông tư 05/2025/TT-BNV về gói SIP / AIP / DIP (cấu trúc gói, METS, EAD, PREMIS,
> bảng mã, PDF/A). Nghiệp vụ và thiết kế module đóng gói của sh.be **chốt riêng ở ĐATN**, không bê theo sao_mai / kssm.
> Đã thi công: cấu hình metadata [16](../nghiep-vu/16-dong-goi-cau-hinh.md), phiên kiểm [32](../nghiep-vu/32-dong-goi-phien-kiem.md),
> dựng gói [33](../nghiep-vu/33-dong-goi-dung-goi.md). Bộ dựng của `kho.be` cùng khuôn, thêm niêm phong ([12 §3](12-goi-aip-dong-nai.md)).

Nguồn: bê từ `C:\Users\Admin\workspace\ksts\.claude\docs\tt05-*.md` ngày 2026-10-21 (bản tổng hợp từ PDF chính thức
364 trang trên `moha.gov.vn`, cập nhật 2026-09-08). Nội dung quy định giữ nguyên; chỉ tách file cho vừa 180 dòng,
sửa link, và đổi các ghi chú gắn với kssm / KSTS sang ngữ cảnh sh.be.

> **Luật trọng tài:** khi thông tư và gói mẫu `SIP_hoso` (gói đóng bởi hệ thống của FPT) lệch nhau thì **theo gói
> mẫu** — trừ ba lỗi của chính gói mẫu ở [04-sip-goi-mau.md](04-sip-goi-mau.md). AIP theo **gói AIP Đồng Nai**
> ([12](12-goi-aip-dong-nai.md)), gói khác thông tư thì theo gói. Chỉ DIP và cấp gói `SIP_tailieu` mới lấy theo thông tư.

**Văn bản gốc:** [tai-lieu/TT05-2025-TT-BNV.pdf](tai-lieu/TT05-2025-TT-BNV.pdf) (364 trang, tải từ `moha.gov.vn`) và
bản chữ để tra cứu [tai-lieu/TT05-2025-TT-BNV.txt](tai-lieu/TT05-2025-TT-BNV.txt) (mỗi trang mở đầu `===== TRANG n`).
Trang schema `.xsd` của từng phụ lục: AIP_hoso 101–106 · AIP_tailieu 173–177 · SIP_hoso 231–235 · SIP_tailieu
284–287 · DIP 348–353 (đếm lại thẻ trong bản chữ 2026-11-27).

## Luật bắt buộc trước khi làm bất cứ gì về đóng gói (chốt 2026-11-27)

Đây là phần lõi của đồ án. Người hay agent nào nhận task đóng gói (kiểm tra, dựng gói, METS, EAD, PREMIS) **phải**
làm đủ 5 bước, theo thứ tự, trước khi sửa một dòng code:

1. Đọc hết 12 file của bộ này, theo thứ tự 01 → 12.
2. Mở **văn bản gốc** [tai-lieu/TT05-2025-TT-BNV.txt](tai-lieu/TT05-2025-TT-BNV.txt), đọc đúng các trang mà
   [10-yeu-cau-tung-mau.md](10-yeu-cau-tung-mau.md) ghi cho loại gói của task. Tài liệu tổng hợp có thể sai — đã
   từng sai (OBJID AIP, sửa 27/11) — nên **dòng nào code dựa vào phải đối chiếu lại trang gốc**.
3. Mở **gói mẫu** [goi-mau/](goi-mau/) (bản sao trong repo), đọc tận file `METS.xml`, `EAD.xml`, vài `EAD_DOC_*.xml`,
   `schemas/*.xsd`; đối chiếu với [09-goi-mau-chi-tiet.md](09-goi-mau-chi-tiet.md).
4. Viết **plan** vào `.claude/be/sh/plans/` (hoặc cập nhật plan sẵn có): mỗi luật ghi **nguồn** (gói mẫu / trang thông tư
   / chốt của người dùng). Luật không có nguồn → **dừng, hỏi người dùng**, không tự chọn.
5. Tự **review** plan với gói mẫu + thông tư một lượt nữa, báo người dùng duyệt, rồi mới code.

Thứ tự trọng tài khi các nguồn lệch nhau: [10-yeu-cau-tung-mau.md §1](10-yeu-cau-tung-mau.md).

## Mục lục

| File | Nội dung |
|---|---|
| [01-thong-tu.md](01-thong-tu.md) | Nhận dạng văn bản, 3 loại gói, bảng chọn gói (Điều 17), thể thức số hóa (Điều 8), các chương, bản cho người dùng, bản đồ phụ lục, đối chiếu nhanh SIP / AIP / DIP |
| [02-sip-cau-truc-mets.md](02-sip-cau-truc-mets.md) | `SIP_hoso` vs `SIP_tailieu`, cây thư mục gói, METS (`mets`, `metsHdr`, `dmdSec`, `fileSec`, `structMap`) |
| [03-sip-metadata.md](03-sip-metadata.md) | `EAD.xml` cấp gói (18 / 5 trường), `EAD_doc` / `EAD_pic` / `EAD_media`, tài liệu liên kết, bảng mã, mimetype, tên ZIP |
| [04-sip-goi-mau.md](04-sip-goi-mau.md) | Gói mẫu chuẩn, 15 điểm chốt theo gói mẫu, 3 lỗi của gói mẫu |
| [05-aip.md](05-aip.md) | Khi nào ra AIP, cấu trúc (thêm PREMIS), METS khác SIP, `EAD.xml` (18 / 5 trường), metadata tài liệu của AIP |
| [06-aip-premis.md](06-aip-premis.md) | PREMIS v3.0 (`object`, `event`, `agent`), tài liệu liên kết của `AIP_hoso`, điều AIP không quy định |
| [07-dip.md](07-dip.md) | DIP (Điều 42), tệp văn bản xác thực 11 thông tin, cấu trúc, METS, `EAD.xml` yêu cầu khai thác, metadata tài liệu |
| [08-pdfa.md](08-pdfa.md) | PDF/A hai lớp: là gì, thông tư đòi tới đâu, vì sao tuỳ chọn, số đo gói mẫu (PDF/A-2b), bẫy ký số |
| [09-goi-mau-chi-tiet.md](09-goi-mau-chi-tiet.md) | Gói mẫu đo từng file: số đo, byte XML, METS gốc / rep1 đủ thuộc tính, EAD, schema; PDF đã ký + PDF/A-2b |
| [10-yeu-cau-tung-mau.md](10-yeu-cau-tung-mau.md) | Bảng 5 loại gói có số trang, thứ tự trọng tài, chỗ thông tư tự mâu thuẫn, câu hỏi chưa có nguồn |
| [11-premis-amdsec-structmap.md](11-premis-amdsec-structmap.md) | `amdSec`, `structMap` gốc / rep1, PREMIS của AIP và DIP rà từng phần tử kèm nguồn |
| [12-goi-aip-dong-nai.md](12-goi-aip-dong-nai.md) | Gói AIP thật là chuẩn cho AIP: chỗ khác TT05 kèm số trang, PREMIS, niêm phong bằng dấu thời gian |
| [goi-mau/](goi-mau/) | Bản sao gói mẫu (đủ XML / XSD, 1 PDF) + [danh-sach-file.tsv](goi-mau/danh-sach-file.tsv) 285 file kèm SHA-256 |

## Thuật ngữ

| Thuật ngữ | Nghĩa |
|---|---|
| SIP / AIP / DIP | Gói hồ sơ, tài liệu **nộp** / **lưu trữ** (bảo quản) / tài liệu lưu trữ **sử dụng** |
| `_hoso` / `_tailieu` | Gói mô tả một **hồ sơ** / một **lô tài liệu rời lẻ** (Điều 17) |
| METS | XML mô tả cấu trúc gói: file nào, ở đâu, băm gì, nối metadata ↔ tài liệu ra sao |
| EAD (`simpledc`) | XML metadata mô tả: `EAD.xml` cấp gói, `EAD_doc` / `EAD_pic` / `EAD_media` từng tài liệu |
| PREMIS | XML siêu dữ liệu bảo quản — bắt buộc ở AIP, tuỳ chọn ở DIP, không có ở SIP |
| `rep1` | Bản đại diện duy nhất của gói: `representations/rep1/{METS.xml, metadata, data}`; AIP đặt tên `uuid-{UUID}` thay `rep1` |
| `OBJID` | Định danh gói, cũng là tên thư mục gói (`uuid-…` ở SIP, `urn:…` ở AIP) |
| Holey file | Tài liệu liên kết `.fetch.txt` — trỏ tới tài liệu đã nộp / đã lưu ở gói khác |

> **Tiếp:** [01-thong-tu.md](01-thong-tu.md) — thông tư, ba loại gói và cách chọn gói.
