# sh.ai/ocr

Dịch vụ Python không giữ trạng thái: nhận việc từ `sh.be`, trả kết quả kỹ thuật. Quyền, ghi dữ liệu và tính tiền nằm ở `sh.be`.

## Chạy

Từ gốc repo: `python sh.ai/run.py` (đọc khoá từ `sh.ai/.env`; trên Windows tự thay bản đang chạy ở cổng 8001; đổi cổng bằng `--port`).

Log cùng bố cục và màu với NLog của `sh.be` (`thời gian | MỨC | logger | nội dung`). Mỗi văn bản: `Bắt đầu đọc`, `Đã tải PDF`, rồi `Đọc xong` (INFO) / `Đọc thiếu` (WARN) / `Đọc thất bại` (ERROR) kèm số trường, số lời gọi, token, thời gian. Không ghi dòng truy cập của uvicorn, giá trị đọc được, khoá hay query của link. Chạy bằng `run.py` thì ghi cả ra `sh.ai/logs/ocr.log` (xoay vòng 5 file × 5 MB, đổi chỗ bằng `OCR_LOG_DIR`).

Local, chạy tay:

```
cd sh.ai/ocr
pip install -r requirements.txt
$env:OCR_INTERNAL_KEY="doi-khoa-nay"
uvicorn app.main:app --port 8001
```

Docker (từ `sh.ai`): `copy .env.example .env`, điền `OCR_INTERNAL_KEY`, rồi `docker compose up --build`.

Biến môi trường (tiền tố `OCR_`): `INTERNAL_KEY` (bắt buộc), `MAX_PDF_BYTES` (mặc định 50 MB), `DOWNLOAD_TIMEOUT` (giây, mặc định 60), `FIELD_CONCURRENCY` (số trường đọc song song trong một văn bản ở chế độ `perField`, mặc định 3).

## Route

| Route | Khoá | Mục đích |
|---|---|---|
| `GET /health` | không | sống, kèm phiên bản PyMuPDF |
| `GET /v1/ping` | `X-Internal-Key` | kiểm tra khoá nội bộ |
| `POST /v1/ocr/extract` | `X-Internal-Key` | một văn bản: PDF, chọn trang, ảnh, model, JSON |
| `POST /v1/probe` | `X-Internal-Key` | gọi thử `/v1/models` của server model |

Chưa đặt `OCR_INTERNAL_KEY` thì mọi route có khoá đều trả 401.

## POST /v1/ocr/extract

Request (ví dụ giả):

```json
{
  "correlationId": "run-123/doc-45",
  "file":   { "url": "https://minio.example/bucket/a.pdf?X-Amz-Signature=...", "maxBytes": 52428800 },
  "pages":  { "first": 2, "last": 1, "ranges": ["5-7"], "max": 6, "overflow": "cut" },
  "render": { "dpi": 200, "maxSide": 1600, "jpegQuality": 85 },
  "model":  { "baseUrl": "https://model.example.com", "remoteName": "", "apiKey": "...",
              "headers": {}, "timeoutSeconds": 120,
              "params": { "temperature": 0.1, "top_p": 0.9, "max_tokens": 2048, "repetition_penalty": 1.1 } },
  "prompt": { "mode": "perField", "system": "",
              "fields": [ { "key": "so_ky_hieu", "prompt": "Đọc ảnh, lấy số ký hiệu. Trả JSON {\"so_ky_hieu\": \"...\"}", "scope": "first" },
                          { "key": "nguoi_ky",   "prompt": "Đọc ảnh, lấy họ tên người ký. Trả JSON {\"nguoi_ky\": \"...\"}", "scope": "last" } ] },
  "output": { "mode": "free" }
}
```

| Trường | Ý nghĩa |
|---|---|
| `pages` | Không đặt `first`, `last`, `ranges` thì lấy hết. `max` > 0 mà vượt: `cut` giữ các trang đầu, `skip` bỏ qua cả văn bản (`SKIPPED`). Trang đánh số từ 1 |
| `model.baseUrl` | Nhận cả dạng gốc (`https://host`) lẫn có `/v1`; luôn gọi `{gốc}/v1/chat/completions` |
| `model.remoteName` | Để trống thì lấy model đầu tiên của `/v1/models`, hỏi một lần rồi nhớ trong tiến trình |
| `model.params` | Đưa nguyên vào body gửi model (`repetition_penalty` là tham số mở rộng của vLLM) |
| `prompt.mode` | `combined` (mặc định): một prompt chung `prompt.user` cho mọi trường, mỗi trang một lần gọi. `perField`: mỗi trường một prompt riêng `fields[].prompt`, mỗi lần gọi chỉ đọc một trường |
| `prompt.fields[].key` | Tên khoá trong JSON trả về. Có danh sách thì `values` chỉ giữ các khoá này, khoá thiếu hoặc rỗng vào `missing` |
| `prompt.fields[].prompt` | Nội dung prompt riêng của trường; bắt buộc ở `perField` (`sh.be` soạn từ cấu hình, Python không tự soạn) |
| `prompt.fields[].scope` | Trang đọc trường này: `first` chỉ trang đầu trong các trang được chọn, `last` chỉ trang cuối, `all` (mặc định) lần lượt từng trang cho tới khi có giá trị |
| `output.mode` | `free` (mặc định, ép JSON bằng prompt rồi bóc), `json_object` (gửi `response_format`), `json_schema` (chưa hỗ trợ: `NOT_SUPPORTED`). Với vLLM 0.6.1 phục vụ Vintern-1B-v3_5 thì không dùng `json_object`: đo thực tế model trả `{"So_hieu": 125}` (sai khoá, thiếu trường) trong khi `free` trả đủ 5 khoá |

