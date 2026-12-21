const UNITS = ['B', 'KB', 'MB', 'GB', 'TB'];

// Dung lượng tệp dạng đọc được: 2,1 MB
export function formatFileSize(bytes: number): string {
    let value = bytes;
    let unit = 0;
    while (value >= 1024 && unit < UNITS.length - 1) {
        value /= 1024;
        unit++;
    }
    return `${value.toLocaleString('vi-VN', { maximumFractionDigits: 1 })} ${UNITS[unit]}`;
}
