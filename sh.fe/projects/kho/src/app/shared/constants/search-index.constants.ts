import { BadgeTone } from '@app/ui';

export const SEARCH_INDEX_URL = '/kho/core/search-index';
export const SEARCH_INDEX_ERROR_PAGE_SIZE = 20;
// Hỏi lại khi còn hồ sơ chờ hoặc đang dựng lại
export const SEARCH_INDEX_POLL_MS = 10000;

// Khớp SearchIndexConst.STATE_* của BE
export const SEARCH_INDEX_STATE = {
    ACTIVE: 1,
    UNAVAILABLE: 2,
    NOT_CONFIGURED: 3,
    NO_INDEX: 4,
} as const;

export const SEARCH_INDEX_STATES: Record<number, { label: string; tone: BadgeTone }> = {
    [SEARCH_INDEX_STATE.ACTIVE]: { label: 'Đang hoạt động', tone: 'green' },
    [SEARCH_INDEX_STATE.UNAVAILABLE]: { label: 'Không kết nối được', tone: 'red' },
    [SEARCH_INDEX_STATE.NOT_CONFIGURED]: { label: 'Chưa cấu hình', tone: 'gray' },
    [SEARCH_INDEX_STATE.NO_INDEX]: { label: 'Chưa có chỉ mục', tone: 'amber' },
};

export const SEARCH_INDEX_TAB = { PAGES: 'pages', ERRORS: 'errors' } as const;

// Khớp SearchIndexConst.TEXT_SOURCE_* của BE
export const SEARCH_INDEX_SOURCES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: 1, label: 'Chữ trong PDF', tone: 'green' },
    { value: 2, label: 'OCR', tone: 'blue' },
    { value: 0, label: 'Không có chữ', tone: 'gray' },
    { value: 3, label: 'Chữ hỏng', tone: 'amber' },
];
