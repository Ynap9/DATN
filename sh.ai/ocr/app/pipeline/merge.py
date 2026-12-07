def merge_pages(per_page: list[tuple[int, dict]], scopes: dict[str, str], pages: list[int]) -> dict:
    """Gộp giá trị từng trang (đã theo thứ tự trang). Trường scope=first chỉ nhận từ trang đầu, scope=last
    chỉ nhận từ trang cuối, còn lại lấy giá trị khác rỗng đầu tiên."""
    def allowed(key: str, page: int) -> bool:
        scope = scopes.get(key, "all")
        return (scope != "first" or page == pages[0]) and (scope != "last" or page == pages[-1])

    merged: dict = {}
    for page, values in per_page:
        for key, value in values.items():
            if key not in merged and value not in (None, "") and allowed(key, page):
                merged[key] = value
    return merged
