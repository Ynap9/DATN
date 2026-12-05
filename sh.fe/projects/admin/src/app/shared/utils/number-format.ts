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

// Tỷ lệ phần trăm part / total; total = 0 thì 0
export function toPercent(part: number, total: number) {
    return total ? (part / total) * 100 : 0;
}
