# Module sử dụng: phiếu cung cấp thông tin

> **Phần 15** · trước: [14-module-ban-cap.md](14-module-ban-cap.md) · tiếp: [16-module-theo-doi-han.md](16-module-theo-doi-han.md) · liên quan: [13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-21 (KHO-KT-G).

Độc giả xin danh mục tài liệu theo chủ đề, thông tin trích xuất hoặc thông tin tổng hợp (TT05 Đ44–47). Phiếu là `UsageRequest` `Kind` 3,
dùng chung bảng, mã `YC-`, khoá, lịch sử và bước QLNN với phiếu đọc / sao. Service `UsageInfoService`, route `api/v1/usage/info`; danh sách,
chi tiết, ý kiến QLNN vẫn ở `api/v1/usage/request`.

## Luồng

| Bước | Ai (key) | Trạng thái phiếu |
|---|---|---|
| `POST` (JSON) | Độc giả `Request.Create` | 1 Chờ xét; hạn xét = ngày nhận + `REQUEST_RECEIVE_REVIEW` ngày làm việc |
| `POST {id}/review` Đồng ý | Viên chức `Request.Review` | Còn hồ sơ chế độ 02 chưa trình → trình QLNN, sang 2 Đang xét; không còn → 6 Đang xử lý |
| `POST request/{id}/state-review` | QLNN `Request.StateApprove` | Không đổi; viên chức bấm Đồng ý lần nữa |
| `POST {id}/review` Từ chối | Viên chức | 4 Từ chối, bắt lý do |
| `POST {id}/result` (multipart) | Viên chức | Ở 6: thay PDF, thêm / bỏ XLSX / DOCX, ghi chỉ dẫn địa chỉ lưu trữ |
| `POST {id}/submit-result` | Viên chức | 6 → 7 Chờ phê duyệt kết quả; phải có PDF |
| `POST {id}/return-result` | Lãnh đạo `Info.Approve` | 7 → 6, bắt lý do |
| `POST {id}/approve-result` | Lãnh đạo | Ghi `ResultApprovedDate`. Trích xuất / tổng hợp: bắt `templateId`, tạo lô ký K02. Danh mục: trả ngay |
| `POST {id}/signing-batch` | Lãnh đạo | Tạo lại lô ký khi lô trước lỗi / bị huỷ |
| `POST {id}/deliver-paper` | Viên chức | Cách nhận bản giấy: 7 (đã duyệt, đã ký nếu bắt buộc) → 3 |

Đọc thêm: `GET catalog-field` (trường tin + số tối đa), `GET {id}/result-url?objectKey=` (URL tạm, viên chức / Lãnh đạo).

## Luật đáng nhớ

- **Danh mục** chọn 1 tới `INFO_CATALOG_MAX_FIELDS` trường tin trong `UsageRequestConst.CATALOG_FIELD_NAMES` (thông tin hồ sơ TT05 Phụ lục I),
  lưu JSON ở `CatalogFields`. Hình thức khác bỏ qua trường tin.
- **Hồ sơ liên quan** (tuỳ chọn) kiểm như phiếu đọc: Mật `3128`, ngoài tra cứu `3127`, quá `REQUEST_MAX_DOSSIERS` `3126`. Mỗi hồ sơ một
  `UsageRequestItem` có `ModeSnapshot`.
- **QLNN không đồng ý** một hồ sơ thì viên chức vẫn tiếp nhận được; hồ sơ đó không dùng để kết xuất. Lúc tiếp nhận mọi dòng được ghi
  `ApprovedDate` nên độc giả thấy kết quả xét từng hồ sơ, kể cả lý do của QLNN.
- **Trả kết quả** (`FinishResult`, Đ47.4): nhận qua tài khoản / thư điện tử thì tạo `UsageCopy` `Kind` 6 không gắn dòng / hồ sơ (bản ký nếu
  có), hạn tải `COPY_DOWNLOAD_DURATION`, xoá sau `READING_COPY_PURGE` bằng job của KT-E, phiếu sang 3 và báo qua `NotifyCopiesReady`.
  Bản giấy không có bản tải. `FinishResult` không `SaveChanges` vì target ký `UsageInfoSigningService` cũng gọi (runner lưu).
- **Độc giả** chỉ tải tệp PDF; tệp kèm là tệp làm việc nội bộ. Trước khi phiếu Đã trả kết quả, độc giả không thấy tên tệp, chỉ dẫn, ngày
  duyệt. Lý do Từ chối hiện cho độc giả qua ghi chú lịch sử của lần sang Từ chối (Đ46).
- **Tải tệp kết quả**: tệp mới lên MinIO trước, lưu lỗi thì xoá tệp mới; lưu xong mới xoá tệp bị thay. PDF kiểm `%PDF-`, XLSX / DOCX kiểm
  đầu ZIP, mỗi tệp ≤ 50 MB, tối đa 5 tệp kèm.
- **Các bước của phiếu đọc / sao** (`review`, `submit-state`, `submit-batch`, `approve-batch`, `return-batch`) báo `3146` với phiếu `Kind` 3;
  chỉ `state-review` dùng chung.

| Thông báo | Tới |
|---|---|
| `USAGE_INFO_SUBMITTED` | Người có `Request.Review` + SuperAdmin |
| `USAGE_REQUEST_STATE_SUBMITTED` | Người có `Request.StateApprove` (khi Đồng ý còn hồ sơ có điều kiện) |
| `USAGE_INFO_RESULT_SUBMITTED` | Người có `Info.Approve` |
| `USAGE_INFO_RESULT_RETURNED` | Người có `Request.Review` |
| `USAGE_REQUEST_STATUS`, `USAGE_REQUEST_RESULT`, `USAGE_COPY_READY` | Độc giả |

Mã lỗi 3191–3204: 3191 không thấy phiếu, 3192 hình thức sai, 3193 thiếu chủ đề, 3194 trường tin danh mục sai, 3195 không ở bước xét, 3196 còn
hồ sơ chờ QLNN, 3197 không ở Đang xử lý, 3198 tệp kết quả sai, 3199 chưa có PDF, 3200 không chờ phê duyệt, 3201 thiếu mẫu chữ ký, 3202 không
ký được, 3203 không trả bản giấy được, 3204 không thấy tệp.

Lưu ý: hệ thống chưa tự trích xuất / tổng hợp nội dung (TT05 Đ44.2, 44.3a); viên chức kết xuất ngoài hệ thống rồi tải lên ở bước `result`.
Giai đoạn tra cứu + RAG sẽ nối bước tự kết xuất vào đây, trước `submit-result`.

Đã kiểm 28/12 trên kho thật: danh mục (qua API) và trích xuất có ký token (qua giao diện) đi trọn tới độc giả tải PDF. Tổng hợp đi cùng nhánh trích xuất.
