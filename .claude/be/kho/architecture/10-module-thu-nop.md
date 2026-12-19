# Module Thu nộp (`Module/Submission`)

> **Phần 10/11** · trước: [09-module-su-dung.md](09-module-su-dung.md) · tiếp: [11-module-huy.md](11-module-huy.md) · mục lục: [README.md](README.md). Cập nhật 2026-12-19 (KHO-TN-A đăng ký nộp + xác nhận; KHO-TN-B nộp gói SIP; KHO-TN-D thu nộp trực tiếp).

## Đăng ký nộp

Cơ quan nộp lập đăng ký nộp (TT05 Đ21) kèm mục lục hồ sơ / tài liệu, gửi cho kho; kho trả lại để sửa, đồng ý hoặc từ chối.
Ba bảng ở schema `thunop`, không FK / navigation như mọi entity kho:

| Bảng | Ghi chú |
|---|---|
| `SubmissionRegistration` | Một đăng ký. `Code` unique có lọc (null khi còn nháp); `PaperStatus`, `SubmitMethod` null được vì nháp chỉ cần loại mục lục + năm. Nội dung thống nhất lưu 4 cột riêng `AgreedRequirement`, `AgreedMethod`, `AgreedFromDate`, `AgreedToDate` (thay `AgreementNote` của task) |
| `SubmissionCatalogItem` | Dòng mục lục, `OrderNo` theo thứ tự nhập; `ReviewComment` là ý kiến của kho trên dòng |
| `SubmissionStatusHistory` | Lịch sử chuyển trạng thái chung cho thu nộp (`RefType`, `RefId`, index cả hai). Id `long`, không xoá mềm |

Trạng thái (`SubmissionConst`): 1 Nháp, 2 Chờ xác nhận, 3 Cần sửa mục lục, 4 Đã đồng ý, 5 Đang nộp, 6 Chờ tiếp nhận, 9 Từ chối; 7, 8, 10 để TN-C..E. Cơ quan chỉ
sửa khi Nháp / Cần sửa (`EDITABLE_STATUSES`). Mục lục hồ sơ 8 cột → gói `SIP_hoso`, mục lục tài liệu 6 cột → `SIP_tailieu`.

## Luật chính

- **Ai thấy gì**: người gắn cơ quan (`AgencyUser`) thấy đăng ký của cơ quan mình; có `Registration.View` hoặc `.Review` thấy mọi
  đăng ký trừ nháp; còn lại không thấy gì. Cơ quan ngừng hoạt động thì không lập / gửi được (1002).
- **Gửi** (`{id}/submit`): kiểm đủ ô bắt buộc (1004, nêu tên ô theo điểm TT05), mục lục không rỗng, có văn bản đề nghị PDF. Lần gửi
  đầu cấp mã `NL.<ký hiệu cơ quan>.<năm>.<STT>.<số lần nộp>[.<ký hiệu nộp>]` (đủ 5 thành phần TT05 Đ20.3a, bốn khúc đầu theo ví dụ `NL.BNV.2023.01` của thông tư) và hạn trả lời = hôm nay + N ngày làm việc (lịch nghỉ). Gửi lại sau khi bị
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

Quyền mặc định: Viên chức lưu trữ `View` + `Review`, Lãnh đạo `View`, Cơ quan nộp `Submit`. `Function.ThuNop.Receive` (con của menu Đăng ký) thêm ở TN-B, cấp Viên chức lưu trữ.

## Nộp gói SIP (TN-B, `api/v1/submission/package`)

Đăng ký Đã đồng ý / Đang nộp nhận ZIP; mỗi ZIP một hoặc nhiều thư mục gói (mỗi thư mục có `METS.xml` ngoài `representations/`).
Dùng lại đầu đọc / ghi của nạp gói N02: `ArchivePackageReader.FindPackageRoots` + `ReadAt`, `ArchivePackageWriter` (dựng ngữ cảnh
kiểm, tải PDF, ghi hồ sơ + văn bản + 2 sự kiện PREMIS) dùng chung cho `ArchiveImportService` và `SubmissionPackageService`.

- **Tải lên**: một `Accession` cho mỗi đăng ký (`Accession.RegistrationId`), mỗi ZIP một `AccessionPackage` Đang kiểm (5), cả lượt
  một tác vụ nền `SubmissionPackageCheck` (hàng `import`, khoá `IMPORT_EXCLUSIVE_KEY`). `RequestId` trùng thì trả lượt cũ. Gói
  đầu tiên chuyển đăng ký sang Đang nộp. Lỗi giữa chừng thì xoá mềm các gói vừa tạo và xoá tệp đã lên MinIO.
- **Từ số – Đến số** (tuỳ chọn, theo `OrderNo` mục lục): sai dạng, ngoài mục lục, chồng gói Đang kiểm / Hợp lệ hoặc chồng nhau
  trong lượt thì chặn 1055 ngay lúc tải; khi kiểm, mã trong khoảng mà ZIP thiếu là lỗi gói.
