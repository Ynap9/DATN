import asyncio

from ..core.errors import OcrError
from ..schemas.request import FieldSpec
from .context import OcrContext


def _field_pages(scope: str, pages: list[int]) -> list[int]:
    if scope == "first":
        return pages[:1]
    if scope == "last":
        return pages[-1:]
    return pages


async def run_per_field(ctx: OcrContext, pages: list[int], fields: list[FieldSpec], concurrency: int) -> dict:
    """Mỗi trường một prompt riêng, chạy song song có giới hạn. Mỗi trường đọc các trang theo scope
    và dừng ở trang đầu tiên có giá trị."""
    gate = asyncio.Semaphore(concurrency)
    found: dict = {}

    async def one(f: FieldSpec) -> None:
        async with gate:
            for page in _field_pages(f.scope, pages):
                values = await ctx.ask(page, f.prompt, [f.key], label=f.key)
                if values.get(f.key) not in (None, ""):
                    found[f.key] = values[f.key]
                    return

    try:
        async with asyncio.TaskGroup() as group:
            for f in fields:
                group.create_task(one(f))
    except ExceptionGroup as group_error:
        # Một trường lỗi hạ tầng thì TaskGroup đã huỷ các trường còn lại; trả lỗi gốc cho tầng trên.
        err = next((e for e in group_error.exceptions if isinstance(e, OcrError)), None)
        raise err or group_error
    return {f.key: found[f.key] for f in fields if f.key in found}
