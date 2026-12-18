# Màn Tài liệu lưu trữ (hồ sơ, văn bản, nạp gói, chuyên đề)

> **Phần 4/4** · trước: [03-man-va-ban-chep.md](03-man-va-ban-chep.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-18
> (KHO-N02 FE, tab Lịch sử xử lý của KHO-N07, Chuyên đề của KHO-N09).

## Route, menu, quyền

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/kho/archive/dossier` | Hồ sơ lưu trữ: cây Phông → nhóm + bảng, nút Nạp gói, chip Chờ xử lý trùng | `Menu.BaoQuan.Dossier` hoặc `Function.BaoQuan.Archive.View` |
| `/kho/archive/dossier/:id` | Chi tiết hồ sơ, `?tab=spec \| documents \| events`, `&documentId=` chọn sẵn văn bản | như trên |
| `/kho/archive/dossier/:id/duplicate` | So trùng | như trên |
| `/kho/archive/document` | Văn bản lưu trữ + hộp Lọc theo trường | `Menu.BaoQuan.Document` hoặc `Function.BaoQuan.Archive.View` |
| `/kho/archive/topic` | Chuyên đề: trái danh sách (tên + số hồ sơ), phải chi tiết + bảng hồ sơ tham chiếu (cột Trạng thái, Xem xét hủy tag đỏ) | `Menu.BaoQuan.Topic` hoặc `Function.BaoQuan.Topic.View` |

Nhóm menu "Tài liệu lưu trữ" đứng sau "Tổng quan", mục Chuyên đề ở cuối nhóm. Thêm / sửa / xoá chuyên đề, gắn / bỏ hồ sơ và nút "Thêm vào
chuyên đề" ở phần đầu chi tiết hồ sơ theo `Function.BaoQuan.Topic.Update`. Nút Nạp gói theo `Function.BaoQuan.Archive.Import`; nút Tiếp nhận / Không tiếp nhận
theo `Function.BaoQuan.Archive.Duplicate`. Hằng, URL, trạng thái, toán tử ở `shared/constants/archive.constants.ts`.

## Thành phần

| File | Việc |
|---|---|
| `features/archive/dossier/dossier-list.component` | Cây trải phẳng (mở / đóng theo `expanded`), chọn nhóm cha lấy cả nhóm con (BE lọc); cột Trạng thái chỉ hiện khi lọc khác Đang lưu |
| `dossier-import-dialog` | Chọn phông Mở, cơ quan tự điền + khoá theo phông (sưu tập thì chọn); nhiều ZIP; tải lên có % → theo dõi tác vụ qua SignalR (mất kết nối thì `pollWhileDisconnected`) → bảng kết quả từng ZIP, chi tiết lỗi tách cột Tệp \| Lỗi, khối cảnh báo vàng |
| `dossier-detail` | Phần đầu + 3 tab; Đặc tả lưới 2 cột, danh mục "mã · tên", rỗng "Trống" |
| `dossier-documents` | Danh sách 50 / lần, cuộn gần đáy tải tiếp; văn bản chọn sẵn chưa có thì tải tiếp tới khi gặp; URL PDF tạm lấy mới mỗi lần chọn |
| `dossier-event-tab` | Sự kiện PREMIS (N07): lọc loại, phạm vi; chân ghi "chỉ thêm" + số sự kiện |
| `dossier-duplicate` | Hai mục lục cạnh nhau, dòng `isDifferent` tô vàng; lý do bắt buộc; quyết xong về danh sách |
| `features/archive/document/*` | Cột lấy từ `columns` BE trả; chip điều kiện có dấu x, Xoá lọc; đổi loại văn bản bỏ điều kiện của trường không còn lọc được |
| `features/archive/topic/*` | `topic-page`, `topic-form` (thêm / sửa); `topic-add-dossier-dialog` gọi `archive/dossier/paging` không `fondsId` (toàn kho), chỉ Đang lưu, giữ hồ sơ đã chọn qua các trang trong `Map` riêng; `dossier-topic-dialog` đánh dấu sẵn chuyên đề đang chứa, hồ sơ không Đang lưu chỉ bỏ ra được |
| `shared/components/pdf-viewer` | pdf.js vẽ từng trang ra canvas, phóng / thu 50–300 %, nhận URL hoặc `ArrayBuffer`; dùng lại cho màn sau (N08, N10) |

Thông báo `ARCHIVE_DUPLICATE_PENDING` mở màn so trùng, `ARCHIVE_DISPOSAL_REVIEW` / `ARCHIVE_AIP_FAILED` mở chi tiết hồ sơ, theo
`refId` BE gắn vào tin (`NotificationActionService`).

Lưu ý: ô chọn bị `disable()` thì `FormControl.valid` là false; điều kiện bấm Nạp vào kho kiểm `getRawValue()` của ô cơ quan.

Bẫy: ô chọn tất cả ở đầu `DataTable` (p-table không lazy) thay cả `selection` bằng các dòng trang đang xem, nên chọn qua nhiều trang
mà gắn thẳng `[(selection)]` thì mất các trang trước. Hộp thêm hồ sơ vào chuyên đề giữ `Map` riêng và chỉ cập nhật dòng của trang đang
xem; đừng "sửa" bằng cách gắn thẳng `[(selection)]`.

Bẫy: pdf.js 6.5 (worker `shared/assets/pdf.worker.min.js`) gọi `Uint8Array.prototype.toHex`, Chrome dưới 140 chưa có nên mọi PDF báo
"Không mở được" (lỗi `toHex is not a function`). Màn mẫu chữ ký dùng cùng worker nên cũng vậy. Đừng sửa bằng cách đổi sang iframe;
dùng trình duyệt mới hoặc đổi sang bản `legacy` của pdf.js nếu phải chạy trên trình duyệt cũ.

## Đã kiểm

Ngày 18/12/2026, Chrome 130, FE cổng 4300, kho.be trên LocalDB thử `KHO_DB_N01` + MinIO bucket `kho`, tài khoản quản trị: cây + bảng,
chấm AIP, Đặc tả, Tài liệu (chọn sẵn văn bản từ màn Văn bản, dòng tệp + SHA rút gọn), Lịch sử xử lý, Văn bản lưu trữ + lọc "Trích yếu
chứa" ra chip, Nạp 3 ZIP (2 chờ xử lý trùng, 1 lỗi 4 + 1 cảnh báo), Không tiếp nhận, Tiếp nhận (hồ sơ cũ sang Xem xét hủy), link từ
trang Thông báo.

Chưa kiểm: vẽ PDF (bẫy trên), đăng nhập Viên chức lưu trữ / Lãnh đạo để xem ẩn nút trên trình duyệt (BE đã chặn 403 khi gọi thẳng).
