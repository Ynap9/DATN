from dataclasses import dataclass, field

import fitz
import httpx

from ..core.errors import OcrError
from ..providers.base import ModelConfig, Provider
from ..schemas.request import RenderSpec
from .infer import infer
from .parse import parse_values
from .render import render_pages

# Lỗi nội dung của một lần đọc không làm hỏng cả văn bản nếu lần đọc khác có giá trị.
TOLERATED = {"BAD_JSON", "EMPTY"}


@dataclass
class OcrContext:
    """Trạng thái dùng chung của một văn bản: tài liệu, model, và số liệu cộng dồn qua các lần gọi."""

    client: httpx.AsyncClient
    provider: Provider
    model: ModelConfig
    doc: fitz.Document
    render: RenderSpec
    system: str
    json_mode: bool
    tokens_in: int = 0
    tokens_out: int = 0
    attempts: int = 0
    raws: list[str] = field(default_factory=list)
    warnings: list[str] = field(default_factory=list)
    _images: dict[int, list[str]] = field(default_factory=dict)

    def image(self, page: int) -> list[str]:
        if page not in self._images:
            self._images[page] = render_pages(self.doc, [page], self.render.dpi, self.render.maxSide,
                                              self.render.jpegQuality)
        return self._images[page]

    async def ask(self, page: int, prompt: str, keys: list[str], label: str = "") -> dict:
        """Một lần gọi model cho một trang. Trả giá trị bóc được, rỗng nếu lỗi nội dung (ghi vào warnings)."""
        where = f"trang {page}" + (f" {label}" if label else "")
        try:
            result, attempts = await infer(self.client, self.provider, self.model, self.system, prompt,
                                           self.image(page), self.json_mode)
        except OcrError as err:
            self.attempts += err.attempts
            raise
        self.attempts += attempts
        self.tokens_in += result.tokens_in
        self.tokens_out += result.tokens_out
        self.raws.append(f"[{where}] {result.text}")
        try:
            values, _ = parse_values(result.text, keys)
        except OcrError as err:
            if err.code not in TOLERATED:
                raise
            self.warnings.append(f"{where}: {err.code}")
            return {}
        if not values:
            self.warnings.append(f"{where}: EMPTY")
        return values
