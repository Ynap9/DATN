# Nghiệp vụ backend sh.be

> Chức năng và luật nghiệp vụ của module `Auth` (người dùng, vai trò, quyền), `Core` (nhật ký hệ thống) và
> `Construction` (loại văn bản, dự án, hồ sơ), `DigitalSignature` (mẫu chữ ký, lô ký), `Packaging` (cấu hình đóng gói TT05), `Operation` (vận hành — nền móng
> Task 9, nhóm nhân viên Task 10, thành viên dự án Task 11, đơn giá và thống kê tiền công Task 12, chia phiếu Task 13) và `Ai` (cửa gọi AI — nhà cung cấp Task 19, prompt OCR Task 21).
> Đối chiếu với code `sh.be` ngày 2026-12-05. Kiến trúc và quy ước code nằm ở [../architecture/README.md](../architecture/README.md).

## Mục lục

| File | Nội dung |
|---|---|
| [01-nguoi-dung.md](01-nguoi-dung.md) | Tạo, sửa hồ sơ, xoá, đổi mật khẩu, gán vai trò, đăng nhập lấy token |
| [02-phan-quyen.md](02-phan-quyen.md) | Cây quyền, luật cấp và kiểm quyền, bảng endpoint → key quyền |
| [03-vai-tro-mac-dinh.md](03-vai-tro-mac-dinh.md) | Vai trò, quyền mặc định, tài khoản khởi tạo, luật tạo / xoá vai trò |
| [04-nhat-ky-he-thong.md](04-nhat-ky-he-thong.md) | Các thao tác được ghi nhật ký và cách đọc nhật ký |
| [05-loai-van-ban.md](05-loai-van-ban.md) | Danh mục loại văn bản (`DocumentType`): CRUD, tên duy nhất, xoá mềm |
| [06-truong-van-ban.md](06-truong-van-ban.md) | Trường của loại văn bản (`DocumentField`): CRUD, `Field` duy nhất, thứ tự tự tăng |
| [07-du-an.md](07-du-an.md) | Dự án (`Project`): CRUD, trạng thái `ProjectConst`, tự tạo Google Sheet khi tạo |
| [08-cau-hinh-du-an.md](08-cau-hinh-du-an.md) | Cấu hình dự án (`ProjectConfig`): CRUD key-value, xác thực tài khoản Google lấy refresh token |
| [09-mau-chu-ky.md](09-mau-chu-ky.md) | Mẫu chữ ký (`Template`): tạo / đổi tên / xoá, ghi cấu hình ký kèm ảnh lên MinIO và toạ độ khối |
| [10-lo-ky.md](10-lo-ky.md) | Lô ký (`SigningBatch`): tạo lô, tải / xoá file PDF, phiên ký, runner 3 chặng, đưa thư plugin, tạm dừng / huỷ, tiến độ, bản ký |
| [11-ho-so-import.md](11-ho-so-import.md) | Hồ sơ (`Submission`, `SubmissionData`): import append / blank / overwrite từ Google Sheet hoặc file Excel (chạy thử ngay, import chạy trong khung tác vụ nền, `import/running`, SignalR `PairImportChanged`), proxy xem file PDF |
| [12-ho-so-kiem-tra.md](12-ho-so-kiem-tra.md) | Hồ sơ: danh sách, lọc, chi tiết, hồ sơ liền kề, đếm, kiểm tra / tái kiểm tra (`SubmissionLog`), lịch sử |
| [13-ho-so-qa.md](13-ho-so-qa.md) | Hồ sơ: QA Đạt / Không đạt, trả lại, `StatusQa` độc lập với `StatusCheck`, lịch sử QA (`SubmissionQaLog`) |
| [14-ho-so-xoa-xuat.md](14-ho-so-xoa-xuat.md) | Hồ sơ: chỉ Admin xoá mềm nhiều hồ sơ (chặn hồ sơ đã kiểm tra, gỡ người giữ, tự vào nghiệm thu), xuất Excel theo bộ lọc, lọc theo người giữ như "Sẽ xuất", trần 500.000 (trả file ngay hoặc chạy trong khung tác vụ nền + link tải, file hết hạn `352`) |
| [15-han-du-an.md](15-han-du-an.md) | Hạn dự án: job Hangfire hằng ngày chuyển `EXPIRED`, mail báo sắp / đã hết hạn chống trùng, lịch sử gửi |
| [16-dong-goi-cau-hinh.md](16-dong-goi-cau-hinh.md) | Đóng gói: 20 schema (5 loại gói × 4 loại metadata), trường đúng thứ tự, luật bắt buộc, 13 nhóm mã, seeder |
| [17-thong-ke-qa.md](17-thong-ke-qa.md) | Thống kê QA: 1 văn bản = 1 lượt, người nhập theo lịch sử kiểm tra, tỉ lệ đúng theo ô tính tiền, theo trường / người nhập, dòng thời gian, tiến độ kiểm / QA đạt theo ngày (Task 46A) |
| [18-qa-cham-mau.md](18-qa-cham-mau.md) | Chấm mẫu QA: bật theo dự án, cấu hình % mẫu (mặc định 30%) + ngưỡng 50%, phân QA theo người nhập, công thức cỡ mẫu, điểm móc thuật toán, bảng `SubmissionUser` |
| [19-nhom-nhan-vien.md](19-nhom-nhan-vien.md) | Nhóm nhân viên (Operation): nhóm thuần `Data` hoặc `QA` suy từ role thành viên, Leader chỉ thấy nhóm mình (`801`), 8 API |
| [20-ai-nha-cung-cap.md](20-ai-nha-cung-cap.md) | Module Ai: 5 bảng nền móng, nhà cung cấp AI (`AiProvider`) với 12 luật R1–R12, key mã hoá + SHA-256, tải key file JSON, 8 API, lỗi `901`–`907`; model AI (Task 117): 5 API, luật M1–M9, lỗi `915`–`917` |
| [21-thanh-vien-du-an.md](21-thanh-vien-du-an.md) | Thành viên dự án (Operation): Leader quản lý cả cặp (mọi Data / QA), thêm hàng loạt có bỏ qua, gỡ = tự thu hồi văn bản chưa làm, 6 API |
| [22-nghiem-thu-du-an.md](22-nghiem-thu-du-an.md) | Nghiệm thu dự án: `DOING` → `ACCEPTING` → `DONE`, tự chuyển khi văn bản cuối QA đạt (không QA: được kiểm), Admin cho phép khi chưa đủ (lý do tuỳ chọn, reopen bắt buộc), khoá import, tổng hợp + audit, lỗi `340`–`342` |
| [23-chia-phieu.md](23-chia-phieu.md) | Chia phiếu (Operation): cây Hộp → Hồ sơ 2 chế độ Data / QA, giao phiếu nhập liệu, QA phụ trách nút + đợt QA, khoá chống đua, phiếu của tôi, 6 API (thu hồi / chuyển ở 26) |
| [24-don-gia-tien-cong.md](24-don-gia-tien-cong.md) | Đơn giá trên thành viên (công ty / thực nhận, Admin và Leader), thống kê tiền công Data / QA, ai thấy giá nào, cache khối lượng 60 giây |
| [25-xoa-du-an-danh-sach-cap.md](25-xoa-du-an-danh-sach-cap.md) | Admin xoá mềm dự án kèm 16 bảng phụ thuộc (cùng mốc, đổi tên Google Sheet), chặn xoá loại văn bản đang dùng `346`, paging theo cặp dự án – loại văn bản theo vai trò người gọi |
| [26-thu-hoi-chuyen-phieu.md](26-thu-hoi-chuyen-phieu.md) | Thu hồi / chuyển phiếu nhập liệu (chỉ văn bản chưa kiểm) và phụ trách QA (văn bản chưa đạt, gộp vào phụ trách sẵn có), chống đua `UPDLOCK`, danh sách phiếu, chặn QA dự án không QA `345` |
| [27-ai-prompt.md](27-ai-prompt.md) | Prompt OCR theo metadata (Ai): prompt chung + từng trường OCR, nháp → xuất bản → lưu trữ, khôi phục thành nháp mới, cảnh báo trường lệch, khuôn ghép prompt, 7 API, lỗi `908`–`913` |
| [28-van-ban-dang-lam.md](28-van-ban-dang-lam.md) | Hồ sơ (Task 42A): văn bản người gọi lưu / chấm QA gần nhất còn mở được (`latest-working`), lọc trường trống `isEmpty1` / `isEmpty2` cho 11 API bộ lọc chung |
| [29-xuat-google-sheet.md](29-xuat-google-sheet.md) | Hồ sơ (Task 56A): xuất bảng hồ sơ vào tab có sẵn của Google Sheet bằng Gmail đã kết nối, chạy trong khung tác vụ nền như xuất Excel (khoá theo tab `212`), chặn Sheet đồng bộ của dự án |
| [30-import-ghep-truong.md](30-import-ghep-truong.md) | Import (Task 63A): đọc đúng link Sheet gửi lên (chặn Sheet dự án khác), 3 API `sheet-headers` / `field-mapping/match` / lưu ghép trường theo dự án + loại, bắt buộc ghép đủ, `startColumn`, chữ "null" / "undefined" là dữ liệu, ghi đè đọc đúng cột đã ghép, đọc lại ghép sau khoá, đếm chạy thử đúng số ghi |
| [31-nang-suat-theo-nguoi.md](31-nang-suat-theo-nguoi.md) | Hồ sơ (Task 70): `GET progress-stats/users` — sản lượng theo người nhập (Data + QA) trong khoảng ngày, không phụ thuộc QA; người được tính là người bấm hoặc người đang giữ, dòng "Không gắn người"; số có thể lệch tiền công (cố ý) |
| [32-dong-goi-phien-kiem.md](32-dong-goi-phien-kiem.md) | Đóng gói (Task 65): phiên tải thư mục, soi file (SHA-256, chữ ký, PDF/A), ghép cột Excel mờ, gom file vào gói, kiểm giá trị ô, job kiểm + job dọn 7 ngày, 7 API, lỗi `704`–`709` |
| [33-dong-goi-dung-goi.md](33-dong-goi-dung-goi.md) | Đóng gói (Task 66): dựng mỗi gói không lỗi thành 1 ZIP TT05 (METS, EAD, 8 schemas, PREMIS cho AIP / DIP), job chạy nền, 3 API, cơ quan lưu trữ, khuôn byte gói mẫu, lỗi `710`–`713` |
| [34-danh-muc-truong.md](34-danh-muc-truong.md) | Trường kiểu danh mục (Task 75): danh mục theo metadata (bảng `DocumentEnum`), 4 API `document-type/{id}/enum`, trường `enum`, `enumValues` ở văn bản, dòng "Chỉ chọn một trong" của prompt OCR, `outOfEnum` khi chạy thử import, lỗi `350`–`351` |
| [35-bang-gop-theo-ho-so.md](35-bang-gop-theo-ho-so.md) | Bảng gộp theo hồ sơ (Task 76): `includeProfileSummary` thêm sheet Excel / tab Google "Gom hồ sơ" (mục lục hồ sơ TT05), luật nhóm Hộp + Hồ sơ, đọc ngày / số, cột lấy từ trường, chặn tab chính trùng tên |
| [36-chia-nhieu-nguoi.md](36-chia-nhieu-nguoi.md) | Chia nhiều người (Task 84A): chia văn bản chưa giao của cặp cho tối đa 50 người theo văn bản / hộp / hồ sơ, theo tiến độ (Task 149, chỉ Data: năng suất từ nhật ký kiểm + tồn, LPT) / chia đều / tuần tự / xoay vòng / nhập tay, trần 10.000, tránh 331 theo từng văn bản, đợt QA, mã xem trước, lỗi `827` |
| [36-tac-vu-nen.md](36-tac-vu-nen.md) | Core (Task 90): khung tác vụ nền `core.BackgroundTask` — job chung chọn handler theo `Kind`, chống trùng `requestId` / `ExclusiveKey` (`212`), thử lại lỗi tạm thời 30 giây / 2 phút / 5 phút, tiến độ + SignalR `BackgroundTaskUpdated`, watchdog, dọn 30 ngày, API `core/background-task` (Admin + Leader dự án, `213`), Kind kiểm thử `DEV_DELAY`; Task 92: chốt Thành công cùng transaction của handler (`215`), Kind `SUBMISSION_IMPORT`; Task 93: Kind `SUBMISSION_EXPORT_EXCEL` / `SUBMISSION_EXPORT_SHEET` |
| [37-thong-bao.md](37-thong-bao.md) | Core (Task 91): thông báo theo vai trò `core.UserNotification` — `NotifyAsync` ghi scope riêng (lỗi chỉ log), câu Leader / Admin khác Data / QA, gom tin 10 phút, báo kết thúc tác vụ nền, tổng hợp QA trả lại 17:30 cho Leader, các điểm nghiệp vụ (QA trả lại, nghiệm thu, hạn, import bắt đầu, phiếu, thành viên), dọn 30 ngày, 5 API "của tôi" (`214`), SignalR `NotificationCreated` / `NotificationRead` |
| [38-kiem-tron-luong-demo.md](38-kiem-tron-luong-demo.md) | Task 108: kết quả chạy trọn nghiệp vụ 4 vai trò trên DB demo (dự án có / không QA, menu, nghiệm thu, tiền công, xuất, đóng gói) và các ghi nhận |
| [39-trang-chu-theo-vai.md](39-trang-chu-theo-vai.md) | Vận hành (Task 85): 4 API trang chủ Admin / Leader / Data / QA, key `Function.Operation.Dashboard.View`, 5 nhóm trạng thái văn bản cộng bằng tổng, tiến độ + ETA, kỳ trước, QA đạt lần đầu, trường sai nhiều, tiền theo luật tiền công, cảnh báo |
| [40-thu-hoi-token.md](40-thu-hoi-token.md) | Auth (Task 115 / 116): thu hồi access token bằng Redis — khoá theo `jti` và theo người dùng (luật `iat`), bản sao RAM + pub/sub + đồng bộ 5 phút, Redis sập vẫn chạy, điểm phát sự kiện (đăng xuất, xoá, đổi mật khẩu, đổi vai trò), biên bản kiểm 2 instance và số đo độ trễ |
| [41-chi-phi.md](41-chi-phi.md) | Vận hành (Task 112): 5 API màn Chi phí của Admin — tổng, theo dự án, chi tiết dự án (kèm dòng Không gắn người), theo người, chi tiết người; dự án Hết hạn liệt kê nhưng không tính tiền, 4 tổng bằng nhau với trang chủ Admin |
| [42-ai-chi-phi-ocr.md](42-ai-chi-phi-ocr.md) | Ai: giảm chi phí khi gọi OCR — công thức chi phí, số đo token, thứ tự áp dụng, đọc bằng server nhóm trước rồi mới tới API trả phí, chặn trần token (nghiên cứu) |
| [43-ai-cau-hinh-du-an.md](43-ai-cau-hinh-du-an.md) | Ai: API cấu hình AI theo dự án + loại văn bản, đọc thử OCR một văn bản, hạn mức token theo dự án, luật khi lưu, biên bản chạy thật |
| [44-ai-ocr-ca-du-an.md](44-ai-ocr-ca-du-an.md) | Ai: OCR cả dự án ghi vào dữ liệu văn bản (Kind `AI_OCR_PROJECT`, queue `ai-ocr`), văn bản đã sửa Ghi đè / Bỏ qua, bộ điều phối Redis (chỗ, lời gọi / phút, giữ chỗ token, hàng chờ FIFO), Redis sập thì sao, biên bản chạy thật |
| [45-giai-phong-kho-luu-tru.md](45-giai-phong-kho-luu-tru.md) | Construction: giải phóng kho (xoá PDF gốc của văn bản đã ký, Kind `PROJECT_STORAGE_RELEASE`), trạng thái Lưu trữ chỉ Admin thao tác, đọc bản ký thay bản gốc, mã `370`–`373` |

