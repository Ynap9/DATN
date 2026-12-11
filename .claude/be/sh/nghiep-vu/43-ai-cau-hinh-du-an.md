# Cấu hình AI của dự án và đọc thử OCR (Ai)

> API lưu cấu hình AI theo cặp dự án · loại văn bản (`ProjectAiConfig`) và đọc thử một văn bản. Cập nhật 2026-12-07. Màn FE: [FE 24](../../../fe/sh/architecture/24-man-cau-hinh-ocr.md).

Liên quan: [OCR cả dự án + Redis](44-ai-ocr-ca-du-an.md), [nhà cung cấp và model](20-ai-nha-cung-cap.md), [prompt OCR và khuôn chọn trang](27-ai-prompt.md), [giảm chi phí](42-ai-chi-phi-ocr.md).

## API

| Route | Quyền | Việc |
|---|---|---|
| `GET api/ai/project-config/project/{projectId}/document-type/{documentTypeId}` | `Function.Ai.ProjectConfig.View` | Trả cấu hình, chưa có thì `data` là null |
| `PUT` cùng đường dẫn | `Function.Ai.ProjectConfig.Update` | Chưa có thì tạo, có rồi thì sửa |
| `DELETE` cùng đường dẫn | `Function.Ai.ProjectConfig.Update` | Xoá mềm, để model đang bị cấu hình giữ có thể tắt / xoá |
| `POST api/ai/ocr/submission/{submissionId}/preview` | `Function.Ai.Ocr.Preview` | Đọc OCR một văn bản, trả giá trị, trang, token; không ghi vào văn bản, có ghi sổ token |
| `GET api/ai/project-budget/{projectId}` | `Function.Ai.ProjectConfig.View` | Hạn mức, token đã dùng, số lượt đọc / lỗi, trung bình |
| `PUT` cùng đường dẫn | `Function.Ai.ProjectConfig.Update` | Body `tokenLimit`: đặt hạn mức, null là bỏ giới hạn, âm → `400` |

3 quyền mới nằm dưới `Menu.Ai`, mặc định chỉ SuperAdmin / Admin có.

Body của `PUT`: `aiMode` (`LOCAL` / `API`), `primaryModelId`, `fallbackModelId`, `promptTemplateId`, `paramsOverrideJson`, `extraInstruction`, `pageRuleJson`, `parallelLimit` (mặc định 1). Mọi trường sau `primaryModelId` được để trống.

## Luật khi lưu

| Luật | Lỗi |
|---|---|
| Loại văn bản phải thuộc dự án | `312` |
| Model chính và dự phòng tồn tại | `915` |
| Model, nhà cung cấp đang bật, giao thức `OPENAI_COMPAT`; dự án `LOCAL` chỉ dùng nhà cung cấp `LOCAL` | `919` |
| Dự phòng khác model chính; `aiMode`, `parallelLimit`, độ dài và JSON của tham số ghi đè hợp lệ | `400` |
| Prompt ghim phải là bản đã xuất bản của đúng loại văn bản | `908` |
| `pageRuleJson` đúng khuôn ở [27](27-ai-prompt.md) | `919` |

Lưu và xoá đều ghi nhật ký.

## Hạn mức token

- Theo **dự án** (không chia theo loại văn bản), **cộng dồn** token vào + ra, không đặt lại theo kỳ.
- `ai.ProjectAiBudget`: mỗi dự án tối đa một dòng; không có dòng hoặc `TokenLimit` null là không giới hạn, `0` là chặn hẳn.
- `ai.AiUsageLog`: mỗi lượt gửi sang `sh.ai` một dòng (dự án, loại văn bản, văn bản, model, nguồn `PREVIEW` / `BATCH`, token, số lời gọi, thời gian,
  thành công, mã lỗi), kể cả lượt lỗi. Chỉ thêm, không sửa, không xoá. Lượt bị chặn trước khi gửi thì không ghi.
- Trước khi gửi: đã dùng ≥ hạn mức → `921`. Chỉ biết token sau khi đọc xong nên lượt cuối có thể vượt hạn mức; nhiều lượt chạy cùng lúc
  thì vượt nhiều hơn. OCR cả dự án giữ chỗ token trong Redis ([44](44-ai-ocr-ca-du-an.md)); đọc thử không giữ chỗ.
- Đã gửi đi thì BE chờ tới khi có kết quả, người dùng đóng trang cũng không huỷ, để token đã tốn được ghi.
- `sh.ai` không trả lời (`918`) thì ghi `SERVICE_UNAVAILABLE` với 0 token: phần model đã đọc trong lượt đó (nếu có) không thống kê được.

## Giới hạn

- `fallbackModelId` mới được lưu, luồng đọc chưa dùng. `parallelLimit` là số văn bản cùng lúc của OCR cả dự án.
- Đọc thử gọi model đồng bộ (tối đa `AiOcr:TimeoutSeconds`).
- Lưu ý: `pagesSent` là các trang **được chọn**, không phải số trang thật sự gửi cho model. Số lời gọi xem ở `attempts`.

## Đã kiểm

2026-12-07 trên LocalDB tạm (đã xoá), API thật, `sh.ai` thật, Vintern-1B-v3_5:

- Luật khi lưu ở bảng trên (trừ `915`), `401` khi không token, `917` khi xoá model đang dùng, xoá rồi tạo lại, đủ nhật ký. Chưa kiểm `403` bằng tài khoản không phải Admin.
- Văn bản 6 trang, 3 trường: đọc mọi trang và đọc theo trường đều 3 lời gọi, 2.638 token vào, vì trường nào cũng có giá trị ngay trang đầu được hỏi. Đặt người ký là `last` thì lấy được tên người thay vì tên cơ quan ở trang đầu. `skipOver` 2 thì trả `SKIPPED`, không tốn token.
- Hạn mức: đọc thử cộng đúng token; đặt thấp hơn số đã dùng thì `921` và không thêm dòng sổ; bỏ hạn mức đọc lại được; model không tới được
  ghi một dòng lỗi `NETWORK` 0 token; hạn mức âm `400`, dự án không có `303`. Chưa kiểm nhánh `SERVICE_UNAVAILABLE` và nhiều lượt cùng lúc.
- Pipeline chạy đúng không có nghĩa giá trị đúng: số ký hiệu và ngày đọc ra có lần sai so với dữ liệu đã nhập tay.
