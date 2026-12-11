// Dữ liệu import có khi đã kèm tiền tố ("HS 114", "Hộp 12") — khi đó giữ nguyên, không thêm lần nữa
export function withLocationPrefix(prefix: string, value: string | null | undefined, aliases: string[]) {
    const text = value?.trim();
    if (!text) return '';
    const lower = text.toLocaleLowerCase('vi');
    return aliases.some((alias) => lower.startsWith(alias)) ? text : `${prefix} ${text}`;
}
