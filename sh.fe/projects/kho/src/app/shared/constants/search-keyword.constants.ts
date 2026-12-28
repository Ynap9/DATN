// Khớp SearchKeywordConst.AUDIENCE_* của BE
export const SEARCH_AUDIENCE = {
    STAFF: 1,
    READER: 2,
} as const;

export const SEARCH_AUDIENCES: { value: number; label: string }[] = [
    { value: SEARCH_AUDIENCE.STAFF, label: 'Cán bộ' },
    { value: SEARCH_AUDIENCE.READER, label: 'Độc giả' },
];

// Khớp SearchKeywordConst.RETENTION_MONTHS của BE
export const SEARCH_KEYWORD_RETENTION_MONTHS = 12;

export const SEARCH_KEYWORD_URL = '/kho/usage/search-keyword';
export const SEARCH_KEYWORD_PAGE_SIZE = 20;
export const SEARCH_KEYWORD_DEFAULT_RANGE_DAYS = 30;
