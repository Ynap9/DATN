# Chuẩn AIP — gói hồ sơ, tài liệu lưu trữ (Phụ lục I & II)

> **Phần 5/12** · trước: [04-sip-goi-mau.md](04-sip-goi-mau.md) · mục lục: [README.md](README.md)

> Hình dạng gói **được bảo quản trong Hệ thống**. `AIP_hoso` = Phụ lục I (trang 33–109), `AIP_tailieu` =
> Phụ lục II (trang 110–181). File này chép thông tư; chỗ gói thật khác thì code theo [12](12-goi-aip-dong-nai.md).

## 1. Khi nào ra gói AIP

Ba đường đều dẫn tới AIP:

1. **Thu nộp cùng Hệ thống** (Điều 17) — không phải nhập lại nên đóng thẳng thành AIP.
2. **Số hóa tài liệu** (Điều 8.3) — sản phẩm số hóa đóng theo `AIP_hoso` hoặc `AIP_tailieu`, **không bao giờ là SIP**.
3. **Chuyển đổi từ SIP** (Điều 25.3.a) — lưu trữ lịch sử phê duyệt gói nộp rồi chuyển SIP thành AIP.

Và AIP là **cấu trúc duy nhất được dùng để bảo quản** (Điều 28).

| | `AIP_hoso` (PL I) | `AIP_tailieu` (PL II) |
|---|---|---|
| Đơn vị | Một **hồ sơ lưu trữ** | Một **gói tài liệu lưu trữ** rời lẻ |
| `EAD.xml` cấp gói | **18 trường** mô tả hồ sơ | **5 trường** (thông tư 4) |
| Tài liệu liên kết `.fetch.txt` | Có quy định | Không |
| `mets/@TYPE` | `Mixed` | `Collection` |

## 2. Cấu trúc vật lý — khác SIP đúng bốn dòng

```text
<OBJID đã thay ":" bằng "_">/            vd urn_G09_uuid_9C13E70E-08B2-4C54-8BAF-979B35D01B4D
├── METS.xml                              bắt buộc, 01
├── metadata/
│   ├── descriptive/
│   │   └── EAD.xml                       bắt buộc, 01
│   └── preservation/                     (*) bắt buộc, 01 — SIP KHÔNG CÓ
│       └── PREMIS.xml                    (*) bắt buộc, 01 — thông tin bảo quản của cả gói
├── representations/rep1/
│   ├── METS.xml                          bắt buộc, 01
│   ├── metadata/
│   │   ├── descriptive/
│   │   │   └── EAD_doc_File1.xml …       ≥01 — [Tiêu chuẩn]_[Loại tài liệu]_[Tên file]
│   │   └── preservation/                 (*) bắt buộc, 01
│   │       └── PREMIS_rep1.xml           (*) bắt buộc, 01 — thông tin bảo quản của bản đại diện
│   └── data/
│       ├── File1.pdf …                   ≥01 tài liệu
│       └── File2.pdf.fetch.txt           chỉ AIP_hoso — tài liệu liên kết
├── schemas/
│   ├── METS.xsd                          bắt buộc, 01
│   └── EAD.xsd · EAD_doc.xsd · EAD_media.xsd · EAD_pic.xsd    ≥01
└── documentation/UserManual.pdf          KHÔNG bắt buộc
```

(*) = bốn mục AIP có mà SIP không có. Ngoài ra `AIP_hoso` cho phép `data/` chứa `.fetch.txt`, còn `AIP_tailieu`
chỉ ghi "mỗi File tương ứng với 1 tài liệu **hoặc các tài liệu đính kèm**".

Lưu ý: Trong bảng cấu trúc của cả hai phụ lục, dòng `metadata/preservation/PREMIS.xml` bị ghi nhầm cột "Định dạng"
là **Thư mục** trong khi nó là **Tệp**. Đọc theo nghĩa, đừng tạo thư mục tên `PREMIS.xml`.

## 3. METS — ba chỗ khác SIP

```xml
<mets xmlns:ext="ExtensionMETS"
      xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
      xmlns:xlink="http://www.w3.org/1999/xlink"
      xmlns="http://www.loc.gov/METS/"
      PROFILE="http://www.ra.ee/METS/v01/IP.xml"
      TYPE="AIP" OBJID="urn:uuid:7d0d1987-0f1c-47a7-8fd6-cc5c7de4064f"
      LABEL="METS file describing the AIP matching the OBJID."
      xsi:schemaLocation="http://www.loc.gov/METS/ schemas/mets_1_11.xsd …">
```

