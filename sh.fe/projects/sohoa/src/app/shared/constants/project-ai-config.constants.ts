// Khớp ProjectAiConfigConst / AiOcrConst của BE
export const PROJECT_AI_CONFIG_URL = '/sohoa/ai/project-config';
export const PROJECT_AI_VIEWER_ADMIN = 'Admin';

export const AI_MODE = {
    LOCAL: 'LOCAL',
    API: 'API',
} as const;

export const AI_MODE_OPTIONS = [
    { value: AI_MODE.LOCAL, label: 'Nội bộ' },
    { value: AI_MODE.API, label: 'API ngoài' },
];

// OCR cả dự án: cách xử lý văn bản đã sửa (khớp AiOcrConst.EDITED_MODE_*)
export const AI_OCR_EDITED_MODE = {
    OVERWRITE: 'OVERWRITE',
    SKIP: 'SKIP',
} as const;

export const PAGE_SCOPE = {
    FIRST: 'first',
    LAST: 'last',
    ALL: 'all',
} as const;

export const FIELD_SCOPE_OPTIONS = [
    { value: PAGE_SCOPE.FIRST, label: 'Trang đầu' },
    { value: PAGE_SCOPE.LAST, label: 'Trang cuối' },
    { value: PAGE_SCOPE.ALL, label: 'Lần lượt các trang đã chọn' },
];

export const PROJECT_AI_LIMITS = {
    PARALLEL_MIN: 1,
    PARALLEL_MAX: 32,
    PARALLEL_DEFAULT: 1,
    EXTRA_INSTRUCTION_MAX: 2000,
    PARAMS_JSON_MAX: 4000,
};

export const OCR_PREVIEW_DOCUMENT_SIZE = 20;

// API model / nhà cung cấp giới hạn pageSize tối đa 200, không nhận -1
export const AI_OPTION_PAGE_SIZE = 200;
