# OCR cả dự án và bộ điều phối Redis (Ai)

> Đọc OCR mọi văn bản của một dự án, ghi kết quả vào dữ liệu văn bản, chạy nền; Redis giới hạn số lời gọi model và giữ chỗ token. Cập nhật 2026-12-07.
> Màn FE: nút "OCR cả dự án" ở [FE 24](../../../fe/sh/architecture/24-man-cau-hinh-ocr.md).

Liên quan: [cấu hình AI dự án, đọc thử, hạn mức](43-ai-cau-hinh-du-an.md), [khung tác vụ nền](36-tac-vu-nen.md), [prompt + chọn trang](27-ai-prompt.md),
[nhà cung cấp](20-ai-nha-cung-cap.md), [giảm chi phí](42-ai-chi-phi-ocr.md).

## API

`POST api/ai/ocr/project/{projectId}/run` · quyền `Function.Ai.Ocr.Run` (dưới `Menu.Ai`, mặc định chỉ SuperAdmin / Admin).
Body `{ requestId, editedMode }`, `editedMode` là `null` / `OVERWRITE` / `SKIP` (giá trị khác → `400`).

Kiểm theo thứ tự rồi mới đưa vào hàng đợi:

| Luật | Lỗi |
|---|---|
| Dự án tồn tại | `303` |
| Dự án Đang nghiệm thu / Đã xong (Hết hạn vẫn chạy được) | `341` / `313`, câu riêng của OCR |
| Hạn mức token dự án đã hết | `921` |
| Redis không kết nối được | `923` (không tạo tác vụ) |
| Không loại tài liệu nào dùng được (kèm lý do từng loại), hoặc không còn văn bản cần đọc | `922` |
| Dự án đang có tác vụ OCR chạy (`ExclusiveKey` `AI_OCR_PROJECT:{id}`) | `212` |

Loại tài liệu bị bỏ qua khi: chưa cấu hình AI, chưa có prompt xuất bản, không trường OCR nào thuộc dự án, hoặc model / nhà cung cấp không dùng được.
Văn bản đã ký số (`SignedDate`) không bao giờ được đọc.

Trả `ViewRunProjectAiOcrDto`: số văn bản, số đã sửa, số đã ký, từng loại tài liệu kèm lý do bỏ qua, `backgroundTaskId`.
`editedMode` null mà có văn bản đã sửa → `needsConfirmation = true`, chưa tạo tác vụ; FE hỏi rồi gửi lại cùng `requestId` với `OVERWRITE` / `SKIP`.
`editedMode` null mà không có văn bản đã sửa → chạy như `SKIP` (văn bản bị sửa trong lúc chờ vẫn được giữ).

## Văn bản "đã sửa"

Một trong ba: `StatusCheck` khác Chưa kiểm (đã kiểm hoặc bị trả lại); đang có người nhập giữ phiếu (`SubmissionUser` vai Data); có dữ liệu khác rỗng ở một trường `IsFieldOcr`.

- `SKIP`: bỏ văn bản đã sửa. Xét lại ngay trước khi gửi model (đỡ tốn token) và lần nữa dưới khoá văn bản ngay trước khi ghi.
- `OVERWRITE`: ghi đè **chỉ dữ liệu**, giữ nguyên trạng thái kiểm / QA, người giữ phiếu. Văn bản có ô đổi (cả hai chế độ) ghi `ModifiedBy` / `ModifiedDate` = người chạy, lúc ghi (Task 122, hộp gộp FE hiện tên này).

## Luồng tác vụ (Kind `AI_OCR_PROJECT`, queue Hangfire `ai-ocr`)

1. Kiểm lại trạng thái dự án, dựng kế hoạch từng loại tài liệu (model, key, prompt từng trường, luật trang, số trường song song).
2. Bỏ văn bản đã xử lý ở lần chạy trước của cùng tác vụ: có dòng `AiUsageLog` nguồn `BATCH` từ lúc tạo tác vụ, trừ mã lỗi cần đọc lại
   (`AiUsageConst.RETRY_ERROR_CODES`: `SERVICE_UNAVAILABLE`, `WRITE_FAILED`, `TIMEOUT`, `NETWORK`, `RATE_LIMIT`, `HTTP_5XX`, `FILE_DOWNLOAD`).
