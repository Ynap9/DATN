from contextlib import asynccontextmanager

import httpx
from fastapi import FastAPI

from .api import extract, health, probe
from .core.logging import setup_logging

setup_logging()


@asynccontextmanager
async def lifespan(app: FastAPI):
    app.state.client = httpx.AsyncClient()
    yield
    await app.state.client.aclose()


app = FastAPI(title="sh.ai ocr", lifespan=lifespan)
app.include_router(health.router)
app.include_router(extract.router)
app.include_router(probe.router)
