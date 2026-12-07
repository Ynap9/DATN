import logging
from contextlib import asynccontextmanager

import httpx
from fastapi import FastAPI

from .api import extract, health, probe
from .core.config import settings
from .core.logging import setup_logging

setup_logging()


log = logging.getLogger("ocr.main")


@asynccontextmanager
async def lifespan(app: FastAPI):
    app.state.client = httpx.AsyncClient()
    log.info("sh.ai OCR đã khởi động, fieldConcurrency=%s, internalKey=%s", settings.field_concurrency,
             "đã đặt" if settings.internal_key else "CHƯA đặt")
    yield
    await app.state.client.aclose()
    log.info("sh.ai OCR đã dừng")


app = FastAPI(title="sh.ai ocr", lifespan=lifespan)
app.include_router(health.router)
app.include_router(extract.router)
app.include_router(probe.router)
