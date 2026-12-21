# Thu nộp: hồ sơ quá trình, báo cáo, nguồn nộp đến hạn

> **Phần 10.4/4 của module Thu nộp** · trước: [10-3-thu-nop-phe-duyet.md](10-3-thu-nop-phe-duyet.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-21 (KHO-TN-G, TT05 Đ20.2 + Đ25, NĐ 113 Đ17.7).

## Hồ sơ quá trình (`SubmissionDossierService`, `api/v1/submission/process-dossier`)

Mọi API cần `Function.ThuNop.Receive`; hai API xem (`{id}`, `{id}/file`) mở thêm cho `Function.ThuNop.Approve` và `Function.ThuNop.Report.View`
(cấp mặc định cho `CoQuanQuanLyNhaNuoc`). Chỉ cho đăng ký **Hoàn thành** (khác thì 1221). Người chỉ có `Report.View` chỉ xem được đăng ký kho đã
gửi báo cáo (`ReportedDate` có giá trị), chưa gửi thì 1224.

| API | Việc |
|---|---|
| `GET {id}` | Thông tin đăng ký, ngày gửi báo cáo, `Steps` (lịch sử trạng thái + mốc lưu trữ ký / cơ quan nộp ký từng văn bản), danh sách tệp kèm ngày |
| `GET {id}/file?group=&refId=` | Tải một tệp; `refId` là id văn bản / tài liệu kèm theo, nhóm khác để trống. Không có thì 1223 |
| `GET {id}/zip` · `POST {id}/zip` | Xem / yêu cầu nén ZIP hồ sơ quá trình (Kind `SUBMISSION_PROCESS_ZIP`) |
| `POST {id}/report` | Gửi báo cáo kết quả thu nộp cho cơ quan quản lý nhà nước |

- 5 nhóm tệp (`SubmissionDossierConst`): mục lục đăng ký (Excel), báo cáo xử lý nghiệp vụ (DOCX, ngày lập là ngày trình), 5 văn bản phê duyệt (bản tốt nhất: cơ quan đã ký > kho đã ký > bản sinh > "chưa sinh"),
  văn bản đề nghị của đăng ký, tài liệu kèm theo. **Không** gồm gói SIP và ZIP trả lại.
- Mục lục và báo cáo không lưu tệp, dựng lại lúc tải và lúc nén. Dựng mục lục qua `BuildCatalogFile` chứ không qua `ExportCatalog`: hàm sau xét
  phạm vi theo người đăng nhập, tác vụ nền không có người đăng nhập nên sẽ báo không tìm thấy đăng ký.
- ZIP: thư mục `01_VanBanPheDuyet` / `02_VanBanDeNghi` / `03_TaiLieuKemTheo` / `04_MucLucDangKy` / `05_BaoCaoXuLy` + `00_MucLuc.pdf` (bảng tệp + trang lịch sử, ghép bằng
  `RenderList` + `Merge`). Mỗi lần bấm dựng lại; đang chờ / chạy thì chỉ trả trạng thái; dựng xong xoá ZIP cũ trên MinIO.
- Tên tệp trong ZIP dùng chung `MinutesFileName` / `SafeEntryName` / `UniqueName` (internal) của `SubmissionApprovalService`.

## Báo cáo cho cơ quan quản lý nhà nước (C2)

- Người nhận: mọi tài khoản vai trò `CoQuanQuanLyNhaNuoc` chưa xoá, không bị khoá; không có ai thì 1222, không ghi gì.
- Ghi `SubmissionRegistration.ReportedDate` + AuditLog "Báo cáo thu nộp", rồi chuông `SUBMISSION_REPORTED` (cơ quan, số / ngày quyết định,
  số hồ sơ vào kho / không đạt từ `FindDossierResults`) và mail HTML kèm link `AppUrl/kho/submission/report/{id}` (màn chỉ xem hồ sơ quá trình). Gửi lại được, ghi ngày mới.
- Mail lỗi chỉ ghi log, kết quả trả `RecipientCount` / `MailSentCount`.

## Nguồn nộp đến hạn (`SubmissionDueService`, `GET api/v1/submission/due/paging`, `/export`)

Quyền `Function.ThuNop.Due.View` (Viên chức lưu trữ). Mỗi cơ quan **đang hoạt động** một dòng:

- Năm cần nộp = năm sau `CurrentArchiveYear` lớn nhất của đăng ký **đã gửi** (`FirstSubmittedDate` có), **không bị từ chối**; chưa có thì
  năm nay − `SUBMISSION_HISTORICAL_DEADLINE_YEARS`. Hạn = 31/12 của (năm cần nộp + số năm đó).
- Trạng thái: Quá hạn / Đến hạn trong n tháng (`SUBMISSION_DEADLINE_WARNING`) / Đã có đăng ký (đăng ký gần nhất chưa Hoàn thành) / Chưa đến hạn
  (đã Hoàn thành). Sắp theo đúng thứ tự đó, hạn gần trước. Job nhắc chỉ lấy hai trạng thái đầu.
- `/export`: Excel 7 cột như bảng, mọi dòng khớp bộ lọc; cột Đăng ký chỉ có mã khi Đã có đăng ký.
- Lọc `status`, tìm `keyword` theo mã / tên, phân trang trong bộ nhớ (số cơ quan nhỏ). `FindDueAgencies(today)` dùng chung cho job.

## Job nhắc đầu tháng (`SubmissionDueJob` → `RemindDue`)

Cron `BackgroundJob:Jobs:SubmissionDue` (mặc định `0 7 1 * *`, giờ VN), id `submission-due-remind`.

- Nhắc cơ quan Quá hạn / Đến hạn **một lần mỗi kỳ**: `Agency.LastDueRemindedDate` null hoặc trước (hạn − số tháng cảnh báo). Quá hạn đã nhắc
  thì không nhắc lại hằng tháng.
- Cơ quan: chuông `SUBMISSION_DUE_REMINDED` cho tài khoản chưa xoá, không khoá; mail tới email từng tài khoản + `Agency.Email`, bỏ trùng
  không phân biệt hoa thường. Ghi ngày nhắc ngay sau khi gửi từng cơ quan (job chết giữa chừng không nhắc trùng cơ quan đã xong).
- Viên chức có `Due.View`: một chuông gộp `SUBMISSION_DUE_SUMMARY` (tối đa 10 tên) + một mail gộp. Một dòng AuditLog mỗi lượt có nhắc.

## Mã lỗi TN-G

1221 chỉ đăng ký Hoàn thành, 1222 chưa có tài khoản cơ quan quản lý nhà nước, 1223 không có tệp trong hồ sơ quá trình, 1224 kho chưa gửi báo cáo (người chỉ có `Report.View`). Dải 1221–1239.