- **Kiểm từng gói** (commit riêng mỗi gói): chỉ `SIP_hoso` (`SIP_tailieu` là lỗi), thời hạn chỉ 01, chặn mức Mật 03, chưa nhận
  `EAD_PIC_` / `EAD_MEDIA_`; mã phải có trong mục lục, không trùng trong ZIP, chưa nộp ở gói hợp lệ khác. Chữ ký số không hợp lệ là
  lỗi, chưa ký / không rõ là cảnh báo; lệch mức tiếp cận / số trang so mục lục là cảnh báo. Gói đạt ghi hồ sơ `Status` Chờ duyệt (5),
  `ArchiveDossier.AccessionPackageId`, `Kind`, `Source`; trùng mã hồ sơ đang lưu thì ghi `DuplicateOf` như N02.
- **Đối chiếu**: mọi mã mục lục đã có trong gói hợp lệ thì đăng ký sang Chờ tiếp nhận, báo người có `Receive`; xong lượt báo cơ quan.
- Xoá gói chỉ khi Lỗi (1052) và đăng ký còn Đã đồng ý / Đang nộp. Watchdog đánh tác vụ hỏng thì gói còn Đang kiểm chuyển Lỗi.
- **Tài liệu kèm theo** (`SubmissionAttachment`, `thunop`): 4 nhóm TT05 Đ22.1a, nhận PDF / DOCX / XLSX (1056), sửa khi trạng thái
  4–7, sau đó chỉ xem (1057). Xem qua presigned URL 10 phút.

| Quyền | Endpoint |
|---|---|
| `Registration.Submit` / `Receive` (TN-D) | `POST {registrationId}`, `DELETE {id}`, `POST {registrationId}/attachments`, `DELETE attachment/{id}` |
| `.Submit` / `.View` / `Receive` | `GET {registrationId}` (gói + đối chiếu + `canUpload`), `GET {registrationId}/attachments`, `GET attachment/{id}/url` |

## Thu nộp trực tiếp (TN-D, TT05 Đ22.2)

- **Nộp hộ**: người không gắn cơ quan mà có `Receive` ghi được gói, xoá gói Lỗi, tải / xoá tài liệu kèm theo của đăng ký đã gửi có
  `SubmitMethod` Trực tiếp; đăng ký Trực tuyến báo 1101. Cơ quan vẫn tự nộp được trên đăng ký Trực tiếp. Gói, tác vụ nền ghi người
  tạo là viên chức (nhận SignalR), tin kết quả kiểm vẫn gửi cơ quan.
- **Biên bản thu nộp** (`BB_NHANGOI`, `api/v1/submission/registration`, quyền `Receive`): `GET {id}/handover` trả phần tự điền (mã
  đăng ký, cơ quan, `SubmissionNo`, số dòng mục lục, số hồ sơ Chờ duyệt, tổng `Size` gói Hợp lệ đổi KB / MB / GB) + phần đã lưu;
  `PUT {id}/handover` lưu phần viên chức nhập vào `SubmissionRegistration.HandoverJson` (thiếu ô bắt buộc 1004, ghi AuditLog);
  `GET {id}/handover/report` dựng DOCX (`RenderDocx`) mới từ mẫu hiện hành mỗi lần, không lưu tệp, ngày lập là ngày tải. Không Trực tiếp 1103, chưa có gói Hợp lệ 1102.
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
- Hồ sơ vẫn Chờ duyệt sau khi trình; áp lựa chọn trùng và đổi trạng thái hồ sơ là việc của bước phê duyệt.

## Mã lỗi

1001–1013 theo task; thêm 1014 (thông tin không hợp lệ: năm ngoài 1900..năm nay, đổi loại mục lục khi có dòng, sai dạng dòng nhập
tay) và 1015 (không tìm thấy dòng mục lục khi ghi ý kiến). TN-B: 1051 trạng thái không cho nộp gói, 1052 gói không xoá được, 1053
không thấy gói, 1054 chỉ nhận ZIP, 1055 khoảng số sai, 1056 tệp kèm theo sai loại, 1057 hết được sửa tài liệu kèm theo. TN-D: 1101 đăng ký Trực tuyến không nộp hộ, 1102 chưa có gói Hợp lệ để lập biên bản,
1103 biên bản chỉ cho đăng ký Trực tiếp. TN-E: 1121–1130 (bảng trên).

Lưu ý: cơ quan nộp không có `Function.BackgroundTask.View`, nên FE theo dõi gói Đang kiểm bằng SignalR (người tạo tác vụ được đẩy)
và tải lại `GET {registrationId}`; đừng gọi `background-task/{id}` từ màn của cơ quan (403).

Lưu ý: presigned URL MinIO trên `minio-api.yna.io.vn` đi qua Cloudflare, chặn User-Agent mặc định của thư viện HTTP (403). Thử bằng
script phải gửi UA trình duyệt; đừng "sửa" bằng cách đổi cấu hình MinIO.
