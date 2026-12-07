import httpx

from ..core.errors import OcrError


async def download_pdf(client: httpx.AsyncClient, url: str, max_bytes: int, timeout: float) -> bytes:
    """Tải PDF từ URL tạm, dừng ngay khi vượt dung lượng cho phép."""
    try:
        async with client.stream("GET", url, timeout=timeout) as resp:
            if resp.status_code >= 400:
                raise OcrError("FILE_DOWNLOAD", f"Tải PDF lỗi HTTP {resp.status_code}", resp.status_code >= 500)
            buf = bytearray()
            async for chunk in resp.aiter_bytes():
                buf.extend(chunk)
                if len(buf) > max_bytes:
                    raise OcrError("FILE_TOO_BIG", f"PDF vượt {max_bytes} byte")
            return bytes(buf)
    except httpx.TimeoutException:
        raise OcrError("TIMEOUT", "Quá giờ khi tải PDF", True)
    except httpx.TransportError as ex:
        raise OcrError("NETWORK", f"Lỗi mạng khi tải PDF: {ex}", True)
