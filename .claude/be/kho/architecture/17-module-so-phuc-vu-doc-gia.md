# Module sử dụng: sổ phục vụ độc giả

> **Phần 17** · trước: [16-module-theo-doi-han.md](16-module-theo-doi-han.md) · liên quan: [12-module-doc-gia.md](12-module-doc-gia.md), [13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md), [14-module-ban-cap.md](14-module-ban-cap.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-21 (KHO-DV-C).

TT06/2025 Đ21.1c, 21.2a, 24.3 cho quản lý độc giả, phiếu yêu cầu, xác thực "trên hệ thống hoặc sổ". Hệ thống đã quản lý nên sổ chỉ là màn
xem + xuất Excel theo đúng cột mẫu PL VI, PL VIII; không bảng mới, không migration. Service `LedgerService`, route `api/v1/usage/ledger`,
hằng `LedgerConst` (tên sổ, cột đúng thứ tự mẫu).

## Bốn sổ

| Sổ | Route | Nguồn | Ngày lọc / ghi sổ |
|---|---|---|---|
| Đăng ký độc giả (PL VI, 9 cột kể cả STT) | `GET reader` | `Reader` Đã duyệt | Ngày duyệt |
| Phiếu yêu cầu đọc (PL VIII mẫu 1) | `GET read-request` | `UsageRequest` Kind 1, mọi trạng thái | Ngày nhận phiếu |
| Phiếu yêu cầu sao và xác thực (PL VIII mẫu 2) | `GET copy-request` | `UsageRequest` Kind 2, mọi trạng thái | Ngày nhận phiếu |
| Xác thực tài liệu (PL VIII mẫu 3) | `GET auth` | `UsageCopy` có `AuthNo` và đã ký | Ngày ký |

- Khoảng ngày tính trọn ngày, bỏ trống thì lấy năm hiện tại. Màn xem mới nhất trước; bản xuất theo thứ tự thời gian như sổ giấy.
- Sổ phiếu ghi mọi phiếu đã gửi, kể cả Từ chối và Độc giả huỷ.
- "Tên phông hoặc khối tài liệu, mục lục số": in "tên phông, tên nhóm hồ sơ" (nhóm làm khối tài liệu, bỏ nhóm hệ thống Chưa phân loại),
  mỗi cặp một lần, nối "; ". Hệ thống không có số mục lục riêng: TT05 chỉ cho mục lục số là phần đuôi tuỳ chọn của mã hồ sơ, nên số
  đó (nếu có) nằm trong mã hồ sơ ở cột "Ký hiệu hồ sơ, tài liệu".
- Tổng số trang của phiếu sao: dòng có khoảng trang thì lấy khoảng, không thì số trang văn bản (`numberOfPage`) hoặc cả hồ sơ.
- Ghi chú của sổ phiếu sao là cách nhận khi nhận bản giấy (tại lưu trữ / theo địa chỉ).
- Sổ xác thực: tên văn bản là trích yếu (thiếu thì mã văn bản), bản cấp cả hồ sơ lấy tiêu đề hồ sơ; người ký lấy họ tên tài khoản ký.

## Xuất Excel

`GET export?kind=&fromDate=&toDate=&placeName=` qua `IExcelExternal.CreateTableWithCover`: sheet "Bìa" rồi sheet "Sổ", khổ A4 ngang.

- Tờ bìa: tên cơ quan chủ quản, tên lưu trữ lịch sử lấy từ chữ đã khai ở biểu mẫu Quyết định phê duyệt (`QD_PHEDUYET`), chưa khai thì
  `FormTemplateConst.TEXT_DEFAULTS`; tên sổ in hoa; dòng cuối "địa danh, từ ngày - đến ngày".
- Địa danh người xuất nhập mỗi lần (bắt buộc, tối đa 100 ký tự), không lưu.
- Trần 100.000 dòng một lần xuất.

Quyền mọi route: `Function.SuDung.Ledger.View`. Mã lỗi `3221` loại sổ sai, `3222` khoảng ngày sai, `3223` thiếu địa danh, `3224`
địa danh quá dài, `3225` quá trần dòng.

Chưa kiểm: chưa gọi API trên DB thật. Câu truy vấn chính đã in thử bằng `ToQueryString()`, tệp Excel có tờ bìa đã sinh thử và đọc lại được.
