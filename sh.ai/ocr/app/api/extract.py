from fastapi import APIRouter, Depends, Request

from ..core.security import require_key
from ..pipeline.run import run_extract
from ..schemas.request import ExtractRequest
from ..schemas.response import ExtractResponse

router = APIRouter()


@router.post("/v1/ocr/extract", response_model=ExtractResponse, dependencies=[Depends(require_key)])
async def extract(req: ExtractRequest, request: Request):
    return await run_extract(request.app.state.client, req)
