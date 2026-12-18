# Màn Kiểm tra tài liệu (TT05 Đ29)

> **Phần 5/6** · trước: [04-tai-lieu-luu-tru.md](04-tai-lieu-luu-tru.md) · mục lục: [README.md](README.md) · tiếp: [06-khai-thac.md](06-khai-thac.md). Đối chiếu code 2026-12-19 (KHO-BQ-A).

## Route, menu, quyền

| Đường dẫn | Màn | Quyền |
|---|---|---|
| `/kho/archive/integrity` | Hai tab `?tab=plan \| runs` (mặc định `plan`): Kế hoạch năm, Đợt kiểm | `Menu.BaoQuan.Integrity` + `Function.BaoQuan.Integrity.View` |
| `/kho/archive/integrity/run/:id` | Một đợt kiểm: thẻ số liệu, bảng lỗi, biên bản | như trên |

Mục "Kiểm tra tài liệu" (`pi pi-shield`) đứng sau Chuyên đề trong nhóm "Tài liệu lưu trữ". Lưu kế hoạch, Kiểm phông, Đã khắc phục, Lưu đề
xuất theo `Function.BaoQuan.Integrity.Update`; thiếu thì cột "Trong kế hoạch" chỉ hiện chữ, ghi chú / đề xuất khoá. Thông báo
`INTEGRITY_CHECK_ERRORS` (nhóm Tài liệu lưu trữ) có link "Xem đợt kiểm" tới màn đợt. Hằng trạng thái / loại lỗi ở
`shared/constants/integrity-check.constants.ts`, API ở `services/integrity-check.service.ts` (`archive/integrity`).

## Thành phần (`features/archive/integrity`)

| File | Việc |
|---|---|
| `integrity-page` | Page header + `p-tabs`; tab Đợt kiểm hiện tổng số đợt do tab con báo lên |
| `integrity-plan-tab` | Chọn năm (±5 năm), bảng phông: số hồ sơ Đang lưu + Xem xét hủy, lần kiểm gần nhất ("Chưa kiểm"), badge "Quá 3 năm" / "Trong hạn", ô tick (tick đầu cột chọn / bỏ hết); ghi chú; Lưu gửi `id` khi năm đã có kế hoạch |
| `integrity-run-tab` | Bảng đợt mới → cũ; bấm mã phông mở đợt; đợt Đang kiểm cập nhật % qua SignalR `BACKGROUND_TASK_UPDATED`, mất kết nối thì `pollWhileDisconnected` tải lại; tải lần đầu ở `ngOnInit`, chuyển sang tab thì tải lại |
| `integrity-start-dialog` | Kế hoạch (mặc định năm nay), phông trong kế hoạch, thiết bị bắt buộc; `requestId` sinh một lần cho hộp để bấm lại sau lỗi mạng BE trả đợt cũ; xong mở màn đợt |
| `integrity-run-detail` | 5 thẻ (Thời gian, Thiết bị, Hồ sơ, Văn bản, Lỗi + số chưa xử lý), thanh tiến độ khi Đang kiểm, lọc loại lỗi / trạng thái xử lý, bảng lỗi (bấm mã hồ sơ hoặc "Mở hồ sơ" sang chi tiết hồ sơ) |
| `integrity-fix-dialog` | Đánh dấu Đã khắc phục, cách khắc phục bắt buộc; xong tải lại thẻ và bảng |
| `integrity-report-dialog` | Chỉ khi đợt Hoàn thành: nhập đề xuất, Lưu đề xuất; Tải biên bản (PDF) khoá khi đề xuất chưa lưu để PDF in đúng bản đã lưu |

Lưu ý: ô chữ của `app-data-table` chỉ phát `CELL_CLICK` khi cột có `clickable: true`; thiếu cờ thì bấm không làm gì, chỉ `cursor: pointer` không đủ.

Bẫy: lỗi của API biên bản vẫn về dạng JSON ApiResponse (HTTP 200) trong blob; phải xét `blob.type` có `pdf` mới tải, còn lại đọc
`blob.text()` để hiện câu lỗi. Đừng gọi `Utils.makeDownload` thẳng, sẽ tải về một tệp JSON đặt tên `.pdf`.

## Đã kiểm

`npm run build:kho` sạch. Service BE chạy thử 49 case trên DB LocalDB riêng (MinIO giả). Chưa kiểm: giao diện trên trình duyệt, API qua
HTTP, PDF biên bản thật, chạy với MinIO thật (migration `Add_IntegrityCheck` chưa áp KHO_DB).

> **Tiếp:** [06-khai-thac.md](06-khai-thac.md) — nhóm Khai thác: đề xuất, duyệt, hạ mức công bố, trưng bày chuyên đề.
