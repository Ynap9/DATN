# Màn Phê duyệt thu nộp, khối Kết quả, hồ sơ quá trình (TT05 Đ25)

> **Phần 10/12** · trước: [09-doc-gia-va-phieu.md](09-doc-gia-va-phieu.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-21 (KHO-TN-F, TN-G).

Luật duyệt, sinh văn bản, ký, ZIP trả lại và mã lỗi ở BE [10-3-thu-nop-phe-duyet.md](../../../be/kho/architecture/10-3-thu-nop-phe-duyet.md).
Code ở `features/submission/approval-*`, `registration-result`; API ở `services/submission-approval.service.ts`; hằng ở
`shared/constants/submission.constants.ts` (`APPROVAL_*`, `MINUTES_*`, `RETURN_ZIP_*`).

## Màn của người duyệt (`Function.ThuNop.Approve`)

| Màn | Nội dung |
|---|---|
| `approval-list` | Mặc định Đã trình, lọc trạng thái / năm / từ khoá. Không lọc sẵn năm vì đăng ký năm trước vẫn có thể chờ duyệt. Hạn phê duyệt đỏ khi quá, đã duyệt thì để trống |
| `approval-detail` | Đã trình mở tab Kết quả xử lý, Hoàn thành mở tab Văn bản. Nút Duyệt (số + ngày quyết định) và Trả về xử lý tiếp (bắt lý do, xong về danh sách) chỉ khi Đã trình |
| `approval-minutes` | Tab Văn bản: luôn đủ 5 dòng, văn bản không có thì ghi lý do Không áp dụng (nộp trực tuyến / không có hồ sơ trả lại) |

- Tab Kết quả xử lý nhúng lại `receive-detail` qua input `embeddedRegistrationId`: ẩn đầu trang, 10 thông tin và mọi thao tác.
- Nút bút chì mở hộp ô nhập tay của một văn bản; "Lưu và sinh văn bản" gọi lưu ô rồi sinh đúng văn bản đó. "Sinh lại văn bản" sinh mọi
  văn bản Nháp, thiếu ô thì BE trả tên các ô thiếu.
- Ký một hoặc nhiều văn bản: chọn mẫu chữ ký (mặc định mẫu chuẩn TT05), tạo lô rồi mở màn Ký số `?batchId=`. Văn bản Nháp đã có lô
  hiện link mở lại lô. Xem / tải lấy bản mới nhất: hai bên ký, lưu trữ ký, rồi bản sinh.

## Khối Kết quả của cơ quan nộp (`registration-result`)

Tab "Kết quả" ở chi tiết đăng ký nộp, chỉ khi Hoàn thành và người xem có `Function.ThuNop.Registration.Submit`. Gồm số quyết định, số hồ sơ
đưa vào kho / trả lại, văn bản lưu trữ đã ký, tải lên Biên bản giao nhận / trả lại đã ký thêm. Nút "Tải hồ sơ không đạt" nằm ở đầu trang;
ZIP chưa có hoặc lỗi thì đổi thành "Nén hồ sơ không đạt". Đang nén thì hỏi lại mỗi 3 giây (`RETURN_ZIP_POLL_MS`), không nghe SignalR vì cơ
quan nộp không có quyền xem tác vụ nền.

## Hồ sơ quá trình (`process-dossier`)

Hai bảng Các bước và Văn bản (tải từng tệp) của đăng ký Hoàn thành, BE [10-4](../../../be/kho/architecture/10-4-thu-nop-ho-so-qua-trinh.md).

- Màn Tiếp nhận: Hoàn thành thì `receive-detail` chia 6 tab, mở sẵn tab này. Nút "Tải hồ sơ quá trình" và "Gửi báo cáo" ở đầu trang gọi hàm
  của component con qua `viewChild`; vì vậy mọi tab phải được dựng ngay, đừng chuyển sang dựng tab khi bấm. Trạng thái khác giữ giao diện cũ.
- Màn Phê duyệt: thêm tab này khi Hoàn thành, chỉ xem và tải từng tệp.
- `report-view` (`/kho/submission/report/:registrationId`): link trong mail và chuông `SUBMISSION_REPORTED` cho cơ quan quản lý nhà nước, chỉ
  có component này, xem và tải từng tệp. Route mở cho `Report.View`, `Receive`, `Approve`.
- Tải ZIP luôn nén lại để có bản ký mới nhất, hỏi tiến độ mỗi 2 giây rồi tự tải bằng `location.assign` (mở tab mới sau lúc chờ bị trình
  duyệt chặn; link trả tệp đính kèm nên không rời trang).
- `registration-view` là phần chỉ xem dùng chung hai màn: thông tin, mục lục, lịch sử. Tab Văn bản của viên chức là `approval-minutes` với
  `readonly` (không nhập ô, không ký).

## Nguồn nộp đến hạn (`due-list`, `Function.ThuNop.Due.View`)

Tab thứ hai của mục menu Đăng ký nộp. Không lọc sẵn vì BE đã xếp quá hạn trước. Nhãn tình trạng trên bảng lấy `statusName` của BE (số tháng
cảnh báo theo quy tắc nghiệp vụ), ô lọc ghi "Sắp đến hạn". Xuất Excel theo bộ lọc đang chọn.

Màn Tiếp nhận: đăng ký bị người phê duyệt trả về thì `receive-detail` hiện lý do của lần trả gần nhất, lấy từ `histories` của đăng ký
(Đã trình → Đang xử lý).

Bẫy: đừng nạp dữ liệu ở `(onShow)` của `p-dialog`. PrimeNG phát sự kiện này ngoài zone nên dữ liệu về mà hộp vẫn quay mãi (đã gặp ở
`receive-report`, `registration-handover`). Nạp trong `ngOnChanges` khi `visible` chuyển sang mở, hoặc dùng signal.

Lưu ý: `pdf-viewer` dùng `pdfjs-dist` 6.5, cần `Map.getOrInsertComputed`. Chrome 130 chưa có hàm này nên mọi màn xem PDF báo "Không mở được tệp
PDF này" dù link và CORS đều đúng; kiểm phiên bản trình duyệt trước khi sửa link hay CORS.

> **Tiếp:** [11-sao-luu.md](11-sao-luu.md) — màn Sao lưu và phục hồi.
