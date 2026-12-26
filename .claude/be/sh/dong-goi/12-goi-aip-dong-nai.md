# Gói AIP Đồng Nai — bản chuẩn cho AIP

> **Phần 12/12** · trước: [11-premis-amdsec-structmap.md](11-premis-amdsec-structmap.md) · mục lục: [README.md](README.md)

Người dùng chốt 2026-12-26: hai gói AIP (`AIP_hoso`, `AIP_tailieu`) của hệ thống đang triển khai ở Đồng Nai là chuẩn cho AIP.
Chỗ gói lệch TT05 thì **theo gói**; chỉ học cấu trúc, không chép giá trị. Gói có thể chứa dữ liệu thật nên **không đưa vào
repo**, chỉ có trên máy người dùng (`Downloads\AIP-DongNai.zip`). Đo ngày 2026-12-26.

## 1. Chỗ gói khác TT05 và cách code làm

| Chỗ | TT05 | Gói Đồng Nai = code `sh.be` và `kho.be` |
|---|---|---|
| Thư mục đại diện | `representations/rep1` (cây tr.36) | `representations/uuid-{UUID HOA}`; `OBJID`, `LABEL` của METS đại diện cùng tên đó |
| Tên PREMIS đại diện | `PREMIS_rep1.xml` (cây tr.36) | `PREMIS_uuid-{UUID}.xml` (giống ví dụ tr.58) |
| `PROFILE` METS đại diện | E-ARK-CSIP | `http://www.ra.ee/METS/v01/IP.xml`, như METS gốc |
| `MDTYPE` trỏ PREMIS | `PREMIS` (bảng tr.44) | `OTHER` (giống ví dụ METS gốc) |
| Mã hồ sơ, mã tài liệu | Mã cơ quan lưu trữ đứng trước (tr.70, 82) | không có tiền tố: mã tài liệu = mã hồ sơ + `.` + số thứ tự 7 ký tự |
| EAD văn bản | `.xsd` 19 trường (tr.102–103), bảng mô tả 21 trường (tr.74–82) | 21 trường theo bảng mô tả |
| EAD gói tài liệu | 4 trường (tr.173) | 5 trường, thêm `totalDoc` |
| `schemas/` | `METS.xsd` bắt buộc (tr.34–36), không nhắc `premis.xsd` | 10 file: `METS.xsd`, `premis.xsd`, `xlink.xsd`, 2 file mở rộng của DILCIS, `mets1_12.xsd`, 4 file `ead*.xsd` |
| PREMIS gốc và đại diện | "của gói" và "của bản đại diện" (tr.34, 36) | cùng nội dung |
| Niêm phong | không quy định | sự kiện `message digest calculation`, xem mục 3 |

`agent` METS gốc: phần mềm, không ghi mã phông. `agent` METS đại diện: phần mềm, tổ chức tạo gói (`CREATOR` / `ORGANIZATION`),
cơ quan lưu trữ (`ARCHIVIST` / `ORGANIZATION`).

`structMap` đại diện có `ADMID` ở `Metadata` và `MetadataLink/File` (trỏ `amdSec`), ở `MetadataLink` (trỏ `digiprovMD`).

## 2. PREMIS

- Một `object` loại `representation` cho cả gói, rồi mỗi tệp dữ liệu một `object` loại `file`. Loại ghi ở cả `xsi:type` lẫn thẻ
  `<objectCategory>`: PREMIS 3.0 có thẻ này, ghi chú 27/11 "v3 không có" là sai.
- `eventType` khi chuyển SIP thành AIP là `information package creation` (tr.97–98); đóng gói ở web thi công là `transfer`.
- Tác nhân: phần mềm (`LOCAL`) và người thực hiện (`UUID` tài khoản, `Person`).
- `kho.be` thêm phần gói Đồng Nai không có: mã băm từng tệp, đủ lịch sử sự kiện, `originalName` là OBJID của gói nộp.

## 3. Niêm phong (chỉ `kho.be`)

Sự kiện `message digest calculation` mang bằng chứng Base64 ở `eventDetail`, đứng ngay trước sự kiện tạo gói. Bằng chứng theo RFC
4998: băm SHA-256 của `EAD.xml`, mọi `EAD_*` và mọi tệp dữ liệu ghép thành cây, **một** dấu thời gian RFC 3161 đóng lên gốc cây,
mỗi tệp giữ nhánh của mình nên kiểm được riêng.

```text
SEQUENCE
├── gốc cây (OID bao ngoài, SHA-256, mã băm gốc)
├── danh sách bản ghi: mỗi tệp { nhánh từ tệp tới gốc, dấu thời gian }
└── gốc cây, lặp lại
```

- Dựng và đọc: `PackageSealExternal`; code đọc được cả hai gói Đồng Nai, không lỗi.
- Tệp được coi là còn nguyên khi đi theo nhánh ra đúng gốc cây trong dấu thời gian, và chứng thư máy đóng dấu nằm trong chuỗi CA ghim sẵn.
- Máy chủ dấu thời gian lỗi hoặc quá 30 giây: gói vẫn được dựng, `AipSealedDate` trống, bấm Cập nhật AIP để niêm phong lại.
- METS, schemas và PREMIS không nằm trong niêm phong (PREMIS chứa chính bằng chứng). Cả gói được bảo vệ bằng `AipSha256` lưu ở DB.

## 4. Chỗ của gói không học theo

Dữ liệu trong gói là dữ liệu thử: số trang khai 1 trong khi PDF 270 trang, sự kiện trỏ vào đối tượng không khai trong PREMIS.
Thuộc tính `OTHERROLE=""` để trống cũng bỏ, vì không mang thông tin.

> **Tiếp:** hết — quay lại [README.md](README.md).
