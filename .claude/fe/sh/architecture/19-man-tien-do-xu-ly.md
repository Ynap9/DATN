# Màn Tiến độ xử lý và khoá nút khi cặp đang import

> **Phần 19/20** · trước: [18-realtime-thong-bao.md](18-realtime-thong-bao.md) · mục lục: [README.md](README.md)

Task 96 (2026-12-04). Màn liệt kê tác vụ nền (import / xuất) cập nhật theo SignalR, và cách các màn ghi dữ liệu tự khoá nút khi cặp
dự án · loại văn bản đang import; Task 102 thêm hỏi lại khi hub không nối được. Nghiệp vụ tác vụ nền, quyền và trường `title` ở
[BE 36](../../../be/sh/nghiep-vu/36-tac-vu-nen.md).

## File

| Thứ | Chỗ |
|---|---|
| Màn | `features/core/background-task/background-task-list.component.*`, route `/sohoa/core/background-task` (`BACKGROUND_TASK_URL`) |
| Menu | Nhóm "Hệ thống" cuối menu, mục "Tiến độ xử lý", key `Function.Core.BackgroundTask.View` (Admin + Leader, không Data / QA) |
| Trạng thái | `shared/utils/background-task-status.ts`: `getBackgroundTaskStatus(task)` → nhãn + severity (Đang chờ / Đang chạy / Thử lại lần a / b / Xong / Lỗi), có unit test |
| Dialog chi tiết | `shared/components/background-task-detail-dialog/`: `openBackgroundTaskDetail(dialogService, taskId, canOpenList = true)` |
| Cặp đang import | `core/realtime/pair-import.store.ts` (`PairImportStore.watch`) + unit test; dải vàng `shared/components/pair-import-banner/` |
| Mã yêu cầu | `shared/utils/request-id.ts`: `newRequestId()` Guid v4 |
| Hỏi lại khi mất hub | `shared/utils/realtime-poll.ts`: `pollWhileDisconnected(status$)`, chu kỳ `REALTIME_POLL_INTERVAL_MS` (30 s) |

## Màn Tiến độ xử lý

- Loại (`BACKGROUND_TASK_KINDS`): Import, Xuất Excel, Xuất Google Sheet, OCR cả dự án, Kiểm phiên đóng gói, Dựng gói TT05, Giải phóng kho
  (2 loại đóng gói không gắn dự án nên cột Dự án hiện "—").
- Lọc Loại tác vụ / Trạng thái / Dự án (`project/dropdown`) / Từ ngày – Đến ngày (mặc định hôm qua → hôm nay), đổi lọc về trang 1.
  Lượt nạp mới huỷ lượt đang chạy để kết quả cũ không đè kết quả lọc mới.
- Cột: Tác vụ (`title` của BE), Dự án · Metadata, Người tạo (Leader thấy "Bạn" cho tác vụ của mình), Trạng thái, Tiến độ (cột `PROGRESS`,
  tooltip `progressText`, đỏ khi Lỗi, vàng khi Thử lại — `progressTone` mở rộng `DataTable`, xem [05](05-conventions.md)), Bắt đầu
  (`HH:mm`, "Hôm qua HH:mm", cũ hơn `dd/MM HH:mm`), Thời lượng (đang chạy tính tới bây giờ), "Chi tiết".
- `BackgroundTaskUpdated`: cùng trạng thái chỉ đổi tiến độ tại chỗ; đổi trạng thái hoặc id lạ thì `GET {id}` rồi thay dòng, hoặc chèn
  lên đầu **trang 1** nếu khớp bộ lọc. Mỗi lần nối lại (không tính lần đầu) nạp lại trang đang xem.
- Leader có dải xanh "Bạn chỉ thấy tác vụ của dự án mình là Leader, kể cả do người khác chạy."; phạm vi do BE lọc.
- Dialog chi tiết: Trạng thái, Bắt đầu, Kết thúc, Thử lại, Tiến độ cuối; "Mã job" chỉ Admin; hộp đỏ câu cho người dùng; khối
  `<pre>` `errorDetail` chỉ khi API trả (Admin). Nút "Mở Tiến độ xử lý" khi có quyền và `canOpenList` (mở từ chính màn này thì tắt).

## PairImportStore

- `watch(projectId, documentTypeId)` trả Observable `{ taskId, progress } | null`. REST `import/running` là nguồn chính: hỏi ở lần
  theo dõi đầu, mỗi lần nối lại, và 30 s một lần khi hub không connected mà cặp đang import; lỗi API (kể cả `303` không thuộc cặp) coi
  như không chạy, lỗi mạng giữ trạng thái cũ.
- `PairImportChanged` thêm / bỏ cặp, `BackgroundTaskUpdated` cùng `taskId` đổi tiến độ. Chỉ giữ cặp đang có màn theo dõi; màn cuối
  huỷ thì thôi nghe sự kiện. Màn nối qua `toObservable(pair)` + `switchMap` nên đổi cặp tự đổi theo dõi.

## Khoá nút theo màn

