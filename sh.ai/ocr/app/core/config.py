from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """Cấu hình đọc từ biến môi trường; khoá model không nằm ở đây mà đi kèm từng request."""

    model_config = SettingsConfigDict(env_prefix="OCR_", env_file=".env", extra="ignore")

    internal_key: str = ""
    max_pdf_bytes: int = 50 * 1024 * 1024
    download_timeout: float = 60
    field_concurrency: int = 3
    # Có giá trị thì ghi thêm log ra <log_dir>/ocr.log (xoay vòng); rỗng thì chỉ ghi ra console
    log_dir: str = ""


settings = Settings()
