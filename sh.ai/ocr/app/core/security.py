import hmac

from fastapi import Header, HTTPException

from .config import settings


def require_key(x_internal_key: str = Header(default="")) -> None:
    # Chưa đặt khoá thì từ chối hết, tránh vô tình mở cổng khi quên cấu hình.
    if not settings.internal_key or not hmac.compare_digest(x_internal_key, settings.internal_key):
        raise HTTPException(status_code=401, detail="Sai khoá nội bộ")
