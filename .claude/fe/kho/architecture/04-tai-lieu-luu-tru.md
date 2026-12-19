# Màn Tài liệu lưu trữ (phông, hồ sơ, văn bản, nạp gói, sửa đặc tả, chuyên đề)

> **Phần 4/6** · trước: [03-man-va-ban-chep.md](03-man-va-ban-chep.md) · mục lục: [README.md](README.md) · tiếp: [05-kiem-tra-tai-lieu.md](05-kiem-tra-tai-lieu.md). Đối chiếu code 2026-12-18
> (KHO-N02 FE + tab Lịch sử xử lý của KHO-N07 + sửa đặc tả, Lịch sử sửa của KHO-N03 + Chuyên đề của KHO-N09 + Phông của KHO-N06).

## Route, menu, quyền

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/kho/archive/fonds` | Phông lưu trữ: tìm + lọc loại / cơ quan / trạng thái, thời gian tài liệu và số hồ sơ BE tự tính | `Menu.BaoQuan.Fonds` + `Function.BaoQuan.Fonds.View` |
| `/kho/archive/fonds/:id` | Chi tiết phông, `?tab=agencyHistory \| fondsHistory \| classification \| valuationGuide \| accessions` (mặc định `classification`) | như trên |
| `/kho/archive/dossier` | Hồ sơ lưu trữ: cây Phông → nhóm + bảng, nút Nạp gói, chip Chờ xử lý trùng | `Menu.BaoQuan.Dossier` hoặc `Function.BaoQuan.Archive.View` |
| `/kho/archive/dossier/:id` | Chi tiết hồ sơ, `?tab=spec \| documents \| events \| edit-logs`, `&documentId=` chọn sẵn văn bản | như trên |
| `/kho/archive/dossier/:id/duplicate` | So trùng | như trên |
| `/kho/archive/document` | Văn bản lưu trữ + hộp Lọc theo trường | `Menu.BaoQuan.Document` hoặc `Function.BaoQuan.Archive.View` |
| `/kho/archive/document/:id` | Sửa đặc tả văn bản (mở từ tab Tài liệu) | menu Hồ sơ, menu Văn bản hoặc `Function.BaoQuan.Archive.View` |
| `/kho/archive/topic` | Chuyên đề: trái danh sách (tên + số hồ sơ), phải chi tiết + bảng hồ sơ tham chiếu (cột Trạng thái, Xem xét hủy tag đỏ) | `Menu.BaoQuan.Topic` hoặc `Function.BaoQuan.Topic.View` |

Nhóm menu "Tài liệu lưu trữ" đứng sau "Tổng quan", mục Phông lưu trữ đầu nhóm, Chuyên đề cuối nhóm. Thêm / sửa / đóng phông, đổi kiểu phân loại, sửa
cây nhóm theo `Function.BaoQuan.Fonds.Update`. Nút Nạp gói theo `Function.BaoQuan.Archive.Import`; ba nút quyết trùng
theo `Function.BaoQuan.Archive.Duplicate`. Ô lọc trạng thái hồ sơ chỉ hiện khi có `Function.BaoQuan.ArchiveInternal.View`; thiếu thì chỉ xem hồ sơ Đang lưu. Sửa đặc tả, Khôi phục, Cập nhật AIP theo `Function.BaoQuan.Archive.Update` và hồ sơ
Đang lưu; thiếu một trong hai thì ẩn nút, màn văn bản chỉ đọc. Thêm / sửa / xoá chuyên đề, gắn / bỏ hồ sơ và nút "Thêm vào
chuyên đề" ở phần đầu chi tiết hồ sơ theo `Function.BaoQuan.Topic.Update`. Hằng, URL, trạng thái, toán tử ở `shared/constants/archive.constants.ts`.

## Thành phần

| File | Việc |
|---|---|
| `features/archive/fonds/fonds-list.component` | Cột Thời gian tài liệu là `fonds-year-cell` (chưa có hồ sơ thì chữ mờ); bộ lọc cơ quan tải cả cơ quan Ngừng nộp; thêm xong mở chi tiết phông mới |
| `fonds-form-dialog` | Thêm / sửa: Sưu tập tắt ô cơ quan; thêm chỉ cơ quan Đang hoạt động, sửa tải cả Ngừng nộp; Kiểu phân loại chọn khi thêm, khi sửa khoá; Mã, Loại, Cơ quan hình thành khoá khi `hasAccession`; Ngôn ngữ chọn nhiều từ `GET archive/fonds/languages`, gửi chuỗi mã cách dấu phẩy |
| `fonds-detail` | Phần đầu (đặc tả, số "(tự tính)", khối Đóng phông khi đã đóng) + 5 tab; 3 tab mô tả dùng `fonds-empty-tab` (đợt nền chưa có thu nộp) |
| `fonds-group-tree` | Kiểu phân loại lưu ngay khi đổi (lỗi thì trả ô về cũ); cây trải phẳng thụt lề theo cấp (`fonds-group-name-cell`), menu Thêm nhóm con (ẩn ở cấp 3) / Sửa tên / Lên / Xuống / Xoá, nhóm hệ thống không có thao tác; số nhóm không tính Chưa phân loại (như BE `groupCount`) |
| `fonds-close-dialog`, `fonds-group-form-dialog`, `fonds-accession-tab` | Đóng phông (ngày mặc định hôm nay, lý do bắt buộc, hỏi lại "Đóng rồi không mở lại được"); thêm / đổi tên nhóm; bảng Các lần nộp từ `archive/import/by-fonds/{id}` |
| `features/archive/dossier/dossier-list.component` | Cây trải phẳng (mở / đóng theo `expanded`), chọn nhóm cha lấy cả nhóm con (BE lọc); cột Trạng thái chỉ hiện khi lọc khác Đang lưu; có quyền sửa và đứng ở một phông thì có ô chọn (giữ qua trang nhờ `selectionPageOnly`, chỉ hồ sơ Đang lưu, đổi nút cây thì bỏ chọn) + nút "Chuyển nhóm (n)" |
| `dossier-move-group-dialog` | Chuyển nhóm phân loại: cây nhóm của phông kèm số hồ sơ, nhóm còn nhóm con không chọn được, mọi hồ sơ đã ở nhóm đích thì khoá Chuyển; lý do bắt buộc; xong nơi mở tải lại |
| `dossier-import-dialog` | Chọn phông Mở, cơ quan tự điền + khoá theo phông (sưu tập thì chọn); nhiều ZIP; tải lên có % → theo dõi tác vụ qua SignalR (mất kết nối thì `pollWhileDisconnected`) → bảng kết quả từng ZIP, chi tiết lỗi tách cột Tệp \| Lỗi, khối cảnh báo vàng |
| `dossier-detail` | Phần đầu + 4 tab; Đặc tả lưới 2 cột, danh mục "mã · tên", rỗng "Trống", dòng "Sửa lần cuối … · n lần sửa"; nút Chuyển nhóm (cùng hộp, xong tải lại cả tab Lịch sử sửa); nút Cập nhật AIP khi `aipOutdated` → hỏi → theo dõi tác vụ (SignalR, mất kết nối thì hỏi lại) → xong tải lại phần đầu |
| `dossier-documents` | Danh sách 50 / lần, cuộn gần đáy tải tiếp; văn bản chọn sẵn chưa có thì tải tiếp tới khi gặp; URL PDF tạm lấy mới mỗi lần chọn; dấu "Tệp có ở nhiều hồ sơ" / "Hồ sơ gốc" (một lần gọi `file-link/dossier/{id}`) dưới dòng ngày và ở dòng thông tin; chỉ dấu dưới PDF bấm được (dòng trái đã là nút) |
| `document-file-link-dialog` | Tệp thuộc nhiều hồ sơ: bảng radio Hồ sơ \| Phông \| Vào kho, gốc hiện tại chọn sẵn và khoá Đặt; lý do bắt buộc; không có quyền sửa thì chỉ xem (nút Đóng); đặt lỗi thì tải lại bảng; đóng hộp nơi mở luôn tải lại dấu |
| `dossier-event-tab` | Sự kiện PREMIS (N07): lọc loại, phạm vi; chân ghi "chỉ thêm" + số sự kiện |
| `dossier-edit-dialog` | Sửa đặc tả hồ sơ: 13 ô theo `ARCHIVE_DOSSIER_EDIT_FIELDS`, 6 ô sao bắt buộc; năm hết hạn tính lại ngay theo `ARCHIVE_MAINTENANCE_YEARS`; lý do bắt buộc; mã 2143 hiện khối đỏ "Không lưu được" trong hộp, 2142 toast vàng |
| `dossier-edit-log` | Tab Lịch sử sửa: trái danh sách (cuối là Giá trị ban đầu), phải bảng Trường \| Cũ \| Mới; dòng chuyển nhóm và dòng ban đầu không có Khôi phục |
| `shared/edit-log-restore-dialog` | Hộp Khôi phục dùng chung hồ sơ / văn bản: bảng Hiện tại \| Sau khôi phục, lý do bắt buộc |
| `shared/archive-field-input` | Một ô theo kiểu trường: danh mục chọn một / nhiều, có / không (`"1"` / `"0"`), ngày `dd/MM/yyyy`, số nguyên, chữ (dài hơn 255 thì textarea); khoá bằng `disable()`; `archiveRequiredValidator` coi chuỗi toàn dấu cách, mảng rỗng là trống |
| `document/document-edit` | Khung màn nhập liệu: PDF trái, trường phải (chỉ trường "Cho sửa" mở, nội bộ ghi "(trường nội bộ)"), khối vàng `warning`; chỉ gửi trường đã đổi; Ctrl + Enter lưu, Ctrl + ↑ / ↓ văn bản trước / sau (có sửa chưa lưu thì hỏi "Bỏ thay đổi?"); hộp Lịch sử sửa văn bản |
| `dossier-duplicate` | Ba nút Không tiếp nhận / Tiếp nhận thay thế / Tiếp nhận thêm phụ tố (`DUPLICATE_DECISION`), nút gợi ý tô đặc + nhãn "Gợi ý"; khối Kết quả so (số văn bản trùng SHA-256 đếm ở FE theo số thứ tự), RECORDSTATUS, Gợi ý; hai mục lục cạnh nhau có cột SHA-256 rút gọn, ô bản mới khác bản trong kho tô xanh; bấm nút mở hộp lý do kèm câu hệ quả (Thêm phụ tố hiện `suffixFileCode`); quyết xong về danh sách |
| `features/archive/document/*` | Cột lấy từ `columns` BE trả; chip điều kiện có dấu x, Xoá lọc; đổi loại văn bản bỏ điều kiện của trường không còn lọc được |
| `features/archive/topic/*` | `topic-page`, `topic-form` (thêm / sửa); `topic-add-dossier-dialog` gọi `archive/dossier/paging` không `fondsId` (toàn kho), chỉ Đang lưu, giữ hồ sơ đã chọn qua các trang trong `Map` riêng; `dossier-topic-dialog` đánh dấu sẵn chuyên đề đang chứa, hồ sơ không Đang lưu chỉ bỏ ra được |
| `shared/components/pdf-viewer` | pdf.js vẽ từng trang ra canvas, phóng / thu 50–300 %, nhận URL hoặc `ArrayBuffer`; dùng lại cho màn sau (N08, N10) |

Thông báo `ARCHIVE_DUPLICATE_PENDING` mở màn so trùng, `ARCHIVE_DISPOSAL_REVIEW` / `ARCHIVE_AIP_FAILED` mở chi tiết hồ sơ, theo
`refId` BE gắn vào tin (`NotificationActionService`).

Bẫy: ô chọn / lịch của PrimeNG chặn lan Enter và ↑ / ↓, nên phím tắt bắt bằng `host: (document:keydown)` không chạy khi focus ở ô chọn.
Màn sửa văn bản gắn `keydown` ở pha capture của `document` (gỡ khi huỷ component); đừng đổi lại thành host listener.

Lưu ý: ô chọn trống phải mang `null`; chuỗi rỗng bị PrimeNG coi là đã chọn nên vẫn hiện nút xoá.

Lưu ý: số nhóm BE trả đã có dấu chấm cuối ("II.", "2.1."); ghép tên bằng `archiveGroupLabel`, đừng thêm ". " (từng hiện "II.. Tư pháp").

Lưu ý: `BaseComponent` đã có thuộc tính `form`; component con khai `form` riêng sẽ lỗi TS4114, nên form trường đặt tên `fieldsForm`.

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

Sửa đặc tả (KHO-N03), cùng môi trường: sửa từ khoá hồ sơ → tag AIP chưa cập nhật + nút; hạ thời hạn dưới văn bản → khối đỏ; Khôi phục
một lần sửa → thêm dòng Khôi phục; văn bản: sửa trích yếu + Ctrl + Enter, Ctrl + ↓ khi còn sửa → hỏi, Ctrl + ↑, Lịch sử sửa + Khôi
phục; Cập nhật AIP → tác vụ xong tag và nút tự mất; tài khoản Lãnh đạo thử: không có nút Sửa / Khôi phục, màn văn bản chỉ đọc.

Kiểm bổ sung (Viên chức lưu trữ): ô bắt buộc trống / toàn dấu cách khoá Lưu; lịch chọn ngày, ngôn ngữ nhiều mã, số tờ gửi đúng dạng;
năm hết hạn theo ngày kết thúc; hồ sơ Xem xét hủy ẩn mọi nút sửa; lỗi 212 ra toast; trường nội bộ chữ dài / ngày / số; có / không;
sửa docCode đúng dạng thì mất cảnh báo, khôi phục thì cảnh báo hiện lại; phím tắt khi focus ở ô chọn.

Chuyển nhóm (KHO-N04, Viên chức lưu trữ): chọn 2 hồ sơ → hộp "đang ở 2.1.1. …", bấm nhóm cha không chọn được, chọn nhóm đang ở thì khoá
Chuyển, lý do toàn dấu cách khoá Chuyển; chuyển xong cây đổi số, bảng bỏ chọn; tick cả trang → "đang ở nhiều nhóm"; đổi nút cây bỏ chọn;
lọc Xem xét hủy khoá ô chọn; chuyển từ chi tiết hồ sơ → đường dẫn nhóm và Lịch sử sửa cập nhật, dòng không có Khôi phục. Thêm 12 hồ sơ
thử, 10 dòng / trang: chọn 2 dòng trang 1 rồi tick / bỏ tick cả trang 2 vẫn giữ 2 dòng trang 1, chuyển 3 hồ sơ ở 2 trang (hồ sơ đã ở
đích bỏ qua); hồ sơ đổi trạng thái giữa chừng → toast 2161, hộp vẫn mở; Lãnh đạo không có ô chọn và nút Chuyển nhóm.

Hồ sơ gốc (KHO-N10, LocalDB, 2 gói khác mã chung một PDF cùng phông + 1 gói phông khác): dấu chỉ ở văn bản chung tệp với hồ sơ khác
(hai văn bản chung tệp trong một hồ sơ không có dấu); đặt .10 → dấu "Hồ sơ gốc" và sự kiện ở tab Lịch sử xử lý; người khác đặt trước khi
bấm → toast 2305, hộp tải lại; Lãnh đạo chỉ xem; hồ sơ Xem xét hủy không có dấu.

Phông (KHO-N06, LocalDB, Viên chức lưu trữ): thêm Sưu tập không cơ quan + 2 ngôn ngữ + dự phòng Có; thêm Phông (chỉ thấy cơ quan Đang
hoạt động); bấm Lưu khi trống → 4 ô báo lỗi, mã sai mẫu báo lỗi; cây 3 cấp (cấp 3 không có Thêm nhóm con), Lên kéo cả nhánh con và đánh
lại số, xoá nhóm còn con → toast BE, xoá nhóm lá; đổi kiểu phân loại; phông có lần nộp khoá Mã, Loại, Cơ quan; đóng phông (lý do trống báo lỗi, hỏi
lại) → ẩn nút Đóng, hiện ngày · người · căn cứ · lý do; tab Các lần nộp 8 dòng, tab mô tả trống; bỏ quyền Update → không nút ghi,
không cột Thao tác, ô kiểu khoá; lọc từ khoá, loại.

Chưa kiểm: vẽ PDF (bẫy trên).

> **Tiếp:** [05-kiem-tra-tai-lieu.md](05-kiem-tra-tai-lieu.md) — màn Kiểm tra tài liệu: kế hoạch, đợt kiểm, lỗi, biên bản.
