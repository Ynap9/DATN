import asyncio
import logging

import httpx

from ..core.errors import OcrError
from ..providers.base import ChatResult, ModelConfig, Provider

log = logging.getLogger("ocr.infer")
MAX_RETRIES = 2
RETRY_DELAYS = (1.0, 3.0)


async def infer(client: httpx.AsyncClient, provider: Provider, model: ModelConfig, system: str, user: str,
                images: list[str], json_mode: bool = True) -> tuple[ChatResult, int]:
    """Gọi model, thử lại ngắn khi lỗi tạm thời. Trả (kết quả, số lần gọi)."""
    attempt = 0
    while True:
        attempt += 1
        try:
            return await provider.chat(client, model, system, user, images, json_mode), attempt
        except OcrError as err:
            if not err.retryable or attempt > MAX_RETRIES:
                err.attempts = attempt
                raise
            log.warning("Gọi lại model, model=%s, code=%s, attempt=%s, delay=%.0fs", model.remote_name, err.code,
                        attempt, RETRY_DELAYS[attempt - 1])
            await asyncio.sleep(RETRY_DELAYS[attempt - 1])