3. Lần lượt từng loại tài liệu; mỗi loại tối đa `ParallelLimit` văn bản cùng lúc; mỗi văn bản xin chỗ ở Redis rồi chạy trong một DI scope riêng.
4. Ghi trong một transaction: khoá cặp (`LockImportAsync`, import đang chạy thì chờ, thử lại tối đa 24 lần) → khoá văn bản → ghi dữ liệu + dòng sổ token
   `BATCH` + nhật ký `OCR ghi đè dữ liệu văn bản` (cũ → mới, chỉ khi có trường bị thay) → commit.
5. Báo tiến độ "Đã xử lý x/y văn bản · ghi · bỏ qua · lỗi" hoặc "· đang chờ …"; trong lúc chờ vẫn báo ít nhất 30 giây một lần cho watchdog.
6. Xong: kết quả `Total`, `AlreadyHandled`, `Written`, `Unchanged`, `SkippedEdited`, `Skipped`, `Failed`, `Tokens`, `ChangedFieldCount`; thông báo
   `AI_OCR_DONE` cho người chạy, `AI_OCR_FAILED` cho người chạy + Admin.

Luật ghi:

- Chỉ trường thuộc dự án (`ProjectDocumentTypeDocumentField`); model trả rỗng cho trường nào thì giữ giá trị cũ; trả dài quá 4000 ký tự (độ dài cột `Data`) cũng giữ giá trị cũ của trường đó, không dừng cả lượt; trường chưa có dòng thì tạo mới.
- Không tạo `SubmissionLog`, không đổi trạng thái văn bản, không đánh nhãn nguồn AI trên dữ liệu.
- Văn bản đọc lỗi riêng (PDF hỏng, model trả rỗng / sai JSON…) → giữ nguyên toàn bộ, tính `Failed`, đọc tiếp văn bản khác.
- Sổ token thành công nghĩa là dữ liệu đã ghi (cùng transaction). Ghi lỗi → rollback, ghi riêng dòng `WRITE_FAILED` bằng scope mới để token đã tốn
  vẫn được tính và lần chạy lại đọc lại văn bản đó.

## Dừng, tạm dừng, chạy lại

| Tình huống | Xử lý |
|---|---|
| Redis mất kết nối, `sh.ai` không tới được (`918`), lỗi model có thể tự khỏi (`924`) | Thôi phát văn bản mới, chờ văn bản đang đọc ghi xong, ném lỗi tạm thời → khung tác vụ chuyển Đang thử lại (30 giây / 2 phút / 5 phút). Lần chạy lại bỏ văn bản đã xong |
| Hạn mức hết giữa chừng (đọc lại tổng SQL ít nhất 30 giây một lần, cộng token văn bản vừa xong) | Dừng, tác vụ Lỗi "đã dừng sau x/y văn bản. Dữ liệu đã ghi giữ nguyên" (`921`) |
| Dự án chuyển Đang nghiệm thu / Đã xong trong lúc chạy | Văn bản đang ghi bị từ chối dưới khoá, tác vụ Lỗi |

Lưu ý: `RedisConnectionException` không mang mã lỗi nên `TransientErrorCodes` nhận theo tên kiểu; Redis chưa nối lại thì cổng ném `TimeoutException`.
Đừng đổi thành `UserFriendlyException` không bọc lỗi gốc: khung tác vụ sẽ chốt Lỗi luôn thay vì thử lại.

## Vì sao dùng Redis

Nhiều tác vụ (nhiều dự án, nhiều worker, sau này nhiều instance API) cùng gọi một nhà cung cấp; giới hạn `MaxConcurrency` / `RateLimitPerMinute`
và hạn mức token phải đếm chung, nguyên tử, và tự nhả khi worker chết. SQL làm được nhưng phải khoá bảng mỗi lời gọi; RAM của một process thì
không chia được giữa instance.

