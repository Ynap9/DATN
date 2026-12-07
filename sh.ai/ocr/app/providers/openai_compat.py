import httpx

from ..core.errors import OcrError
from .base import ChatResult, ModelConfig, Provider

# Tên model theo từng địa chỉ, hỏi /models một lần rồi nhớ lại thay vì hỏi mỗi lần gọi.
_model_names: dict[str, str] = {}


def api_root(base_url: str) -> str:
    """Nhận cả dạng gốc (https://host) lẫn dạng có /v1, luôn trả về dạng có /v1."""
    root = base_url.strip().rstrip("/")
    return root if root.endswith("/v1") else root + "/v1"


def _headers(api_key: str, extra: dict[str, str]) -> dict[str, str]:
    headers = dict(extra)
    if api_key:
        headers["Authorization"] = f"Bearer {api_key}"
    return headers


def _classify(status: int, body: str = "") -> OcrError:
    detail = f": {body[:300]}" if body else ""
    if status == 429:
        return OcrError("RATE_LIMIT", "Model giới hạn tốc độ (429)", True)
    if status >= 500:
        return OcrError("HTTP_5XX", f"Model lỗi HTTP {status}{detail}", True)
    return OcrError("HTTP_4XX", f"Model từ chối HTTP {status}{detail}", False)


async def list_models(client: httpx.AsyncClient, base_url: str, api_key: str = "",
                      headers: dict[str, str] | None = None, timeout: float = 15) -> list[str]:
    """GET {gốc}/v1/models, trả danh sách id model."""
    try:
        resp = await client.get(api_root(base_url) + "/models", headers=_headers(api_key, headers or {}),
                                timeout=timeout)
    except httpx.TimeoutException:
        raise OcrError("TIMEOUT", "Model quá giờ khi liệt kê model", True)
    except httpx.TransportError as ex:
        raise OcrError("NETWORK", f"Không nối được model: {type(ex).__name__}", True)
    if resp.status_code >= 400:
        raise _classify(resp.status_code, resp.text)
    try:
        return [m["id"] for m in resp.json()["data"]]
    except (KeyError, TypeError, ValueError):
        raise OcrError("BAD_RESPONSE", "Danh sách model không đúng chuẩn OpenAI")


async def resolve_model_name(client: httpx.AsyncClient, model: ModelConfig) -> str:
    """Có tên thì dùng luôn; chưa có thì lấy model đầu tiên server đang phục vụ."""
    if model.remote_name:
        return model.remote_name
    key = api_root(model.base_url)
    if key not in _model_names:
        names = await list_models(client, model.base_url, model.api_key, model.headers, model.timeout)
        if not names:
            raise OcrError("BAD_RESPONSE", "Server không phục vụ model nào")
        _model_names[key] = names[0]
    return _model_names[key]


class OpenAiCompatProvider(Provider):
    """vLLM và mọi server theo chuẩn OpenAI chat/completions."""

    async def chat(self, client: httpx.AsyncClient, model: ModelConfig, system: str, user: str,
                   images: list[str], json_mode: bool) -> ChatResult:
        content = [{"type": "text", "text": user}] + [
            {"type": "image_url", "image_url": {"url": u}} for u in images
        ]
        messages = ([{"role": "system", "content": system}] if system else []) + [
            {"role": "user", "content": content}
        ]
        body = {"model": await resolve_model_name(client, model), "messages": messages, **model.params}
        if json_mode:
            body["response_format"] = {"type": "json_object"}
        try:
            resp = await client.post(api_root(model.base_url) + "/chat/completions", json=body,
                                     headers=_headers(model.api_key, model.headers), timeout=model.timeout)
        except httpx.TimeoutException:
            raise OcrError("TIMEOUT", "Model quá giờ", True)
        except httpx.TransportError as ex:
            raise OcrError("NETWORK", f"Không nối được model: {type(ex).__name__}", True)
        if resp.status_code >= 400:
            raise _classify(resp.status_code, resp.text)
        try:
            data = resp.json()
            text = data["choices"][0]["message"]["content"] or ""
        except (KeyError, IndexError, TypeError, ValueError):
            raise OcrError("BAD_RESPONSE", "Model trả định dạng không đúng OpenAI")
        usage = data.get("usage") or {}
        return ChatResult(text, usage.get("prompt_tokens", 0), usage.get("completion_tokens", 0))