## Thuật ngữ

| Thuật ngữ | Nghĩa trong code |
|---|---|
| User (`AppUser`) | Tài khoản đăng nhập, kế thừa `IdentityUser`, có `FullName` |
| Role (`Role`) | Vai trò, gom quyền; một user có thể có nhiều vai trò |
| Permission (`Permission`) | Một node trong cây quyền, định danh bằng `Key` (chuỗi, ví dụ `Function.Auth.Role.Create`) |
| RolePermission | Quyền đã gán cho một vai trò; khoá ghép `(RoleId, PermissionKey)` |
| UserRole | Vai trò đã gán cho một user; khoá ghép `(UserId, RoleId)` |
| AuditLog | Bản ghi nhật ký một thao tác nghiệp vụ |
| SuperAdmin | Vai trò đặc biệt: bỏ qua mọi kiểm tra quyền |
| Xoá mềm | `Deleted = true`; bản ghi bị global query filter ẩn đi |
| Hồ sơ (`Submission`) | Một file số hoá = một dòng Google Sheet; khoá `FileName + Hồ sơ + Hộp` trong dự án + loại văn bản |

## Ba quy tắc xuyên suốt

- Mọi thao tác ghi đều tạo `AuditLog` **trong cùng transaction** với thay đổi dữ liệu (xem [04-nhat-ky-he-thong.md](04-nhat-ky-he-thong.md)).
- Lỗi nghiệp vụ trả về HTTP 200 với `ApiResponse.Status = 0` và mã trong dải `101`–`109` (Auth), `201`–`215` (Core), `301`–`373` (Construction, bỏ `363`–`369`), `601`–`652` (DigitalSignature, bỏ `639`), `701`–`713` (Packaging), `801`–`827` (Operation, bỏ `810`, `814`, `822`) hoặc `901`–`921` (Ai).
- Thời gian thao tác lấy theo giờ Việt Nam, người thao tác lấy từ token đăng nhập.

Route trong các file nghiệp vụ viết rút gọn `api/<module>/...`; route thật có version: `api/v1/<module>/...` (từ 2026-10-20,
xem [../architecture/01-api.md](../architecture/01-api.md#version-api)). Riêng `/connect/token`, `/connect/authorize` không có version.

## Giới hạn đã biết

Các giới hạn và bẫy nằm ngay trong từng file, đánh dấu `Lưu ý:`. Chưa có chức năng nào trong module này bị đánh dấu là "đã sửa";
mọi thay đổi hành vi đều cần hỏi trước vì ảnh hưởng tới FE và dữ liệu đang chạy.

> **Tiếp:** [01-nguoi-dung.md](01-nguoi-dung.md) — vòng đời tài khoản người dùng.
