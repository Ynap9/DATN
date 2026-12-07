import json

from ..core.errors import OcrError


def _close(text: str) -> str:
    """Đóng chuỗi và ngoặc còn mở của JSON bị cụt do hết max_tokens."""
    stack: list[str] = []
    in_str = esc = False
    for ch in text:
        if in_str:
            if esc:
                esc = False
            elif ch == "\\":
                esc = True
            elif ch == '"':
                in_str = False
        elif ch == '"':
            in_str = True
        elif ch in "{[":
            stack.append("}" if ch == "{" else "]")
        elif ch in "}]" and stack:
            stack.pop()
    return text + ('"' if in_str else "") + "".join(reversed(stack))


def extract_json(text: str) -> dict:
    """Lấy object JSON đầu tiên trong câu trả lời; sửa được khi bị cụt."""
    start = text.find("{")
    if start < 0:
        raise OcrError("BAD_JSON", "Không thấy JSON trong câu trả lời")
    body = text[start:]
    end = body.rfind("}")
    candidates = ([body[: end + 1]] if end >= 0 else []) + [body]
    for cand in candidates:
        try:
            value = json.loads(cand)
            if isinstance(value, dict):
                return value
        except json.JSONDecodeError:
            pass
    # Cụt giữa chừng: lùi dần về dấu phẩy gần nhất rồi đóng ngoặc.
    cut = body
    while True:
        try:
            value = json.loads(_close(cut.rstrip().rstrip(",")))
            if isinstance(value, dict):
                return value
        except json.JSONDecodeError:
            pass
        idx = cut.rfind(",")
        if idx <= 0:
            break
        cut = cut[:idx]
    raise OcrError("BAD_JSON", "JSON hỏng không sửa được")


def _as_text(value) -> str:
    """Giá trị trả ra luôn là chuỗi để tầng gọi không phải xử lý số, boolean, danh sách."""
    if isinstance(value, str):
        return value
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (int, float)):
        return str(value)
    return json.dumps(value, ensure_ascii=False)


def parse_values(text: str, keys: list[str] | None = None) -> tuple[dict, list[str]]:
    """Trả (giá trị, khoá không tìm thấy). Có danh sách khoá thì chỉ giữ khoá thuộc danh sách."""
    values = extract_json(text)
    if not keys:
        return {k: _as_text(v) for k, v in values.items() if v is not None}, []
    kept = {k: _as_text(values[k]) for k in keys if k in values and values[k] not in (None, "")}
    return kept, [k for k in keys if k not in kept]
