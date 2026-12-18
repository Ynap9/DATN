// Hành động nhật ký truy cập: khớp AccessLogConst.ACTION_* của BE
export const ACCESS_LOG_ACTION = {
    VIEW_DOCUMENT: 1,
    VIEW_AIP: 2,
    READER_VIEW: 3,
} as const;

export const ACCESS_LOG_ACTIONS: { value: number; label: string }[] = [
    { value: ACCESS_LOG_ACTION.VIEW_DOCUMENT, label: 'Xem văn bản nội bộ' },
    { value: ACCESS_LOG_ACTION.VIEW_AIP, label: 'Xem gói AIP' },
    { value: ACCESS_LOG_ACTION.READER_VIEW, label: 'Độc giả xem văn bản công bố' },
];

export const ACCESS_LOG_URL = '/kho/usage/access-log';
export const ACCESS_LOG_PAGE_SIZE = 50;
// Mặc định xem 30 ngày gần nhất, khớp AccessLogConst.DEFAULT_RANGE_DAYS
export const ACCESS_LOG_DEFAULT_RANGE_DAYS = 30;
