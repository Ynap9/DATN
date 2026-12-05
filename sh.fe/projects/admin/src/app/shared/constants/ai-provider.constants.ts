// Khớp AiProviderConst / AiModelConst của BE
export const AI_PROVIDER_URL = '/admin/ai/provider';
export const AI_PROVIDER_PAGE_SIZE = 25;
export const AI_MODEL_PAGE_SIZE = 50;

export const AI_PROTOCOL = {
    OPENAI_COMPAT: 'OPENAI_COMPAT',
    ANTHROPIC: 'ANTHROPIC',
    GEMINI: 'GEMINI',
    CUSTOM_HTTP: 'CUSTOM_HTTP',
} as const;

export const AI_PROTOCOL_OPTIONS = [
    { value: AI_PROTOCOL.OPENAI_COMPAT, label: 'OpenAI tương thích', keyHeader: 'Authorization: Bearer' },
    { value: AI_PROTOCOL.ANTHROPIC, label: 'Anthropic', keyHeader: 'x-api-key' },
    { value: AI_PROTOCOL.GEMINI, label: 'Gemini', keyHeader: 'x-goog-api-key' },
    { value: AI_PROTOCOL.CUSTOM_HTTP, label: 'HTTP tuỳ chỉnh', keyHeader: '' },
];

export const AI_SCOPE = {
    LOCAL: 'LOCAL',
    PUBLIC: 'PUBLIC',
} as const;

export const AI_SCOPE_OPTIONS = [
    { value: AI_SCOPE.LOCAL, label: 'Nội bộ', tone: 'green' as const },
    { value: AI_SCOPE.PUBLIC, label: 'Công khai', tone: 'amber' as const },
];

export const AI_ACTIVE_OPTIONS = [
    { value: 'true', label: 'Đang bật' },
    { value: 'false', label: 'Đã tắt' },
];

export const AI_CAPABILITY_OPTIONS = [
    { value: 'VISION', label: 'Đọc ảnh (VISION)' },
    { value: 'PDF', label: 'Đọc PDF (PDF)' },
    { value: 'JSON_MODE', label: 'Trả JSON (JSON MODE)' },
];

export const AI_REQUEST_TEMPLATE_PLACEHOLDERS = ['model', 'prompt', 'system_prompt', 'image_base64', 'mime_type', 'max_tokens'];

export const AI_PROVIDER_LIMITS = {
    CODE_MAX: 50,
    NAME_MAX: 200,
    BASE_URL_MAX: 500,
    TIMEOUT_MIN: 5,
    TIMEOUT_MAX: 600,
    TIMEOUT_DEFAULT: 120,
    CONCURRENCY_MIN: 1,
    CONCURRENCY_MAX: 32,
    CONCURRENCY_DEFAULT: 2,
    RATE_LIMIT_MIN: 1,
    RATE_LIMIT_MAX: 10000,
    EXTRA_HEADERS_MAX: 20,
    API_KEY_MAX: 1000,
    HEADER_PREFIX_MAX: 20,
};

export const AI_MODEL_LIMITS = {
    MAX_OUTPUT_TOKENS_MIN: 1,
    MAX_OUTPUT_TOKENS_MAX: 200000,
    MAX_OUTPUT_TOKENS_DEFAULT: 4096,
};

export const AI_PROVIDER_ERROR_CODE = {
    NOT_FOUND: 901,
    MODEL_NOT_FOUND: 915,
} as const;
