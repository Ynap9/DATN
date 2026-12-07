import logging
import time

import httpx

from ..core.config import settings
from ..core.errors import OcrError
from ..providers.base import ModelConfig, Provider
from ..providers.openai_compat import OpenAiCompatProvider
from ..schemas.request import ExtractRequest
from ..schemas.response import ExtractResponse, Tokens
from .combined import run_combined
from .context import OcrContext
from .fetch import download_pdf
from .pages import open_pdf, select_pages
from .per_field import run_per_field

log = logging.getLogger("ocr.run")
RAW_TEXT_LIMIT = 2000


def _validate(req: ExtractRequest) -> None:
    if req.output.mode == "json_schema":
        raise OcrError("NOT_SUPPORTED", "Chế độ json_schema chưa hỗ trợ")
    prompt = req.prompt
    if prompt.mode == "perField":
        if not prompt.fields or any(not f.prompt.strip() for f in prompt.fields):
            raise OcrError("BAD_REQUEST", "Chế độ perField cần mỗi trường có prompt riêng")
    elif not prompt.user.strip():
        raise OcrError("BAD_REQUEST", "Chế độ combined cần prompt.user")


async def run_extract(client: httpx.AsyncClient, req: ExtractRequest,
                      provider: Provider | None = None) -> ExtractResponse:
    """Một văn bản đi trọn: tải, chọn trang, gọi model theo chế độ (server Vintern chỉ nhận 1 ảnh mỗi lần gọi), gộp kết quả."""
    started = time.monotonic()
    resp = ExtractResponse(ok=False)
    ctx: OcrContext | None = None
    try:
        _validate(req)
        max_bytes = min(req.file.maxBytes or settings.max_pdf_bytes, settings.max_pdf_bytes)
        doc = open_pdf(await download_pdf(client, req.file.url, max_bytes, settings.download_timeout))
        resp.pageCount = doc.page_count
        pages = select_pages(doc.page_count, req.pages.first, req.pages.last, req.pages.ranges,
                             req.pages.max, req.pages.overflow)
        resp.pagesSent = pages

        m = req.model
        ctx = OcrContext(client, provider or OpenAiCompatProvider(),
                         ModelConfig(m.baseUrl, m.remoteName, m.apiKey, m.headers, m.timeoutSeconds, m.params),
                         doc, req.render, req.prompt.system, req.output.mode == "json_object")
        fields = req.prompt.fields
        if req.prompt.mode == "perField":
            concurrency = min(settings.field_concurrency, req.prompt.fieldConcurrency or settings.field_concurrency)
            values = await run_per_field(ctx, pages, fields, concurrency)
        else:
            values = await run_combined(ctx, pages, req.prompt.user, fields)
        if not values:
            raise OcrError("EMPTY", "Model không trả giá trị nào")
        resp.values = values
        resp.missing = [f.key for f in fields if f.key not in values]
        resp.ok = True
    except OcrError as err:
        resp.errorCode, resp.errorMessage, resp.retryable = err.code, err.message, err.retryable
    if ctx:
        resp.tokens = Tokens(input=ctx.tokens_in, output=ctx.tokens_out)
        resp.attempts, resp.warnings = ctx.attempts, ctx.warnings
        resp.rawText = "\n".join(ctx.raws)[:RAW_TEXT_LIMIT]
    resp.elapsedMs = int((time.monotonic() - started) * 1000)
    log.info("extract id=%s ok=%s mode=%s pages=%s ms=%s code=%s", req.correlationId, resp.ok,
             req.prompt.mode, len(resp.pagesSent), resp.elapsedMs, resp.errorCode)
    return resp
