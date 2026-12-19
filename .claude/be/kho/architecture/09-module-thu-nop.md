# Module Thu nộp (`Module/Submission`)

> **Phần 9/9** · trước: [08-module-su-dung.md](08-module-su-dung.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-19 (KHO-TN-A đăng ký nộp + xác nhận).

## Đăng ký nộp

Cơ quan nộp lập đăng ký nộp (TT05 Đ21) kèm mục lục hồ sơ / tài liệu, gửi cho kho; kho trả lại để sửa, đồng ý hoặc từ chối.
Ba bảng ở schema `thunop`, không FK / navigation như mọi entity kho:

| Bảng | Ghi chú |
|---|---|
| `SubmissionRegistration` | Một đăng ký. `Code` unique có lọc (null khi còn nháp); `PaperStatus`, `SubmitMethod` null được vì nháp chỉ cần loại mục lục + năm. Nội dung thống nhất lưu 4 cột riêng `AgreedRequirement`, `AgreedMethod`, `AgreedFromDate`, `AgreedToDate` (thay `AgreementNote` của task) |
| `SubmissionCatalogItem` | Dòng mục lục, `OrderNo` theo thứ tự nhập; `ReviewComment` là ý kiến của kho trên dòng |
| `SubmissionStatusHistory` | Lịch sử chuyển trạng thái chung cho thu nộp (`RefType`, `RefId`, index cả hai). Id `long`, không xoá mềm |

Trạng thái (`SubmissionConst`): 1 Nháp, 2 Chờ xác nhận, 3 Cần sửa mục lục, 4 Đã đồng ý, 9 Từ chối; 5–8, 10 để TN-B..E. Cơ quan chỉ
sửa khi Nháp / Cần sửa (`EDITABLE_STATUSES`). Mục lục hồ sơ 8 cột → gói `SIP_hoso`, mục lục tài liệu 6 cột → `SIP_tailieu`.

## Luật chính

- **Ai thấy gì**: người gắn cơ quan (`AgencyUser`) thấy đăng ký của cơ quan mình; có `Registration.View` hoặc `.Review` thấy mọi
  đăng ký trừ nháp; còn lại không thấy gì. Cơ quan ngừng hoạt động thì không lập / gửi được (1002).
- **Gửi** (`{id}/submit`): kiểm đủ ô bắt buộc (1004, nêu tên ô theo điểm TT05), mục lục không rỗng, có văn bản đề nghị PDF. Lần gửi
  đầu cấp mã `STT-[Ký hiệu-]Mã cơ quan-Số lần nộp-Năm` và hạn trả lời = hôm nay + N ngày làm việc (lịch nghỉ). Gửi lại sau khi bị
  trả giữ mã, hạn cũ. Ký hiệu khoá khi đã có mã; đổi loại mục lục khi đã có dòng thì báo 1014.
- **Số thứ tự trong năm** đếm mọi đăng ký đã có mã (kể cả đã xoá / từ chối, `IgnoreQueryFilters`). **Số lần nộp** = max(`AccessionNo`
  của cơ quan, số lần nộp của đăng ký chưa bị từ chối) + 1: số của đăng ký bị từ chối không giữ chỗ.
- Hai lần gửi cùng lúc tuần tự hoá bằng `sp_getapplock` trong transaction (`SUBMIT_LOCK_RESOURCE`) để không trùng STT.
- **Cảnh báo sát hạn**: năm nộp lưu trữ hiện hành + `CODE_SUBMISSION_HISTORICAL_DEADLINE_YEARS` (5 năm, Luật Lưu trữ 2024 Đ17.3)
  → hạn 31/12; quá hạn hoặc còn dưới 12 tháng thì trả `lateWarning`, vẫn gửi được.
- **Mục lục**: lưu tay thay cả danh sách (xoá ý kiến kho trên dòng). Kiểm theo thứ tự: sai dạng (1014 nhập tay, 1012 Excel kèm số
  dòng thật) → có dòng mật (mức tiếp cận 03, 1006) → trùng mã không phân biệt hoa thường (1007). Lỗi là không nhập dòng nào.
- **Excel**: lên MinIO → đọc sheet đầu (tên sheet tuỳ ý) → xoá tệp; bỏ dòng trống, ngày `dd/MM/yyyy` hoặc `d/M/yyyy`, số có dấu
  nghìn, mức "1" hiểu là "01". Mẫu tải ở `catalog-template/{catalogType}`, xuất lại mục lục ở `{id}/catalog/export`.
- **Văn bản đề nghị**: chỉ nhận đuôi `.pdf` và chữ ký `%PDF-` (1013); tải lại thì xoá tệp cũ sau khi lưu.
- **Xét** (kho): ý kiến từng dòng `catalog-item/{id}/comment`; trả lại (1009 khi không có ý kiến dòng nào lẫn ý kiến chung); đồng
  ý cần phông + đủ 4 ô thống nhất (1011 / 1004); từ chối chọn lý do a–d, lý do c / d bắt buộc ghi chú (1010).
- Thông báo: gửi → người có quyền xét theo cây quyền + quản trị; trả lại / đồng ý / từ chối → mọi tài khoản của cơ quan.

## API (`api/v1/submission/registration`)

| Quyền | Endpoint |
|---|---|
| `Function.ThuNop.Registration.Submit` | `POST`, `PUT`, `DELETE {id}` (nháp), `{id}/catalog`, `{id}/catalog/import`, `{id}/request-letter`, `{id}/submit`, `current-agency`, `fonds`, `catalog-template/{catalogType}` |
| `.Submit` hoặc `.View` | `paging`, `{id}`, `{id}/catalog/export` |
| `.Review` | `catalog-item/{id}/comment`, `{id}/return`, `{id}/agree`, `{id}/reject`, `{id}/review-fonds` |
| `.View` | `agencies` (lọc danh sách của kho) |

Quyền mặc định: Viên chức lưu trữ `View` + `Review`, Lãnh đạo `View`, Cơ quan nộp `Submit`. `Function.ThuNop.Receive` chưa thêm, để TN-D/E.

## Mã lỗi

1001–1013 theo task; thêm 1014 (thông tin không hợp lệ: năm ngoài 1900..năm nay, đổi loại mục lục khi có dòng, sai dạng dòng nhập
tay) và 1015 (không tìm thấy dòng mục lục khi ghi ý kiến).

Lưu ý: presigned URL MinIO trên `minio-api.yna.io.vn` đi qua Cloudflare, chặn User-Agent mặc định của thư viện HTTP (403). Thử bằng
script phải gửi UA trình duyệt; đừng "sửa" bằng cách đổi cấu hình MinIO.
