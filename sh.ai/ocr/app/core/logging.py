import logging


def setup_logging() -> None:
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s %(message)s")
    # httpx ghi nguyên URL ở mức INFO, mà URL MinIO tạm mang chữ ký trong query.
    logging.getLogger("httpx").setLevel(logging.WARNING)
