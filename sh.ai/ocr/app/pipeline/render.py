import base64
import io

import fitz
from PIL import Image


def render_pages(doc: fitz.Document, pages: list[int], dpi: int = 200, max_side: int = 1600,
                 jpeg_quality: int = 85) -> list[str]:
    """Render từng trang thành JPEG base64 data URL, ép cạnh dài không vượt max_side."""
    out = []
    for p in pages:
        pix = doc[p - 1].get_pixmap(dpi=dpi, alpha=False)
        img = Image.frombytes("RGB", (pix.width, pix.height), pix.samples)
        if max(img.size) > max_side:
            img.thumbnail((max_side, max_side))
        buf = io.BytesIO()
        img.save(buf, "JPEG", quality=jpeg_quality)
        out.append("data:image/jpeg;base64," + base64.b64encode(buf.getvalue()).decode())
    return out
