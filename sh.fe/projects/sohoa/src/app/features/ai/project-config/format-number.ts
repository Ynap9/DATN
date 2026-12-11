const NUMBER_FORMAT = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 });

export function formatNumber(value: number) {
    return NUMBER_FORMAT.format(value);
}
