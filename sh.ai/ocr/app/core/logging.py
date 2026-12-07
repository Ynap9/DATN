import logging
import os
import re
import sys
from datetime import datetime
from logging.handlers import RotatingFileHandler
from pathlib import Path

from .config import settings

# Cùng bố cục và màu mức log với nlog.config của sh.be để đọc hai bên như nhau
LOG_FORMAT = "%(asctime)s | %(level)s | %(name)s | %(message)s"
LOG_FILE_BYTES = 5 * 1024 * 1024
LOG_FILE_COUNT = 5
LEVEL_NAMES = {"WARNING": "WARN", "CRITICAL": "FATAL"}
LEVEL_COLORS = {"DEBUG": "\033[90m", "INFO": "\033[92m", "WARN": "\033[93m", "ERROR": "\033[91m", "FATAL": "\033[31m"}
RESET = "\033[0m"
_QUERY = re.compile(r"\?[^\s'\"]+")


class _NLogFormatter(logging.Formatter):
    def __init__(self, colored: bool):
        super().__init__(LOG_FORMAT)
        self.colored = colored

    def formatTime(self, record: logging.LogRecord, datefmt: str | None = None) -> str:
        return datetime.fromtimestamp(record.created).strftime("%Y-%m-%d %H:%M:%S.%f")[:-2]

    def format(self, record: logging.LogRecord) -> str:
        level = LEVEL_NAMES.get(record.levelname, record.levelname)
        record.level = f"{LEVEL_COLORS.get(level, '')}{level}{RESET}" if self.colored else level
        return super().format(record)


def setup_logging() -> None:
    if os.name == "nt":
        os.system("")  # bật mã màu ANSI cho console Windows
    console = logging.StreamHandler()
    console.setFormatter(_NLogFormatter(colored=sys.stderr.isatty()))
    handlers: list[logging.Handler] = [console]
    if settings.log_dir:
        folder = Path(settings.log_dir)
        folder.mkdir(parents=True, exist_ok=True)
        file = RotatingFileHandler(folder / "ocr.log", maxBytes=LOG_FILE_BYTES, backupCount=LOG_FILE_COUNT, encoding="utf-8")
        file.setFormatter(_NLogFormatter(colored=False))
        handlers.append(file)
    logging.basicConfig(level=logging.INFO, handlers=handlers)
    # Dòng khởi động và từng request của uvicorn trùng với log của ứng dụng; lỗi của nó vẫn hiện.
    # httpx ghi nguyên URL ở mức INFO, mà URL MinIO tạm mang chữ ký trong query.
    for name in ("uvicorn", "uvicorn.access", "httpx"):
        logging.getLogger(name).setLevel(logging.WARNING)


def safe(text: str) -> str:
    """Bỏ query của URL trong câu lỗi trước khi ghi log, vì link tạm mang chữ ký."""
    return _QUERY.sub("?...", text)
