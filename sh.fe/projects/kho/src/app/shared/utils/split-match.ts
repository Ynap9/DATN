function foldChar(char: string) {
    return char.toLowerCase().replace('đ', 'd').normalize('NFD').replace(/\p{M}/gu, '');
}

// Tách chữ quanh đoạn khớp với cụm đang gõ, không phân biệt hoa thường và dấu; không khớp thì cả chữ nằm ở before
export function splitMatch(text: string, query: string) {
    const chars = [...text.normalize('NFC')];
    const queryChars = [...query.trim().normalize('NFC')].map(foldChar);
    const folded = chars.map(foldChar);
    const start = queryChars.length ? folded.findIndex((_, index) => queryChars.every((char, offset) => folded[index + offset] === char)) : -1;
    if (start < 0) return { before: text, match: '', after: '' };
    const end = start + queryChars.length;
    return { before: chars.slice(0, start).join(''), match: chars.slice(start, end).join(''), after: chars.slice(end).join('') };
}
