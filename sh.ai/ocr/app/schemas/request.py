from typing import Literal

from pydantic import BaseModel, Field


class FileSpec(BaseModel):
    url: str
    maxBytes: int | None = None


class PageRule(BaseModel):
    first: int = Field(0, ge=0)
    last: int = Field(0, ge=0)
    ranges: list[str] = Field(default_factory=list)
    max: int = Field(0, ge=0)
    overflow: Literal["cut", "skip"] = "cut"


class RenderSpec(BaseModel):
    dpi: int = Field(200, ge=72, le=400)
    maxSide: int = Field(1600, ge=256, le=4000)
    jpegQuality: int = Field(85, ge=30, le=100)


class ModelSpec(BaseModel):
    baseUrl: str
    remoteName: str = ""
    apiKey: str = ""
    headers: dict[str, str] = Field(default_factory=dict)
    timeoutSeconds: float = Field(120, gt=0, le=600)
    params: dict = Field(default_factory=dict)


class FieldSpec(BaseModel):
    key: str
    required: bool = False
    prompt: str = ""
    scope: Literal["first", "last", "all"] = "all"


class PromptSpec(BaseModel):
    mode: Literal["combined", "perField"] = "combined"
    system: str = ""
    user: str = ""
    fields: list[FieldSpec] = Field(default_factory=list)
    # sh.be gửi số trường được đọc song song theo giới hạn của nhà cung cấp; dùng số nhỏ hơn giữa giá trị này và OCR_FIELD_CONCURRENCY
    fieldConcurrency: int | None = Field(None, ge=1, le=32)


class OutputSpec(BaseModel):
    mode: Literal["free", "json_object", "json_schema"] = "free"


class ExtractRequest(BaseModel):
    correlationId: str = ""
    file: FileSpec
    pages: PageRule = Field(default_factory=PageRule)
    render: RenderSpec = Field(default_factory=RenderSpec)
    model: ModelSpec
    prompt: PromptSpec
    output: OutputSpec = Field(default_factory=OutputSpec)


class ProbeRequest(BaseModel):
    baseUrl: str
    apiKey: str = ""
    headers: dict[str, str] = Field(default_factory=dict)
