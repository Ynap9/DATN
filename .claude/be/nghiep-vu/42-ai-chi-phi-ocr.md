# Giảm chi phí khi gọi OCR (Ai)

> Cách giữ chi phí thấp nhất khi gọi nhà cung cấp model, nhất là API trả phí. Cập nhật 2026-12-07. Trạng thái: nghiên cứu, phần lớn chưa thi công.

Liên quan: [nhà cung cấp và model](20-ai-nha-cung-cap.md), [prompt OCR](27-ai-prompt.md), dịch vụ `sh.ai/ocr/README.md`.

## Chi phí đến từ đâu

```text
chi phí = số văn bản × số lời gọi mỗi văn bản × (token vào × giá vào + token ra × giá ra) × (1 + tỷ lệ gọi lại)
```

Số đo trên 28 văn bản hành chính với Vintern-1B-v3_5 (server nhóm):

| Cách hỏi | Token vào / văn bản | Token ra / văn bản | Ô đúng hoặc gần đúng |
|---|---|---|---|
| Gộp một prompt | 1.050 | 116 | 43% |
| Gộp một prompt, có ví dụ | 1.530 | 118 | 50% |
| Mỗi trường một prompt | 6.002 | 115 | 56% |

- Một lời gọi tốn khoảng 1.000 token vào dù hỏi một hay sáu trường, nên phần lớn là ảnh. Giảm **số lời gọi** và **kích thước ảnh** có tác dụng hơn nhiều so với viết prompt ngắn lại.
- Số trên chỉ đúng cho Vintern. Nhà cung cấp khác tính token ảnh theo cách riêng; đổi model thì đo lại bằng `tokens` trong kết quả trả về.

Bẫy: hỏi từng trường với `scope` là `all` sẽ đọc lần lượt mọi trang cho tới khi có giá trị. Trường không có trong văn bản thì đọc hết: 6 trường, 20 trang là tối đa 120 lời gọi cho một văn bản.

## Thứ tự áp dụng

Làm từ trên xuống: việc ở trên rẻ hơn và ít rủi ro hơn.

| Bậc | Cách làm | Giảm được gì | Cần gì | Trạng thái |
|---|---|---|---|---|
| 1 | Không gọi lại văn bản đã đọc với cùng file, cùng phiên bản prompt, cùng model | Cả văn bản | Sổ lời gọi (bảng mới) | Chưa làm |
| 1 | Chỉ hỏi trường bật OCR và còn trống | Lời gọi, token ra | Lọc ở `.NET` | Mới lọc trường bật OCR |
| 1 | Không tự thử lại lỗi không thể tự khỏi (sai key, JSON hỏng, không có giá trị) | Lời gọi phí | Đọc cờ `retryable` | `sh.ai` đã trả cờ |
| 2 | Chọn trang theo trường: số ký hiệu, ngày ở trang đầu; người ký ở trang cuối | Số lời gọi | `PageRuleJson.fields` ([khuôn](27-ai-prompt.md)) | [API](43-ai-cau-hinh-du-an.md) xong, chưa có màn |
| 2 | Chỉ lấy trang đầu / cuối / dải trang, bỏ qua văn bản quá dài | Chặn trường hợp xấu nhất | `PageRuleJson` | API xong, chưa có màn |
| 2 | Model mạnh thì hỏi gộp; chỉ model nhỏ mới hỏi từng trường | Nhiều lời gọi xuống một | Chọn chế độ theo model | Chưa làm, chưa đo với model trả phí |
| 3 | Giảm kích thước ảnh (`dpi`, `maxSide`, `jpegQuality`) tới mức độ đúng bắt đầu giảm | Token ảnh | Đo vài mức | Chưa đo (đang 200 dpi, JPEG 85) |
| 3 | Đọc bằng server của nhóm trước, chỉ gửi trường hỏng sang API trả phí | Phần lớn tiền API | Luật kiểm giá trị theo kiểu trường | Chưa làm |
| 4 | Gửi theo lô bất đồng bộ của nhà cung cấp (thường rẻ hơn, trả kết quả chậm) | Đơn giá | Đường gọi riêng trong `sh.ai` | Chưa làm |
| 4 | Đệm prompt phía nhà cung cấp | Giá phần chữ lặp lại | Phần lặp đủ dài | Ít tác dụng vì phần lớn token là ảnh |

Bậc 4 phụ thuộc chính sách giá từng nhà cung cấp, phải kiểm bảng giá lúc chọn.

## Đọc bằng server nhóm trước, API trả phí sau

```text
Vintern đọc → kiểm giá trị → đạt: ghi
                            → trống hoặc sai khuôn: gửi riêng trường đó sang API trả phí → vẫn hỏng: người nhập
```

- Kiểm được: ngày đúng định dạng, giá trị thuộc danh mục, số ký hiệu đúng mẫu, trường bắt buộc không trống.
- Giới hạn: giá trị đúng khuôn nhưng sai nội dung vẫn lọt. Với độ đúng 56% hiện tại, tỷ lệ phải gửi tiếp còn cao, mức tiết kiệm phải đo mới biết.
- Dự án chế độ nội bộ (`LOCAL`) không được gửi sang nhà cung cấp ngoài.
- Khi đo so sánh model gốc với model tinh chỉnh phải tắt tầng này.

## Không lãng phí khi lỗi

- Hiện một lời gọi lỗi mạng làm `sh.ai` bỏ cả văn bản, mất các trường đã đọc và đã trả tiền. Nên trả phần đã đọc, lần sau chỉ hỏi phần thiếu.
- Thử lại hai tầng nhân nhau: `sh.ai` tối đa 2 lần mỗi lời gọi, tác vụ nền chạy lại cả văn bản. Cần trần chung cho một văn bản.
- Nhà cung cấp lỗi liên tiếp thì ngắt mạch, không để cả lô cùng gọi rồi cùng hỏng.

## Chặn trần chi phí

- Trước khi chạy lô: ước tính token = số văn bản × token trung bình của model, cho người bấm thấy.
- Trước mỗi văn bản giữ chỗ token, xong thì bù theo `tokens` thật; hết hạn mức thì dừng lô.
- Sổ token nằm ở SQL là nguồn đúng, Redis chỉ là bộ đếm nhanh. Redis sập thì không cho qua.
- Đã làm cho OCR cả dự án (2026-12-07): giữ chỗ token + chỗ gọi model trong Redis, Redis sập thì tác vụ tạm dừng và thử lại ([44](44-ai-ocr-ca-du-an.md)).
  Chưa làm: ước tính trước khi bấm, ngắt mạch, trần thử lại chung.
- Chạy thử một mẫu nhỏ (vài chục văn bản) trước khi chạy cả dự án.
- Trang chủ Admin đọc sổ token theo kỳ `?range=` (`aiTokens`, [39](39-trang-chu-theo-vai.md)): chỉ token theo ngày / theo model, không quy ra tiền.

## Chưa chốt

- Hạn mức token đặt theo dự án, theo API key, hay cả hai.
- Bảng sổ lời gọi và cột hạn mức (đổi schema, phải duyệt).
