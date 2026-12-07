class OcrError(Exception):
    """Lỗi có mã phân loại; retryable cho sh.be biết có nên thử lại cả văn bản hay không."""

    def __init__(self, code: str, message: str = "", retryable: bool = False):
        super().__init__(message or code)
        self.code = code
        self.message = message or code
        self.retryable = retryable
        self.attempts = 0
