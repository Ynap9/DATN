const NUMBER_FORMAT = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
const ONE_DECIMAL_FORMAT = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 });

// Số kiểu vi-VN: 1.240; 0,13
export function formatNumber(value: number) {
    return NUMBER_FORMAT.format(value);
}

// Số 1 số lẻ kiểu vi-VN, không kèm đơn vị: 81,5
export function formatDecimal(value: number) {
    return ONE_DECIMAL_FORMAT.format(value);
}

// Phần trăm 0–100 kiểu vi-VN, 1 số lẻ: 70,2%
export function formatPercent(value: number) {
    return `${ONE_DECIMAL_FORMAT.format(value)}%`;
}

// Chênh lệch điểm phần trăm, 1 số lẻ: 11,2 điểm
export function formatPoints(value: number) {
    return `${ONE_DECIMAL_FORMAT.format(value)} điểm`;
}

// Số tiền đổi ra triệu, mặc định 1 số lẻ (186,4); fractionDigits 2 cho số nhỏ (4,26)
export function formatMillions(value: number, fractionDigits: 1 | 2 = 1) {
    return (fractionDigits === 2 ? NUMBER_FORMAT : ONE_DECIMAL_FORMAT).format(value / 1_000_000);
}

// Số gọn cho trục biểu đồ: 900k, 1,2tr
export function formatCompact(value: number) {
    if (Math.abs(value) >= 1_000_000) return `${ONE_DECIMAL_FORMAT.format(value / 1_000_000)}tr`;
    if (Math.abs(value) >= 1_000) return `${ONE_DECIMAL_FORMAT.format(value / 1_000)}k`;
    return NUMBER_FORMAT.format(value);
}

// Số lớn cho thẻ / chân khối: dưới 1 triệu ghi đủ (12.345), từ 1 triệu đổi ra triệu (12,3) kèm đơn vị riêng
export function formatLarge(value: number) {
    return value >= 1_000_000 ? { value: formatMillions(value), unit: 'triệu' } : { value: formatNumber(value), unit: '' };
}

// Tỷ lệ phần trăm part / total; total = 0 thì 0
export function toPercent(part: number, total: number) {
    return total ? (part / total) * 100 : 0;
}
