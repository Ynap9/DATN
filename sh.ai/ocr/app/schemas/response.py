from pydantic import BaseModel, Field


class Tokens(BaseModel):
    input: int = 0
    output: int = 0


class ExtractResponse(BaseModel):
    ok: bool
    values: dict[str, object] = Field(default_factory=dict)
    missing: list[str] = Field(default_factory=list)
    pageCount: int = 0
    pagesSent: list[int] = Field(default_factory=list)
    tokens: Tokens = Field(default_factory=Tokens)
    elapsedMs: int = 0
    attempts: int = 0
    rawText: str = ""
    errorCode: str | None = None
    errorMessage: str | None = None
    retryable: bool = False
    warnings: list[str] = Field(default_factory=list)