| Màn | Khi cặp đang import | Import xong |
|---|---|---|
| Nhập / Xuất, tab Nhập | Wizard sang bước 4 "Tác vụ #id" (tác vụ của người khác: không chips, không tóm tắt bước), nút "Đang chạy…" | Tác vụ của mình: khối "Import xong" / lỗi; của người khác: về bước 1 |
| Nhập / Xuất, tab Xuất | Không khoá; dòng "Đã xuất" chuyển trạng thái theo sự kiện, chỉ hỏi định kỳ khi mất hub | — |
| Nhập liệu ([08](08-man-nhap-lieu.md)) | Banner + khoá Lưu, ô vẫn gõ được | Dữ liệu đổi: chưa gõ → nạp + toast; đang gõ → hỏi "Giữ bản đang gõ" / "Tải lại văn bản" |
| QA ([09](09-man-qa.md)) | Banner + khoá Đạt / Trả lại; Để sau, đánh dấu Sai vẫn dùng | Dữ liệu đổi: bỏ dấu Sai (giữ lý do đã gõ) + nạp + toast |
| Danh sách văn bản ([07](07-man-construction.md)) | Chỉ người có `Submission.Delete`: banner, khoá ô tick ("Cặp đang import"), bỏ chọn, đóng dialog xoá | Mở lại |
| Chia phiếu ([13](13-man-chia-phieu.md)) | Banner, khoá Chia nhiều người / Chia phiếu / Chuyển / Thu hồi; dialog đang mở khoá nút Giao, giữ ô đã tick | Mở lại |

- Wizard không còn `canDeactivate` / `beforeunload`: import chạy nền nên rời màn được, quay lại thì `watch` đưa về bước 4.
- `requestId` sinh một lần mỗi lần bấm Import / Xuất, giữ lại khi lỗi mạng để bấm lại không tạo tác vụ đôi (BE trả tác vụ cũ).
- Xuất: `212` (đang có tác vụ) toast câu BE; `352` (file đã dọn) → dòng "File đã hết hạn" + nút "Xuất lại" dùng lại bộ lọc cũ.

## Khi hub không nối được

Tin phát lúc mất kết nối không tới, nên khi trạng thái hub khác `connected` ba chỗ hỏi lại REST 30 s một lần: `PairImportStore` (cặp
đang import), wizard (`checkOwnTask()` khi có tác vụ của mình), tab Xuất (`refreshJob()` các dòng chưa xong). Hub `connected` thì không
hỏi định kỳ; rời màn thì dừng (`takeUntilDestroyed` / huỷ theo dõi). Màn Tiến độ xử lý không đổi (đã nạp lại khi nối lại).

Bẫy: lúc mất kết nối `RealtimeService` thử lại mỗi 5 s nên trạng thái đổi qua lại `reconnecting` ↔ `disconnected`. Hẹn giờ chỉ theo cờ
"đang connected" (`distinctUntilChanged`); đừng đặt lại theo từng lần đổi trạng thái, mốc 30 s sẽ không bao giờ tới.

Lưu ý: spec 96.10 ghi "khoá tab" nhưng 96.11 ghi "tab Xuất không khoá"; đã bỏ khoá tab (xuất không ghi vào cặp). Đừng thêm lại.

Bẫy: sheet đầu trống (0 cột) làm trần "Bắt đầu đọc từ cột" = 0, ô bị kéo về 0 và giữ 0 khi đổi sheet → bước 2 báo "Cột bắt đầu phải từ 1".
`maxStartColumn` nay tối thiểu 1; đừng bỏ `Math.max`.

## Đã kiểm thực tế

2026-12-03 / 04, Chrome headless qua CDP, BE Development + DB dev chung, dự án tạm ZZTEST96 (có QA + Sheet, 20.000 văn bản, Leader + Data
tạm). Mỗi lần ghi đè F01 chạy khoảng 22 s nên đủ cửa sổ quan sát. Kết quả 53/53 ca; `ng test` 47/47, build admin sạch.

- Màn Tiến độ xử lý 11/11: dòng mới tự hiện, tự chuyển Xong không F5; Admin có Mã job; Leader có dải xanh, thấy tác vụ do Admin
  chạy, không Mã job; Data không có menu, gõ URL về `/auth/access`.
- Wizard 11/11: tác vụ người khác mở thẳng bước 4; rời màn vào lại vẫn đang chạy; tab Xuất mở được khi đang import; xong về bước 1;
  tự chạy import 5 dòng → "Import xong", đúng một tác vụ.
- Nhập liệu 12/12, QA 6/6, Danh sách 4/4, Chia phiếu 4/4 theo bảng trên; Xuất Google Sheet 5/5 (bấm đôi một tác vụ, ≤ 3 lượt GET job).

Excel đã chạy thật ở Task 98 / 102 (MinIO thật). Chưa kiểm: `212` qua giao diện. Dữ liệu ZZTEST96 và 4 Sheet trên Drive đã dọn.

2026-12-04 (Task 102), LocalDB riêng + BE Release + s3rver, Chrome headless: watchdog chốt Lỗi import (mất nhịp / Chờ quá lâu) thì
Nhập liệu + QA đang mở tự mất banner, mở Lưu / Đạt, Tiến độ xử lý tự sang Lỗi, không tải lại (19/19). Chặn cả `/hubs/`, import Excel
50.000 dòng: wizard ra "Import xong" 21,9 s sau khi tác vụ chốt (wizard được gán `ownTaskId` qua `ng.getComponent` thay cho bấm 3 bước).
Hub bình thường: 70 s trên Nhập liệu + Nhập / Xuất không có lượt hỏi định kỳ. Tab Xuất khi mất hub chưa kiểm trên trình duyệt.

Lưu ý: một lượt ghi đè ~22 s không đủ cho vừa rời / vào lại màn vừa đổi tab, kịch bản kiểm phải tách hai lượt import.

> **Tiếp:** [20-man-ai-nha-cung-cap.md](20-man-ai-nha-cung-cap.md) — màn Nhà cung cấp AI và tab Model.