Lưu ý: Khối trên chép **nguyên ví dụ tr.37**, trong đó hai chỗ lệch bảng mô tả: `TYPE="AIP"` (bảng tr.38: mặc định
`Mixed`) và OBJID chữ thường thiếu mã phông (bảng: `urn:{mã phông}:uuid:{UUID HOA}`). Sinh gói theo bảng.

| Điểm | SIP | **AIP** |
|---|---|---|
| `csip:OAISPACKAGETYPE` | `SIP` | **`AIP`** |
| `PROFILE` gốc | `earkcsip.dilcis.eu/…/E-ARK-CSIP.xml` | **`http://www.ra.ee/METS/v01/IP.xml`** (profile của Lưu trữ quốc gia Estonia) |
| `PROFILE` rep1 | như trên | thông tư `E-ARK-CSIP.xml`; gói Đồng Nai và code dùng lại profile của METS gốc |
| `OBJID` | `uuid-{UUID}` | **`urn:{mã phông}:uuid:{UUID viết hoa}`** theo bảng mô tả tr.38 / tr.115, vd `urn:G09:uuid:7D0D1987-…`. Ví dụ XML tr.37 (`urn:uuid:…` chữ thường) và tr.39 (`urn:Phong_BNV:uuid-…`) lệch bảng — theo bảng ([10 §3](10-yeu-cau-tung-mau.md)) |
| Tên thư mục gói | lấy nguyên `OBJID` | lấy `OBJID` rồi **đổi mọi ký tự `:` thành `_`** → `urn_G09_uuid_9C13E70E-…` |
| `amdSec` | thông tư không kể; **gói mẫu vẫn phát một `amdSec` rỗng** | **có và có nội dung** — trỏ tới `PREMIS.xml` |
| `schemaLocation` | `mets1_12.xsd` | ví dụ dùng cả `mets_1_11.xsd` (gốc) lẫn `mets1_12.xsd` (các ví dụ sau) |

Lưu ý: Chính TT05 dùng lẫn `mets_1_11.xsd` và `mets1_12.xsd` giữa các ví dụ trong cùng phụ lục. Bám theo file
`schemas/METS.xsd` thật nằm trong gói, đừng ghi cứng số hiệu bản.

Bộ phần tử METS của AIP có **sáu** phần: `mets` · `metsHdr` · `dmdSec` · **`amdSec`** · `fileSec` · `structMap`.
`amdSec` là chỗ trỏ tới `PREMIS.xml`, và `structMap` của AIP dùng thêm thuộc tính `@ADMID` (bên cạnh `@DMDID`)
để nối một `div` với khối bảo quản tương ứng.

`metsHdr` cũng đổi vai `agent`: ở gốc `AIP_hoso` ví dụ ghi `TYPE="OTHER" OTHERTYPE="SOFTWARE"` với
`name = VietNam Fonds Archival System` và note `SOFTWARE VERSION`; ở rep1 lại là `TYPE="ORGANIZATION"` với note
`IDENTIFICATIONCODE` mang **mã phông** (vd `P623`). `div` gốc của `structMap` trong `AIP_hoso` mang
`@TYPE="NORMALIZED"` — khác `@TYPE="ORIGINAL"` của SIP, phản ánh việc bản đại diện đã qua chuẩn hóa.

## 4. `EAD.xml` — metadata cấp gói

### 4.1. `AIP_hoso` — 18 trường

Cùng bộ trường với `SIP_hoso` ([03-sip-metadata.md §4.1](03-sip-metadata.md)), **đổi đúng một tên**:

| Trường | Tên tiếng Việt | Kiểu | Dài | Quy tắc |
|---|---|---|---|---|
| **`arcFileCode`** | **Mã hồ sơ lưu trữ** | String | 100 | Thông tư: Mã cơ quan lưu trữ + Mã hồ sơ; code ghi **đúng Mã hồ sơ** như gói Đồng Nai. Trong đó `Mã hồ sơ` = Mã định danh cơ quan/tổ chức/cá nhân **hoặc Mã phông (với phông đóng)** + năm hình thành hồ sơ + số và ký hiệu hồ sơ + **Mục lục số (nếu có)** |