- Một script Lua giữ **cả ba hoặc không gì**: chỗ đồng thời (`ai:ocr:slots:{provider}`), lời gọi / phút (`ai:ocr:rate:{provider}`), token giữ chỗ
  (`ai:ocr:budget:{project}`). Mỗi tập là sorted set, member có hạn (`AiOcr:TimeoutSeconds` + 60 giây) nên chỗ của worker chết tự rơi.
- Số chỗ một văn bản = min(số trường, số trường song song); số trường song song = min(`AiOcr:FieldConcurrency`, `MaxConcurrency`) và được gửi sang
  `sh.ai` trong `prompt.fieldConcurrency`. Giới hạn / phút tính theo **lời gọi model**: giữ theo số trường lúc bắt đầu, chốt theo `attempts` khi xong.
- Token giữ chỗ = trung bình các lượt đọc thành công của cặp, chưa có thì số trường × 1.000. SQL (`AiUsageLog`) là nguồn đúng; giữ chỗ nhả sau khi sổ đã lưu.
- Hàng chờ FIFO theo nhà cung cấp (`ai:ocr:queue:{provider}`): ai chờ chỗ trước được trước; người chờ không hỏi lại 15 giây bị gỡ.
- Đọc thử không qua Redis (một lượt do người bấm, chạy được khi Redis tắt) nên có thể chen vào giới hạn của nhà cung cấp.

Redis sập: lúc bấm → `923`, không tạo tác vụ; đang chạy → tạm dừng và thử lại như bảng trên. Không bao giờ cho gọi model khi Redis lỗi.

Lưu ý: lần chạy thật đầu tiên dự án thứ hai không được chỗ nào cho tới khi dự án đầu xong: tác vụ vừa nhả chỗ giành lại ngay vì nó thức dậy đúng
lúc văn bản xong, còn tác vụ kia chỉ hỏi lại theo chu kỳ. Đã thêm hàng chờ FIFO; đừng bỏ hàng chờ để "đỡ một lệnh Redis".

## Giới hạn đã biết

- Tập trống luôn cho giữ (để văn bản nặng hơn sức chứa không chờ mãi) nên hạn mức có thể vượt khoảng một văn bản (đo: vượt 1.617 token với ước 3.500 / văn bản).
- Giới hạn lời gọi / phút là xấp xỉ theo văn bản, không theo từng lời gọi thật bên trong `sh.ai`.
- `fallbackModelId` vẫn chưa dùng.

## Đã kiểm

2026-12-07 trên LocalDB tạm (đã xoá), API thật, `sh.ai` thật (bản có `fieldConcurrency`), Vintern-1B-v3_5, redis-server riêng; 22 văn bản dự án 1, 8 văn bản dự án 2:

- Lần đầu 6/6 ghi, 21.207 token; hỏi xác nhận đúng 8 văn bản / 6 đã sửa / 1 đã ký; `SKIP` chỉ đọc 2 văn bản mới; `SKIP` khi mọi văn bản đã sửa → `922`; mode sai → `400`.
- `OVERWRITE` 8/8: văn bản đã kiểm + QA đạt giữ nguyên trạng thái, nhật ký cũ → mới 8 dòng, không `SubmissionLog`, văn bản đã ký không có dữ liệu.
- Hạn mức đặt còn 9.000 token: dừng sau 3/8, tác vụ Lỗi, tin `AI_OCR_FAILED`, bấm lại → `921`.
- Tắt Redis giữa chừng (2 lần): Đang thử lại; bật lại → chạy tiếp, `AlreadyHandled` 4 và 1, không văn bản nào có hai dòng sổ.
- Hai dự án cùng lúc: sau khi có hàng chờ thì xen kẽ, 28 văn bản trong 50 giây; chạy trùng dự án → `212`; Đang nghiệm thu / Đã xong chặn, Hết hạn chạy được.
- Màn FE: nút, hộp 3 lựa chọn, dải báo + link Tiến độ xử lý, nút khoá khi dự án Đang nghiệm thu, tiêu đề tác vụ "OCR cả dự án · Ghi đè tất cả / Bỏ qua văn bản đã sửa".
- Chưa kiểm: `403` bằng tài khoản không phải Admin, import chạy cùng lúc với OCR (luồng chờ khoá cặp), nhiều instance API, nhánh `WRITE_FAILED`.
