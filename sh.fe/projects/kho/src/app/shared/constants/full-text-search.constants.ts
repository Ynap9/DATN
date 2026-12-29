export const FULL_TEXT_PAGE_SIZE = 20;
export const FULL_TEXT_PAGE_SIZES = [FULL_TEXT_PAGE_SIZE, 50, 100];

// Khớp SearchKeywordConst của BE
export const SUGGEST_MIN_LENGTH = 1;
export const SUGGEST_DELAY_MS = 100;

// Khớp ErrorCodes.UsageErrorSearchUnavailable của BE
export const FULL_TEXT_ERROR_UNAVAILABLE = 3045;

// Tham số trên URL khi mở văn bản từ kết quả tìm
export const DOCUMENT_ID_PARAM = 'documentId';
export const PDF_PAGE_PARAM = 'pdfPage';

export const SEARCH_TAB_PARAM = 'tab';
export const SEARCH_TAB = {
    DOSSIER: 'dossier',
    FIELD: 'field',
    CONTENT: 'content',
} as const;
