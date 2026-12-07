# sh.ai

Cổng AI bằng Python của ĐATN. `sh.be` (.NET) điều phối nghiệp vụ, `sh.ai` chỉ làm việc kỹ thuật và không giữ trạng thái.

| Thư mục | Trạng thái | Vai trò |
|---|---|---|
| `ocr/` | đang làm | PDF thành ảnh, gọi model thị giác OpenAI-compatible (vLLM), bóc JSON |
| `rag/` | giữ chỗ | chưa làm |
| `vllm/` | giữ chỗ | ghi lệnh chạy vLLM khi tự dựng máy GPU |

Chạy: `copy .env.example .env`, điền `OCR_INTERNAL_KEY`, rồi `docker compose up --build`. Hợp đồng: `ocr/README.md`.