`values` luôn là chuỗi: số, boolean, danh sách model trả ra được đổi thành chuỗi.

Response luôn HTTP 200 với lỗi nghiệp vụ; 401 chỉ khi sai khoá, 422 khi request sai khuôn dạng.

```json
{ "ok": true, "values": { "so_hieu": "12/QĐ" }, "missing": ["ngay"],
  "pageCount": 12, "pagesSent": [1, 2, 12],
  "tokens": { "input": 2380, "output": 350 }, "elapsedMs": 4210, "attempts": 1,
  "rawText": "(tối đa 2000 ký tự)", "errorCode": null, "errorMessage": null, "retryable": false }
```

`pagesSent` là các trang được chọn theo `pages`, không phải số lần gọi (xem `attempts`).

`tokens`, `elapsedMs`, `attempts`, `rawText` có cả khi lỗi sau lúc đã gọi model. `warnings` liệt kê trang bị bỏ qua.

## Nhiều trang và hai chế độ prompt

Server vLLM của Vintern chỉ nhận **1 ảnh mỗi lần gọi** (gửi nhiều ảnh bị HTTP 400 `At most 1 image(s) may be provided`), nên mỗi lần gọi model chỉ có một trang.

- `combined`: mỗi trang được chọn một lần gọi với `prompt.user`, rồi gộp theo trường (giá trị khác rỗng đầu tiên theo thứ tự trang; `scope: first` chỉ nhận từ trang đầu, `scope: last` chỉ nhận từ trang cuối).
- `perField`: mỗi trường một chuỗi lần gọi riêng theo `scope`, dừng ở trang đầu tiên có giá trị. Các trường chạy song song, tối đa `FIELD_CONCURRENCY` trường một lúc; request có `prompt.fieldConcurrency` thì lấy số nhỏ hơn (`sh.be` gửi theo `MaxConcurrency` của nhà cung cấp để giữ đúng số chỗ gọi model ở Redis). Đo trên 28 văn bản hành chính: tách trường cho tỷ lệ đúng cao hơn gộp chung, đổi lại nhiều lần gọi và token hơn.

Token và số lần gọi cộng dồn qua mọi lần gọi. Lần đọc nào trả JSON hỏng hoặc rỗng thì bỏ qua và ghi vào `warnings`, miễn có lần đọc khác cho giá trị. Lỗi mạng, quá giờ, 429, 5xx, bị từ chối thì dừng cả văn bản và các trường đang chạy bị huỷ.

## Mã lỗi

| `errorCode` | `retryable` | Nguyên nhân |
|---|---|---|
| `FILE_DOWNLOAD` | 5xx thì có | tải PDF lỗi HTTP |
| `FILE_TOO_BIG` | không | PDF vượt dung lượng |
| `PDF_INVALID` | không | PDF hỏng, có mật khẩu, không có trang |
| `SKIPPED` | không | vượt `pages.max` với `overflow: skip` |
| `BAD_REQUEST` | không | khoảng trang không hợp lệ, hoặc `perField` thiếu prompt của trường |
| `TIMEOUT`, `NETWORK` | có | quá giờ, mất mạng (khi tải PDF hoặc gọi model) |
| `RATE_LIMIT` | có | model trả 429 |
| `HTTP_5XX` | có | model lỗi phía server |
| `HTTP_4XX` | không | model từ chối (sai khoá, sai request) |
| `BAD_RESPONSE` | không | phản hồi không đúng chuẩn OpenAI |
| `BAD_JSON` | không | không bóc được JSON, kể cả sau khi sửa JSON cụt |
| `EMPTY` | không | bóc được JSON nhưng không có giá trị nào (hoặc không khoá nào thuộc `prompt.fields`) |
| `NOT_SUPPORTED` | không | chế độ chưa làm |

Trong một lần gọi, Python tự thử lại tối đa 2 lần (chờ 1 rồi 3 giây) với lỗi `retryable` của model. Thử lại ở cấp văn bản do `sh.be` quyết định theo cờ `retryable`.

## POST /v1/probe

Body `{ "baseUrl", "apiKey", "headers" }`, trả `{ "ok": true, "models": ["..."] }` hoặc `{ "ok": false, "errorCode", ... }`. Khoá nằm trong body để không lên URL và log.

## Lưu ý

- Log không có khoá, nội dung PDF hay prompt. Log của `httpx` bị hạ xuống WARNING vì URL MinIO tạm mang chữ ký trong query.
- Khoá model không lưu ở `sh.ai`, `sh.be` gửi kèm từng request.