17 trường còn lại giữ nguyên tên và ràng buộc: `title` · `maintenance` · `mode` · `language` · `startDate` ·
`endDate` · `keyword` · `totalDoc` · `numberOfPaper` · `numberOfPage` · `format` · `inforSign` ·
`confidenceLevel` · `paperFileCode` · `riskRecovery` · `riskRecoveryStatus` · `description`.

Hai khác biệt nhỏ so với bản SIP: `startDate`/`endDate` của AIP cho phép thêm dạng rút gọn `MM/YYYY` và `YYYY`;
và `format` được liệt kê giá trị rõ ràng `01` Tốt · `02` Bình thường · `03` Hỏng.

Lưu ý: Ở `AIP_hoso`, `numberOfPaper` **có mặt trong cả khung XML lẫn bảng mô tả** (mục #10) — tức bản AIP không dính
lỗi thiếu dòng như bản `SIP_hoso`. Khi nghi ngờ trường này, lấy `AIP_hoso` làm trọng tài.

### 4.2. `AIP_tailieu` — 5 trường (thông tư 4)

```xml
<simpledc>
  <arcFileCode/><title/><source/><totalDoc/><description/>
</simpledc>
```

| Trường | Tên tiếng Việt | Kiểu | Dài | Quy tắc |
|---|---|---|---|---|
| `arcFileCode` | Mã gói tin lưu trữ | String | 100 | Mã gói tin (thông tư thêm mã cơ quan lưu trữ ở đầu); `Mã gói tin` = Mã định danh cơ quan + năm hình thành tài liệu + số thứ tự lần nộp lưu + số thứ tự gói tin trong lần nộp |
| `title` | Tiêu đề gói tin | String | 1000 | |
| `source` | Nguồn gốc | **String** | **100** | `0` = văn bản đi · `1` = văn bản đến |
| `totalDoc` | Tổng số tài liệu trong gói | Number | | gói Đồng Nai có, thông tư không |
| `description` | Ghi chú (nếu có) | String | 2000 | |

Lưu ý: `source` ở đây khai kiểu `String(100)` còn bên `SIP_tailieu` khai `Boolean(1)` — cùng một ý nghĩa, hai kiểu dữ liệu.

## 5. Metadata từng tài liệu — văn bản 21 trường

Thông tư tự mâu thuẫn: `.xsd` (tr.103, 175) khai 19 trường với `arcFileCode` + `docOrdinal` + `docCode`; bảng mô tả của cùng phụ
lục (tr.74–82, 146–154) khai 21 trường với `docId` + `arcDocCode`. Gói Đồng Nai theo bảng mô tả nên code theo **21 trường**:

```xml
<simpledc>
  <docId/><arcDocCode/><maintenance/><typeName/><codeNumber/><codeNotation/><issuedDate/>
  <organName/><subject/><language/><numberOfPage/><inforSign/><keyword/><mode/>
  <confidenceLevel/><autograph/><format/><process/><riskRecovery/><riskRecoveryStatus/><description/>
</simpledc>
```

So với `EAD_doc` của SIP chỉ khác một tên: `docCode` → `arcDocCode`.

| Trường | Giá trị |
|---|---|
| `docId` | Mã định danh tài liệu, giữ như gói nộp |
| `arcDocCode` | Mã hồ sơ + `.` + số thứ tự 7 ký tự; hồ sơ được thêm phụ tố thì tự theo mã mới. Kho tự sinh nên gói nộp không cần có |

Lưu ý: **ảnh và ghi âm / ghi hình giữ hai bộ riêng theo từng phụ lục** (`AIP_hoso` dùng `arcFileCode` + `docOrdinal`, tr.104–105;
`AIP_tailieu` dùng `arcDocCode` + `maintenance` + `riskRecovery*`, tr.175–177). Hai gói Đồng Nai chỉ có văn bản nên không
phân xử được. `docOrdinal` không có bảng mô tả nào trong thông tư, kiểu và độ dài do mình chọn.

> **Tiếp:** [06-aip-premis.md](06-aip-premis.md) — PREMIS, tài liệu liên kết và những gì AIP không quy định.
