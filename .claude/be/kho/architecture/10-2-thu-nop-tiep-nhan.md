# Thu nộp: thu nộp trực tiếp, tiếp nhận và xử lý

> **Phần 10.2/4 của module Thu nộp** · trước: [10-module-thu-nop.md](10-module-thu-nop.md) · mục lục: [README.md](README.md). Tách ra 2026-12-20.

## Thu nộp trực tiếp (TN-D, TT05 Đ22.2)

- **Nộp hộ**: người không gắn cơ quan mà có `Receive` ghi được gói, xoá gói Lỗi, tải / xoá tài liệu kèm theo của đăng ký đã gửi có
  `SubmitMethod` Trực tiếp; đăng ký Trực tuyến báo 1101. Cơ quan vẫn tự nộp được trên đăng ký Trực tiếp. Gói, tác vụ nền ghi người
  tạo là viên chức (nhận SignalR), tin kết quả kiểm vẫn gửi cơ quan.
- **Biên bản thu nộp** (`BB_NHANGOI`, `api/v1/submission/registration`, quyền `Receive`): `GET {id}/handover` trả phần tự điền (mã
  đăng ký, cơ quan, `SubmissionNo`, số dòng mục lục, số hồ sơ đã nộp, tổng `Size` gói Hợp lệ đổi KB / MB / GB) + phần đã lưu;
  `PUT {id}/handover` lưu phần viên chức nhập vào `SubmissionRegistration.HandoverJson` (thiếu ô bắt buộc 1004, ghi AuditLog);
  `GET {id}/handover/report` dựng DOCX (`RenderDocx`) mới từ mẫu hiện hành mỗi lần, không lưu tệp, ngày lập là ngày giao nhận; tệp này vào hồ sơ quá trình khi đăng ký không có bản ký ở bước phê duyệt. Không Trực tiếp 1103, chưa có gói Hợp lệ 1102.
- Bẫy: bộ dựng
  in `{{TenTruong}}` cho trường rỗng, nên Ghi chú trống đưa chữ "Không"; đừng sửa bộ dựng vì mọi mẫu dùng chung.

## Tiếp nhận và xử lý nghiệp vụ (TN-E, TT05 Đ23, Đ24)

`SubmissionReceiveService`, `api/v1/submission/receive`, mọi API cần `Function.ThuNop.Receive`. Danh sách lấy đăng ký Chờ tiếp nhận,
Đang xử lý, Đã trình, Hoàn thành (`RECEIVE_STATUSES`); ngoài dải báo không thấy đăng ký.

| API | Việc |
|---|---|
| `GET paging`, `GET {id}/summary` | Danh sách (số hồ sơ Chờ duyệt, hạn phê duyệt, cờ quá hạn, ngày đủ gói lấy từ lịch sử sang Chờ tiếp nhận); 10 thông tin Đ23.1 + số hồ sơ Đạt / Không đạt / chưa đánh giá / trùng chưa quyết |
| `POST {id}/receive` | Chờ tiếp nhận → Đang xử lý (1121), ghi lúc / người tiếp nhận, `ApprovalDeadline` = ngày tiếp nhận + quy tắc `SUBMISSION_PROCESS_APPROVE` (ngày lịch, Đ25.6); báo tài khoản còn hoạt động của cơ quan (Đ23.2) |
| `GET {id}/dossiers`, `GET dossier/{id}/documents` | Hồ sơ Chờ duyệt của lần nộp (cờ trùng, cảnh báo kiểm gói, số văn bản theo kết quả); văn bản kèm trích yếu, số trang, cảnh báo, kết quả |
| `PUT dossier/{id}/documents/review`, `PUT dossier/{id}/review` | Đạt / Không đạt từng văn bản, ghi đè tới khi trình (1125 thiếu lý do, 1130 văn bản lạ); Không đạt cả hồ sơ hoặc bỏ (dòng `DocumentId` null) |
| `POST dossier/{id}/duplicate-decision` | Quyết trùng hồ sơ Chờ duyệt: chỉ ghi lựa chọn (1128 khi không trùng / đã quyết), áp khi phê duyệt; Thêm phụ tố cấp mã ngay qua `ApplySuffixFileCode`. Khoá dòng hồ sơ |
| `GET` / `PUT {id}/report`, `GET {id}/report/file` | Báo cáo Đ24.4 (mẫu `BC_XULY`): số tự tính + phần nhập trong `ReportJson` (số ký hiệu, địa danh, đề xuất); tải DOCX dựng lại mỗi lần |
| `POST {id}/submit` | Đang xử lý → Đã trình: khoá dòng đăng ký, còn trùng chưa quyết 1127, còn chưa đánh giá 1124, thiếu đề xuất với người phê duyệt 1126; báo người có `Registration.View` mà không có `Receive` (Lãnh đạo) sau commit |

- Kết quả hồ sơ: Không tiếp nhận vì trùng → Không đạt, không cần đánh giá văn bản (đánh giá báo 1129); trùng chưa quyết → chưa có kết quả;
  Không đạt cả hồ sơ → Không đạt ngay, miễn đánh giá các văn bản còn lại (vẫn đánh được, lý do văn bản Không đạt ghép thêm); còn văn bản chưa
  đánh giá → chưa có kết quả; có văn bản Không đạt → Không đạt; còn lại Đạt. Lý do trong báo cáo ghép "Văn bản .<số>: <lý do>".
- Cảnh báo của hồ sơ lấy từ `AccessionPackage.WarningsJson`: gói một hồ sơ thì mọi cảnh báo, gói nhiều hồ sơ thì cảnh báo mang tiền tố
  "<mã hồ sơ>: " (`PACKAGE_FOLDER_FORMAT` lúc kiểm gói). Hồ sơ đã thêm phụ tố so theo mã lúc nộp.
- Hồ sơ vẫn Chờ duyệt sau khi trình; áp lựa chọn trùng và đổi trạng thái hồ sơ là việc của bước phê duyệt. Các `GET` xem (summary,
  dossiers, documents, report) mở thêm cho `Function.ThuNop.Approve` để màn Phê duyệt dùng lại, kết quả tính cả khi hồ sơ đã sang Đang lưu / Không tiếp nhận.

> **Tiếp:** [10-3-thu-nop-phe-duyet.md](10-3-thu-nop-phe-duyet.md) — phê duyệt, văn bản phê duyệt, ký số, trả lại hồ sơ không đạt.
