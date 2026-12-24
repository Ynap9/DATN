# Plan: hồ sơ không có file tài liệu nào là lỗi gói

Lỗi L17 của test trọn luồng 22/12: phiên 4 (21 hồ sơ dự án Chi cục Biển), 3 hồ sơ mà mọi dòng tài liệu đều chưa có file vẫn chỉ bị
cảnh báo, nên dựng ra 3 gói SIP 33 KB, 11 file, 0 PDF.

## Luật và nguồn

| Luật | Nguồn |
|---|---|
| Gói (hồ sơ) không có dòng tài liệu nào khớp file → **lỗi gói**, gói `failed`, không dựng | Chốt của người dùng 22/12 (câu hỏi L17). TT05 và gói mẫu không quy định trường hợp này: gói mẫu và gói Đồng Nai đều có PDF cho mọi tài liệu |
| Thiếu file ở một phần dòng → giữ **cảnh báo gói** như cũ | [32-dong-goi-phien-kiem.md](../nghiep-vu/32-dong-goi-phien-kiem.md) mục 8, người dùng không đổi |
| Áp cho mọi loại gói (1–5) | Gói nào cũng mô tả tài liệu số; DIP thiếu file xác thực đã là lỗi (mục 6) |

## Sửa

1. `PackageSessionDomainService` (vòng `excelContexts` ở cuối bước đối chiếu): với mỗi `dossierCheck` của Excel, nếu không dòng nào
   của nó có `HasFile` → `dossierCheck.Errors.Add("Gói \"{mã gói}\" chưa có file tài liệu nào")`. Dòng thiếu file vẫn thêm cảnh báo
   như cũ để người dùng thấy dòng nào.
2. Không đổi entity, migration, route, DTO, mã lỗi. Trạng thái gói / phiên tính lại theo luật sẵn có (mục 9): gói có lỗi → `failed`.
3. Sửa tài liệu 32 mục 8: thêm "gói không có dòng nào có file → lỗi gói".
4. Unit test trong `sh.be.tests` theo bộ test đóng gói sẵn có: Excel 2 gói, một gói đủ file (passed), một gói 0 file (failed).

## Review

- Gói mẫu `goi-mau/`: 137 EAD_DOC, mọi tài liệu có file → luật mới không chặn gói mẫu.
- Gói Đồng Nai: 4 tài liệu đều có file → không chặn.
- Không đụng bộ trường (`PackagingSeedData`), không đổi cách gom file vào gói (mục 5).

Người dùng duyệt 22/12; đã code, test `PackageVerifyDossierFileTests`.
