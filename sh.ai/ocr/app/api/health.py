import fitz
from fastapi import APIRouter, Depends

from ..core.security import require_key

router = APIRouter()


@router.get("/health")
async def health():
    return {"status": "ok", "pymupdf": fitz.VersionBind}


@router.get("/v1/ping", dependencies=[Depends(require_key)])
async def ping():
    """Kiểm tra khoá nội bộ giữa .NET và Python."""
    return {"status": "ok"}
