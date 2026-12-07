import fitz

from ..core.errors import OcrError


def open_pdf(data: bytes) -> fitz.Document:
    try:
        doc = fitz.open(stream=data, filetype="pdf")
    except Exception as ex:
        raise OcrError("PDF_INVALID", f"Không mở được PDF: {ex}")
    if doc.needs_pass:
        raise OcrError("PDF_INVALID", "PDF có mật khẩu")
    if doc.page_count == 0:
        raise OcrError("PDF_INVALID", "PDF không có trang")
    return doc


def _parse_range(text: str, page_count: int) -> list[int]:
    a, _, b = text.strip().partition("-")
    try:
        lo = int(a)
        hi = int(b) if b else lo
    except ValueError:
        raise OcrError("BAD_REQUEST", f"Khoảng trang không hợp lệ: {text}")
    return [p for p in range(lo, hi + 1) if 1 <= p <= page_count]


def select_pages(page_count: int, first: int = 0, last: int = 0, ranges: list[str] | None = None,
                 max_pages: int = 0, overflow: str = "cut") -> list[int]:
    """Trả danh sách trang (đánh số từ 1). Không có luật first/last/ranges thì lấy hết.
    Vượt max_pages: cut giữ các trang đầu, skip bỏ qua cả văn bản."""
    ranges = ranges or []
    if not (first or last or ranges):
        pages = list(range(1, page_count + 1))
    else:
        chosen = set(range(1, min(first, page_count) + 1))
        chosen.update(range(max(page_count - last, 0) + 1, page_count + 1))
        for r in ranges:
            chosen.update(_parse_range(r, page_count))
        pages = sorted(chosen)
    if max_pages and len(pages) > max_pages:
        if overflow == "skip":
            raise OcrError("SKIPPED", f"Có {len(pages)} trang, vượt giới hạn {max_pages}")
        pages = pages[:max_pages]
    return pages
