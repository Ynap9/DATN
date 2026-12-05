// Đọc token màu --app-* cho chart.js: canvas không dùng được var() của CSS
export function readCssVar(element: Element, name: string) {
    return getComputedStyle(element).getPropertyValue(name).trim();
}
