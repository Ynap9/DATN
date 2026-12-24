# Module sử dụng: đăng ký độc giả

> **Phần 12** · trước: [11-2-huy-de-nghi.md](11-2-huy-de-nghi.md) · tiếp: [13-module-phieu-yeu-cau.md](13-module-phieu-yeu-cau.md) · liên quan: [09-module-su-dung.md](09-module-su-dung.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-20 (KHO-KT-A).

Người ngoài tự đăng ký sử dụng tài liệu (TT05 Đ35.2, mẫu TT06 PL V). Viên chức phục vụ độc giả duyệt thì cấp tài khoản vai trò
`DocGia`. Bảng `sudung.Reader`, service `ReaderService`, route `api/v1/usage/reader`, hằng `ReaderConst`.

## Trạng thái và hai trục

| Trạng thái | Nghĩa |
|---|---|
| 1 Chờ duyệt | Vừa gửi. Hạn duyệt = ngày gửi + `READER_ACCOUNT_ISSUE` ngày làm việc (`IWorkingDayService.AddWorkingDays`) |
| 2 Đã duyệt | Đã cấp tài khoản, `Reader.UserId` trỏ tới tài khoản |
| 3 Từ chối | Bắt buộc lý do, có gửi mail lý do. Muốn đăng ký lại thì gửi đơn mới |

- Trục trong nước / nước ngoài lấy từ quốc tịch (`IsVietnamese`).
- Trục nội bộ / bên ngoài do viên chức chọn lúc duyệt, mặc định Bên ngoài, sửa được về sau.
- `ArchiveSearchService.FindCurrentReaderScope()` đọc hai trục từ đơn Đã duyệt của tài khoản đang tra cứu. Tài khoản có nhiều đơn
  thì lấy đơn mới nhất.
- Mỗi lần đổi trạng thái ghi một dòng `thunop.SubmissionStatusHistory` với `RefType = "Reader"`. Theo dõi hạn ([16](16-module-theo-doi-han.md)) đọc hạn từ `Reader.Deadline`.

## API

| Route | Quyền | Việc |
|---|---|---|
| `POST register` (multipart) | `[AllowAnonymous]` | Gửi đơn, tệp kèm theo tuỳ chọn (PDF / JPG / PNG ≤ 10 MB, có kiểm chữ ký đầu tệp). Mỗi IP tối đa 10 lượt / giờ, quá thì `3114` (đếm trong bộ nhớ, khởi động lại là đếm lại; sau reverse proxy phải khai `ForwardedHeaders:KnownProxies`, không thì mọi người chung một IP của proxy) |
| `GET` / `GET {id}` | `Reader.View` hoặc `.Approve` | Danh sách (lọc trạng thái, từ khoá tên / số định danh / email, cờ `IsOverdue`, cơ quan công tác); chi tiết kèm lịch sử |
| `GET {id}/attachment-url` | `Reader.View` hoặc `.Approve` | Link tạm 10 phút tới tệp kèm theo |
| `POST {id}/approve` | `Reader.Approve` | Chọn trục, cấp tài khoản |
| `POST {id}/reject` | `Reader.Approve` | Lý do bắt buộc, gửi mail |
| `PUT {id}` | `Reader.Approve` | Sửa thông tin khai báo và trục (đơn Chờ duyệt / Đã duyệt) |

## Luật đáng nhớ

- **Chống trùng ngay lúc gửi đơn.** Các điều kiện chặn:
  - số định danh đang có đơn Chờ duyệt hoặc Đã duyệt (`3102`);
  - số định danh trùng tên đăng nhập của tài khoản đã có (`3109`);
  - email trùng tài khoản khác hoặc đơn còn hiệu lực (`3108`).

  Nhờ vậy đơn được duyệt luôn tạo được tài khoản. Chỉ mục lọc `IX_Reader_IdentityNo_Active` (Status 1, 2) chặn hai đơn gửi cùng lúc.
  Đơn Từ chối không giữ chỗ.
- **Duyệt.** Tên đăng nhập là số định danh (cắt khoảng trắng, viết hoa, chỉ chữ và số). Mật khẩu ngẫu nhiên do
  `UserService.Create(dto, removeWhenMailFails: true)` sinh, gửi mail **sau** commit. Khác `AgencyService.CreateAccount`:
  - mail lỗi: xoá hẳn tài khoản vừa tạo, đơn giữ Chờ duyệt, trả `111` để viên chức duyệt lại khi mail chạy;
  - ghi đơn lỗi: `ChangeTracker.Clear()` rồi xoá tài khoản vừa tạo.
  Lưu ý: phải xoá cứng, xoá mềm thì tên đăng nhập (số định danh) bị giữ và đơn không duyệt lại được. Không gửi mail trước commit để hoàn
  tác bằng transaction: SMTP chậm sẽ giữ khoá bảng người dùng.
- **Từ chối** lưu trước, rồi gửi mail `IMailExternal.SendAsync`; lý do đã `HtmlEncode`. Mail lỗi thì đơn vẫn Từ chối và trả `3110`.
- **Sửa đơn Đã duyệt** đồng bộ họ tên, email (cả `NormalizedEmail`) và điện thoại sang tài khoản trong cùng một `SaveChanges`.
  Đơn đã có tài khoản thì không đổi được số định danh (`3112`), vì đó là tên đăng nhập.
- Tệp kèm theo được tải lên trước khi ghi DB, ở key `usage/reader/<guid><đuôi>`. Ghi lỗi thì xoá tệp.
- Thông báo `READER_REGISTERED` gửi sau commit tới người có `Reader.Approve` (tính cả quyền cấp qua key cha) và SuperAdmin.

Lưu ý: route đăng ký chưa có giới hạn tần suất (rate limit). Ai cũng gửi được nhiều đơn rác, kèm tệp tới 10 MB mỗi đơn. Đây là việc
cần làm trước khi đưa lên mạng thật.

Lưu ý: vì kiểm trùng ngay lúc đăng ký, người chưa đăng nhập có thể gõ thử số CCCD hoặc email để biết đã có đơn hay tài khoản chưa
(phân biệt qua `3102` / `3108` / `3109`). Muốn chặn kiểu dò này thì gộp ba mã thành một câu chung, và báo chi tiết cho viên chức lúc duyệt.

Bẫy: khi duyệt, nếu đã tạo tài khoản mà ghi đơn lỗi, code gọi `UserService.Delete` để xoá tài khoản vừa tạo. Hàm này chỉ xoá mềm,
nên tên đăng nhập (chính là số định danh) vẫn bị giữ, và đơn đó không duyệt lại được nữa (báo `3109`). Ca này hiếm vì phải lỗi DB đúng
lúc đó. Đừng sửa bằng cách bỏ qua tài khoản đã xoá ở `EnsureUserNameAvailable`, vì `UserService.Create` vẫn chặn tên trùng.
Muốn gỡ hẳn thì phải thêm cách xoá cứng tài khoản vừa tạo trong module Auth.

Bẫy: `ApplyInfo` gán thẳng vào entity đang được theo dõi trước khi kiểm trùng. Nếu kiểm trùng ném lỗi giữa chừng mà cùng scope gọi
`Update` lần nữa, thì sẽ đọc lại entity đã bị sửa dở. Trong HTTP mỗi request một scope nên không gặp. Viết harness thì mỗi ca dùng
một scope riêng.

Mã lỗi: 3101 không thấy, 3102 số định danh đang có đơn, 3103 không còn Chờ duyệt, 3104 thiếu lý do từ chối, 3105 tệp kèm theo sai,
3106 thiếu ô bắt buộc, 3107 giá trị sai, 3108 email đã dùng, 3109 số định danh trùng tên đăng nhập, 3110 mail từ chối lỗi,
3111 đơn Từ chối không sửa được, 3112 không đổi số định danh của độc giả đã có tài khoản, 3113 không có tệp kèm theo.
