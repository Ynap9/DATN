# Màn Sao lưu và phục hồi (TT05 Đ30–31)

> **Phần 11/12** · trước: [10-phe-duyet-thu-nop.md](10-phe-duyet-thu-nop.md) · mục lục: [README.md](README.md). Đối chiếu code 2026-12-21 (KHO-BQ-B).

Luật chạy lượt, khoá ghi, chu kỳ giữ và mã lỗi ở BE [08-2-luu-tru-sao-luu.md](../../../be/kho/architecture/08-2-luu-tru-sao-luu.md). Code ở
`features/archive/backup`, API ở `services/backup.service.ts`, hằng ở `shared/constants/backup.constants.ts`. `Backup.View` xem và xuất,
`Backup.Update` mới có nút chạy, nhập, phục hồi, tải `.bak`.

## Thành phần

| Thành phần | Nội dung |
|---|---|
| `backup-page` | Tab `?tab=runs \| incidents`; số trên tab Sự cố là sự cố chưa phục hồi xong. Nút Nhật ký, Báo cáo quý, Hồ sơ quá trình mở `backup-export-dialog` |
| `backup-run-tab` | Bảng lượt, lọc loại / kết quả / ngày. "Đã dọn" là lượt Đạt có `purgedDate`, khi lọc đổi sang cờ `purged`; lượt Không đạt / Lỗi đã dọn vẫn giữ nhãn kết quả |
| `backup-start-dialog` | Chọn Gia tăng / Đầy đủ hằng tháng; xong mở chi tiết lượt |
| `backup-run-detail` | Thông tin lượt, bản CSDL, bảng tệp lỗi (chỉ lượt Không đạt còn tệp), đích của chuông `BACKUP_NOT_PASSED` / `BACKUP_FAILED` |
| `backup-run-report-dialog` | Biên bản PL VII mẫu 03; Đề xuất khắc phục bắt buộc khi lượt không Đạt (chỉ FE bắt). Chưa lưu thì khoá Tải PDF |
| `backup-incident-tab`, `-form-dialog` | Danh sách, ghi / sửa sự cố |
| `backup-incident-detail` | Bảng tiến độ từng hồ sơ, tệp chưa phục hồi được, khối Cơ sở dữ liệu, link lượt gợi ý. Đang phục hồi thì ẩn mọi nút |
| `backup-restore-dialog` | Lượt gợi ý đứng đầu + các lượt Đạt còn tệp trước sự cố; chọn hồ sơ (Đang lưu, Xem xét hủy) hoặc Cả lượt |
| `backup-incident-report-dialog` | Biên bản PL VII mẫu 04: kết quả kiểm lại, kết quả xử lý |
| `backup-database-dialog` | Ghi kết quả phục hồi CSDL làm ngoài hệ thống |

## Lưu ý

- Lượt và phục hồi đang chạy được hỏi lại mỗi 3 giây (`BACKUP_POLL_MS`), vì lượt của job không có tác vụ nền nên không có tin SignalR; phần
  trăm thì lấy từ SignalR khi có `backgroundTaskId`.
- `PUT incident/{id}` ghi đè mọi trường: hộp Sửa và hộp Biên bản đều gửi lại nguyên phần mình không sửa. Đừng gửi thiếu trường.
- `requestId` sinh một lần cho mỗi hộp Sao lưu ngay / Phục hồi, bấm lại sau lỗi mạng thì BE trả lượt cũ.
- Phục hồi cả lượt lúc chạy chỉ có tiến độ chung, bảng hồ sơ hiện khi xong.
- Nút "Xuất lịch sử" ở `dossier-detail` tải PDF lịch sử hồ sơ (NĐ 113 Đ21).
- Mọi người đang nhập liệu gặp lỗi 2451 khi có lượt đang chạy; thông báo do `isResponseSucceed` hiện, không màn nào phải xử lý riêng.

> **Tiếp:** [12-kiem-chu-ky.md](12-kiem-chu-ky.md) — màn Kiểm chữ ký định kỳ, gia hạn dấu thời gian, hộp Phiên bản.
