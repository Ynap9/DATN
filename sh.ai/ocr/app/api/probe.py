from fastapi import APIRouter, Depends, Request

from ..core.errors import OcrError
from ..core.security import require_key
from ..providers.openai_compat import list_models
from ..schemas.request import ProbeRequest

router = APIRouter()


@router.post("/v1/probe", dependencies=[Depends(require_key)])
async def probe(req: ProbeRequest, request: Request):
    """Gọi thử {gốc}/v1/models để biết server model đang phục vụ tên gì. Khoá nằm trong body, không lên URL."""
    try:
        models = await list_models(request.app.state.client, req.baseUrl, req.apiKey, req.headers)
        return {"ok": True, "models": models}
    except OcrError as err:
        return {"ok": False, "errorCode": err.code, "errorMessage": err.message, "retryable": err.retryable}
