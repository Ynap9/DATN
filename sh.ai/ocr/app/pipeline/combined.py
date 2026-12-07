from ..schemas.request import FieldSpec
from .context import OcrContext
from .merge import merge_pages


async def run_combined(ctx: OcrContext, pages: list[int], user: str, fields: list[FieldSpec]) -> dict:
    """Một prompt chung cho mọi trường, mỗi trang một lần gọi rồi gộp."""
    keys = [f.key for f in fields]
    per_page = []
    for page in pages:
        values = await ctx.ask(page, user, keys)
        if values:
            per_page.append((page, values))
    return merge_pages(per_page, {f.key: f.scope for f in fields}, pages)
