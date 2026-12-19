# Module Sử dụng (`Module/Usage`)

> **Phần 8/9** · trước: [07-module-nghiep-vu.md](07-module-nghiep-vu.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-19 (KHO-DV-A nhật ký truy cập).

## Nhật ký truy cập

Bảng `sudung.AccessLog` ghi **mỗi lần mở tệp lưu trữ**, tách khỏi `AuditLog` (nhật ký thao tác sửa dữ liệu). Không xoá mềm,
không có API sửa / xoá: nhật ký chỉ đọc.

| Cột | Ghi gì |
|---|---|
| `UserId`, `UserName` | Người mở; `UserName` chụp **họ tên** lúc ghi (không có thì tên đăng nhập), để tài khoản đổi tên / bị xoá vẫn đọc được |
| `Action` | `AccessLogConst.ACTION_*`: 1 xem văn bản nội bộ, 2 xem gói AIP, 3 độc giả xem văn bản công bố |
| `DossierId`, `DocumentId`, `FileCode`, `DocId` | Chụp mã lúc ghi: hồ sơ thêm phụ tố về sau thì dòng cũ vẫn giữ đúng mã đã mở |
| `IpAddress` | `IRequestContext.IpAddress` (xem [03-applications.md](03-applications.md)), tối đa 45 ký tự cho IPv6 |
| `CreatedDate` | Giờ Việt Nam như mọi bảng kho; có index cùng `UserId`, `DossierId` |

`IAccessLogService.Add(action, dossierId, documentId?)` tự tra mã + tên rồi **tự `SaveChanges`**, vì chỗ gọi là hàm chỉ đọc.
Gọi **sau** khi đã kiểm quyền / kiểm thấy văn bản và **trước** khi trả URL tạm, để lần bị chặn không thành dòng nhật ký.

| Chỗ gọi | Hành động |
|---|---|
| `ArchiveDossierService.FindDocumentFileUrl` (mở PDF ở tab Tài liệu) | 1 |
| `ArchiveEditService.FindDocumentForEdit` (màn sửa đặc tả hiện PDF ngay khi mở, nạp lại sau lưu / khôi phục cũng tính) | 1 |
| `ArchiveDossierService.FindAipUrl` | 2 |
| Bản đọc công bố cho độc giả (KT-C) | 3, hằng đã khai, chỗ gọi do KT-C thêm |

## API `api/v1/usage/access-log`

Cả ba cùng quyền `Function.SuDung.AccessLog.View` (seed cho Viên chức lưu trữ, Lãnh đạo lưu trữ; Admin đủ).

| Endpoint | Việc |
|---|---|
| `GET paging` | Lọc `fromDate` / `toDate` (trọn ngày), `userId`, `action`, `fileCode` (**chứa** chuỗi); mới nhất trước; `docIdSuffix` = phần mã văn bản sau mã hồ sơ (".1") |
| `GET users` | Người đã có dòng nhật ký, cho ô lọc người: còn tài khoản thì họ tên hiện tại, không còn thì tên chụp ở lần ghi mới nhất |
| `GET export` | Cùng bộ lọc, trả thẳng tệp Excel `NhatKyTruyCap_<từ>_<đến>.xlsx` qua `IExcelExternal.CreateTable` |

| Mã | Khi nào |
|---|---|
| 3061 | `fromDate` sau `toDate` |
| 3062 | Bộ lọc ra quá `EXPORT_MAX_ROWS` (100.000) dòng khi xuất; đo trên LocalDB 100.000 dòng xuất mất khoảng 3 giây, tệp 2,5 MB |

Lưu ý: lỗi của `export` trả HTTP 200 kèm JSON thay cho tệp (như mọi API kho), FE phải đọc `Content-Type` trước khi lưu tệp.

> **Tiếp:** [09-module-thu-nop.md](09-module-thu-nop.md) — module Thu nộp: đăng ký nộp, mục lục, cấp mã, xét của kho.
